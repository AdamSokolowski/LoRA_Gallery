using Microsoft.Data.Sqlite;
using System.IO;

namespace LoRA_Gallery.Services;

/// <summary>
/// Creates and upgrades the local SQLite index. It does not scan image folders
/// or import metadata; those operations belong to later application stages.
/// </summary>
public sealed class DatabaseService
{
    private const int CurrentSchemaVersion = 1;

    public void Initialize(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
            throw new ArgumentException("Database path is empty.", nameof(databasePath));

        var fullPath = Path.GetFullPath(databasePath);
        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new InvalidOperationException("Could not determine the database directory.");

        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException($"The configured gallery directory does not exist: {directory}");

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
            Pooling = true
        }.ToString();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        ExecuteNonQuery(connection, "PRAGMA foreign_keys = ON;");
        ExecuteNonQuery(connection, "PRAGMA busy_timeout = 5000;");
        ExecuteNonQuery(connection, "PRAGMA journal_mode = WAL;");
        ExecuteNonQuery(connection, "PRAGMA synchronous = NORMAL;");

        var version = Convert.ToInt32(ExecuteScalar(connection, "PRAGMA user_version;") ?? 0);
        if (version > CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                $"The database schema version ({version}) is newer than this application supports ({CurrentSchemaVersion}). Update LoRA_Gallery before opening this library.");
        }

        if (version < 1)
            CreateSchemaV1(connection);
    }

    private static void CreateSchemaV1(SqliteConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
CREATE TABLE IF NOT EXISTS LoraModels (
    Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    CivitaiModelId      INTEGER NOT NULL UNIQUE,
    Title               TEXT NOT NULL,
    Creator             TEXT,
    ModelJsonPath       TEXT,
    CreatedAtUtc        TEXT,
    UpdatedAtUtc        TEXT
);

CREATE TABLE IF NOT EXISTS LoraVersions (
    Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    ModelId             INTEGER NOT NULL,
    CivitaiVersionId    INTEGER NOT NULL UNIQUE,
    VersionName         TEXT,
    BaseModel           TEXT,
    BaseModelType       TEXT,
    SafetensorsFileName TEXT,
    SafetensorsPath     TEXT,
    TrainedWordsJson    TEXT,
    FOREIGN KEY (ModelId) REFERENCES LoraModels(Id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS IX_LoraVersions_ModelId ON LoraVersions(ModelId);
CREATE INDEX IF NOT EXISTS IX_LoraVersions_BaseModel ON LoraVersions(BaseModel);

CREATE TABLE IF NOT EXISTS Images (
    Id                  TEXT PRIMARY KEY,
    SourceType          TEXT NOT NULL CHECK (SourceType IN ('Local', 'Civitai')),
    StorageMode         TEXT NOT NULL CHECK (StorageMode IN ('Move', 'Link', 'CivitaiArchive')),
    FullRelativePath    TEXT NOT NULL UNIQUE,
    MetadataRelativePath TEXT,
    ThumbnailRelativePath TEXT,
    OriginalPath        TEXT,
    IsAvailable         INTEGER NOT NULL DEFAULT 1 CHECK (IsAvailable IN (0, 1)),
    FileSizeBytes       INTEGER,
    LastModifiedUtc     TEXT,
    Sha256              TEXT,
    Width               INTEGER,
    Height              INTEGER,
    Prompt              TEXT,
    NegativePrompt      TEXT,
    Seed                TEXT,
    Sampler             TEXT,
    Steps               REAL,
    Cfg                 REAL,
    ImportedAtUtc       TEXT NOT NULL,
    SourceImageId       INTEGER,
    SourceUrl           TEXT
);

CREATE INDEX IF NOT EXISTS IX_Images_SourceType ON Images(SourceType);
CREATE INDEX IF NOT EXISTS IX_Images_IsAvailable ON Images(IsAvailable);
CREATE INDEX IF NOT EXISTS IX_Images_Sha256 ON Images(Sha256);
CREATE INDEX IF NOT EXISTS IX_Images_ImportedAtUtc ON Images(ImportedAtUtc);
CREATE INDEX IF NOT EXISTS IX_Images_Seed ON Images(Seed);

CREATE TABLE IF NOT EXISTS ImageLoraVersions (
    ImageId             TEXT NOT NULL,
    LoraVersionId       INTEGER NOT NULL,
    PRIMARY KEY (ImageId, LoraVersionId),
    FOREIGN KEY (ImageId) REFERENCES Images(Id) ON DELETE CASCADE,
    FOREIGN KEY (LoraVersionId) REFERENCES LoraVersions(Id) ON DELETE CASCADE
);
CREATE INDEX IF NOT EXISTS IX_ImageLoraVersions_LoraVersionId ON ImageLoraVersions(LoraVersionId);

CREATE TABLE IF NOT EXISTS Tags (
    Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    Name                TEXT NOT NULL COLLATE NOCASE UNIQUE
);

CREATE TABLE IF NOT EXISTS ImageTags (
    ImageId             TEXT NOT NULL,
    TagId               INTEGER NOT NULL,
    PRIMARY KEY (ImageId, TagId),
    FOREIGN KEY (ImageId) REFERENCES Images(Id) ON DELETE CASCADE,
    FOREIGN KEY (TagId) REFERENCES Tags(Id) ON DELETE CASCADE
);
CREATE INDEX IF NOT EXISTS IX_ImageTags_TagId ON ImageTags(TagId);

CREATE TABLE IF NOT EXISTS Collections (
    Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    Name                TEXT NOT NULL COLLATE NOCASE UNIQUE,
    Description         TEXT,
    CreatedAtUtc        TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS CollectionImages (
    CollectionId        INTEGER NOT NULL,
    ImageId             TEXT NOT NULL,
    SortOrder           INTEGER NOT NULL DEFAULT 0,
    AddedAtUtc          TEXT NOT NULL,
    PRIMARY KEY (CollectionId, ImageId),
    FOREIGN KEY (CollectionId) REFERENCES Collections(Id) ON DELETE CASCADE,
    FOREIGN KEY (ImageId) REFERENCES Images(Id) ON DELETE CASCADE
);
CREATE INDEX IF NOT EXISTS IX_CollectionImages_ImageId ON CollectionImages(ImageId);

CREATE TABLE IF NOT EXISTS ImportJobs (
    Id                  TEXT PRIMARY KEY,
    SourceType          TEXT NOT NULL CHECK (SourceType IN ('Local', 'Civitai')),
    ImportMode          TEXT,
    TargetBehavior      TEXT,
    Status              TEXT NOT NULL,
    StartedAtUtc        TEXT NOT NULL,
    FinishedAtUtc       TEXT,
    Summary             TEXT
);

CREATE TABLE IF NOT EXISTS ImportItems (
    Id                  TEXT PRIMARY KEY,
    JobId               TEXT NOT NULL,
    SourcePath          TEXT,
    PlannedBaseName     TEXT,
    PlannedFullPath     TEXT,
    PlannedMetadataPath TEXT,
    PlannedThumbnailPath TEXT,
    Status              TEXT NOT NULL,
    IssueType           TEXT,
    IssueDetails        TEXT,
    Resolution          TEXT,
    ResolvedBaseName    TEXT,
    CreatedAtUtc        TEXT NOT NULL,
    UpdatedAtUtc        TEXT NOT NULL,
    FOREIGN KEY (JobId) REFERENCES ImportJobs(Id) ON DELETE CASCADE
);
CREATE INDEX IF NOT EXISTS IX_ImportItems_JobId ON ImportItems(JobId);
CREATE INDEX IF NOT EXISTS IX_ImportItems_Status ON ImportItems(Status);

PRAGMA user_version = 1;
";
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    private static void ExecuteNonQuery(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static object? ExecuteScalar(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}
