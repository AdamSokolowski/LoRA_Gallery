using LoRA_Gallery.Models;
using LoRA_Gallery.Services;
using Microsoft.Data.Sqlite;

namespace LoRA_Gallery.Repositories;

/// <summary>CRUD and basic search for the image index.</summary>
public sealed class ImageRepository
{
    private readonly SqliteConnectionFactory _connections;

    public ImageRepository(SqliteConnectionFactory connections) =>
        _connections = connections ?? throw new ArgumentNullException(nameof(connections));

    public void Add(ImageRecord image)
    {
        ArgumentNullException.ThrowIfNull(image);
        Validate(image);
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO Images (
 Id, SourceType, StorageMode, FullRelativePath, MetadataRelativePath, ThumbnailRelativePath,
 OriginalPath, IsAvailable, FileSizeBytes, LastModifiedUtc, Sha256, Width, Height,
 Prompt, NegativePrompt, Seed, Sampler, Steps, Cfg, ImportedAtUtc, SourceImageId, SourceUrl)
VALUES (
 $id, $sourceType, $storageMode, $fullPath, $metadataPath, $thumbnailPath,
 $originalPath, $available, $size, $modified, $sha256, $width, $height,
 $prompt, $negativePrompt, $seed, $sampler, $steps, $cfg, $imported, $sourceImageId, $sourceUrl);";
        AddParameters(command, image);
        command.ExecuteNonQuery();
    }

    public ImageRecord? GetById(string id)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Images WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadImage(reader) : null;
    }

    public IReadOnlyList<ImageRecord> Search(string? text = null, bool availableOnly = false, int limit = 100, int offset = 0)
    {
        if (limit is < 1 or > 1000) throw new ArgumentOutOfRangeException(nameof(limit), "Limit must be between 1 and 1000.");
        if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset));
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT * FROM Images
WHERE ($available = 0 OR IsAvailable = 1)
  AND ($text IS NULL OR $text = '' OR Prompt LIKE $pattern OR NegativePrompt LIKE $pattern OR Seed LIKE $pattern OR Sampler LIKE $pattern)
ORDER BY ImportedAtUtc DESC
LIMIT $limit OFFSET $offset;";
        command.Parameters.AddWithValue("$available", availableOnly ? 1 : 0);
        command.Parameters.AddWithValue("$text", (object?)text ?? DBNull.Value);
        command.Parameters.AddWithValue("$pattern", $"%{text}%");
        command.Parameters.AddWithValue("$limit", limit);
        command.Parameters.AddWithValue("$offset", offset);
        using var reader = command.ExecuteReader();
        var results = new List<ImageRecord>();
        while (reader.Read()) results.Add(ReadImage(reader));
        return results;
    }

    public bool Update(ImageRecord image)
    {
        ArgumentNullException.ThrowIfNull(image);
        Validate(image);
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE Images SET SourceType=$sourceType, StorageMode=$storageMode, FullRelativePath=$fullPath,
 MetadataRelativePath=$metadataPath, ThumbnailRelativePath=$thumbnailPath, OriginalPath=$originalPath,
 IsAvailable=$available, FileSizeBytes=$size, LastModifiedUtc=$modified, Sha256=$sha256,
 Width=$width, Height=$height, Prompt=$prompt, NegativePrompt=$negativePrompt, Seed=$seed,
 Sampler=$sampler, Steps=$steps, Cfg=$cfg, ImportedAtUtc=$imported,
 SourceImageId=$sourceImageId, SourceUrl=$sourceUrl WHERE Id=$id;";
        AddParameters(command, image);
        return command.ExecuteNonQuery() > 0;
    }

    public bool UpdateAvailability(string id, bool isAvailable, string? originalPath = null)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Images SET IsAvailable=$available, OriginalPath=COALESCE($path, OriginalPath) WHERE Id=$id;";
        command.Parameters.AddWithValue("$available", isAvailable ? 1 : 0);
        command.Parameters.AddWithValue("$path", (object?)originalPath ?? DBNull.Value);
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() > 0;
    }

    public bool Delete(string id)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Images WHERE Id=$id;";
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() > 0;
    }

    private static void Validate(ImageRecord image)
    {
        if (string.IsNullOrWhiteSpace(image.Id)) throw new ArgumentException("Image Id is required.");
        if (string.IsNullOrWhiteSpace(image.FullRelativePath)) throw new ArgumentException("FullRelativePath is required.");
        if (image.SourceType is not ("Local" or "Civitai")) throw new ArgumentException("SourceType must be Local or Civitai.");
        if (image.StorageMode is not ("Move" or "Link" or "CivitaiArchive")) throw new ArgumentException("Invalid StorageMode.");
    }

    private static void AddParameters(SqliteCommand c, ImageRecord x)
    {
        c.Parameters.AddWithValue("$id", x.Id); c.Parameters.AddWithValue("$sourceType", x.SourceType);
        c.Parameters.AddWithValue("$storageMode", x.StorageMode); c.Parameters.AddWithValue("$fullPath", x.FullRelativePath);
        c.Parameters.AddWithValue("$metadataPath", Db(x.MetadataRelativePath)); c.Parameters.AddWithValue("$thumbnailPath", Db(x.ThumbnailRelativePath));
        c.Parameters.AddWithValue("$originalPath", Db(x.OriginalPath)); c.Parameters.AddWithValue("$available", x.IsAvailable ? 1 : 0);
        c.Parameters.AddWithValue("$size", Db(x.FileSizeBytes)); c.Parameters.AddWithValue("$modified", Db(Date(x.LastModifiedUtc)));
        c.Parameters.AddWithValue("$sha256", Db(x.Sha256)); c.Parameters.AddWithValue("$width", Db(x.Width)); c.Parameters.AddWithValue("$height", Db(x.Height));
        c.Parameters.AddWithValue("$prompt", Db(x.Prompt)); c.Parameters.AddWithValue("$negativePrompt", Db(x.NegativePrompt));
        c.Parameters.AddWithValue("$seed", Db(x.Seed)); c.Parameters.AddWithValue("$sampler", Db(x.Sampler));
        c.Parameters.AddWithValue("$steps", Db(x.Steps)); c.Parameters.AddWithValue("$cfg", Db(x.Cfg));
        c.Parameters.AddWithValue("$imported", Date(x.ImportedAtUtc)); c.Parameters.AddWithValue("$sourceImageId", Db(x.SourceImageId));
        c.Parameters.AddWithValue("$sourceUrl", Db(x.SourceUrl));
    }

    private static ImageRecord ReadImage(SqliteDataReader r) => new()
    {
        Id = r.GetString(r.GetOrdinal("Id")), SourceType = r.GetString(r.GetOrdinal("SourceType")),
        StorageMode = r.GetString(r.GetOrdinal("StorageMode")), FullRelativePath = r.GetString(r.GetOrdinal("FullRelativePath")),
        MetadataRelativePath = S(r, "MetadataRelativePath"), ThumbnailRelativePath = S(r, "ThumbnailRelativePath"), OriginalPath = S(r, "OriginalPath"),
        IsAvailable = r.GetInt64(r.GetOrdinal("IsAvailable")) != 0, FileSizeBytes = NLong(r, "FileSizeBytes"),
        LastModifiedUtc = NDate(r, "LastModifiedUtc"), Sha256 = S(r, "Sha256"), Width = NInt(r, "Width"), Height = NInt(r, "Height"),
        Prompt = S(r, "Prompt"), NegativePrompt = S(r, "NegativePrompt"), Seed = S(r, "Seed"), Sampler = S(r, "Sampler"),
        Steps = NDouble(r, "Steps"), Cfg = NDouble(r, "Cfg"), ImportedAtUtc = DateTime.Parse(r.GetString(r.GetOrdinal("ImportedAtUtc")), null, System.Globalization.DateTimeStyles.RoundtripKind),
        SourceImageId = NLong(r, "SourceImageId"), SourceUrl = S(r, "SourceUrl")
    };

    private static object Db(object? value) => value ?? DBNull.Value;
    private static string? Date(DateTime? value) => value?.ToUniversalTime().ToString("O");
    private static string Date(DateTime value) => value.ToUniversalTime().ToString("O");
    private static string? S(SqliteDataReader r, string n) => r.IsDBNull(r.GetOrdinal(n)) ? null : r.GetString(r.GetOrdinal(n));
    private static long? NLong(SqliteDataReader r, string n) => r.IsDBNull(r.GetOrdinal(n)) ? null : r.GetInt64(r.GetOrdinal(n));
    private static int? NInt(SqliteDataReader r, string n) => r.IsDBNull(r.GetOrdinal(n)) ? null : r.GetInt32(r.GetOrdinal(n));
    private static double? NDouble(SqliteDataReader r, string n) => r.IsDBNull(r.GetOrdinal(n)) ? null : r.GetDouble(r.GetOrdinal(n));
    private static DateTime? NDate(SqliteDataReader r, string n) => S(r, n) is { } value ? DateTime.Parse(value, null, System.Globalization.DateTimeStyles.RoundtripKind) : null;
}
