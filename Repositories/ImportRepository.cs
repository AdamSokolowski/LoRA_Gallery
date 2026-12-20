using LoRA_Gallery.Models;
using LoRA_Gallery.Services;
using Microsoft.Data.Sqlite;
using System.Globalization;

namespace LoRA_Gallery.Repositories;

/// <summary>
/// Stores and retrieves import jobs and their individual items.
/// Uses the existing ImportJobs and ImportItems tables.
/// </summary>
public sealed class ImportRepository
{
    private readonly SqliteConnectionFactory _connections;

    public ImportRepository(SqliteConnectionFactory connections)
    {
        _connections = connections
            ?? throw new ArgumentNullException(nameof(connections));
    }

    /// <summary>
    /// Creates an import job and all its items atomically.
    /// </summary>
    public void CreateJob(
        ImportJobRecord job,
        IReadOnlyCollection<ImportItemRecord>? items = null)
    {
        ArgumentNullException.ThrowIfNull(job);
        ValidateJob(job);

        var itemList = items?.ToList() ?? [];

        foreach (var item in itemList)
        {
            ArgumentNullException.ThrowIfNull(item);
            item.JobId = job.Id;
            ValidateItem(item);
        }

        using var connection = _connections.CreateOpenConnection();
        using var transaction = connection.BeginTransaction();

        try
        {
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"
INSERT INTO ImportJobs (
    Id, SourceType, ImportMode, TargetBehavior,
    Status, StartedAtUtc, FinishedAtUtc, Summary
)
VALUES (
    $id, $sourceType, $importMode, $targetBehavior,
    $status, $started, $finished, $summary
);";

                AddJobParameters(command, job);
                command.ExecuteNonQuery();
            }

            foreach (var item in itemList)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;

                command.CommandText = @"
INSERT INTO ImportItems (
    Id, JobId, SourcePath, PlannedBaseName,
    PlannedFullPath, PlannedMetadataPath,
    PlannedThumbnailPath, Status, IssueType,
    IssueDetails, Resolution, ResolvedBaseName,
    CreatedAtUtc, UpdatedAtUtc
)
VALUES (
    $id, $jobId, $sourcePath, $baseName,
    $fullPath, $metadataPath,
    $thumbnailPath, $status, $issueType,
    $issueDetails, $resolution, $resolvedBaseName,
    $created, $updated
);";

                AddItemParameters(command, item);
                command.ExecuteNonQuery();
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Returns an import job by its ID.
    /// </summary>
    public ImportJobRecord? GetJob(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Job ID is required.", nameof(id));

        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText =
            "SELECT * FROM ImportJobs WHERE Id = $id;";

        command.Parameters.AddWithValue("$id", id);

        using var reader = command.ExecuteReader();

        return reader.Read() ? ReadJob(reader) : null;
    }

    /// <summary>
    /// Returns all items belonging to an import job.
    /// </summary>
    public IReadOnlyList<ImportItemRecord> GetItems(string jobId)
    {
        if (string.IsNullOrWhiteSpace(jobId))
            throw new ArgumentException("Job ID is required.", nameof(jobId));

        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
SELECT *
FROM ImportItems
WHERE JobId = $jobId
ORDER BY CreatedAtUtc, Id;";

        command.Parameters.AddWithValue("$jobId", jobId);

        using var reader = command.ExecuteReader();

        var results = new List<ImportItemRecord>();

        while (reader.Read())
            results.Add(ReadItem(reader));

        return results;
    }

    /// <summary>
    /// Returns import jobs, newest first.
    /// </summary>
    public IReadOnlyList<ImportJobRecord> GetJobs(
        int limit = 100,
        int offset = 0)
    {
        if (limit is < 1 or > 1000)
            throw new ArgumentOutOfRangeException(nameof(limit));

        if (offset < 0)
            throw new ArgumentOutOfRangeException(nameof(offset));

        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
SELECT *
FROM ImportJobs
ORDER BY StartedAtUtc DESC
LIMIT $limit OFFSET $offset;";

        command.Parameters.AddWithValue("$limit", limit);
        command.Parameters.AddWithValue("$offset", offset);

        using var reader = command.ExecuteReader();

        var results = new List<ImportJobRecord>();

        while (reader.Read())
            results.Add(ReadJob(reader));

        return results;
    }

    /// <summary>
    /// Updates an import item.
    /// </summary>
    public bool UpdateItem(ImportItemRecord item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ValidateItem(item);

        item.UpdatedAtUtc = DateTime.UtcNow;

        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
UPDATE ImportItems
SET
    SourcePath = $sourcePath,
    PlannedBaseName = $baseName,
    PlannedFullPath = $fullPath,
    PlannedMetadataPath = $metadataPath,
    PlannedThumbnailPath = $thumbnailPath,
    Status = $status,
    IssueType = $issueType,
    IssueDetails = $issueDetails,
    Resolution = $resolution,
    ResolvedBaseName = $resolvedBaseName,
    UpdatedAtUtc = $updated
WHERE Id = $id AND JobId = $jobId;";

        AddItemParameters(command, item);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Updates an import job.
    /// </summary>
    public bool UpdateJob(ImportJobRecord job)
    {
        ArgumentNullException.ThrowIfNull(job);
        ValidateJob(job);

        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
UPDATE ImportJobs
SET
    SourceType = $sourceType,
    ImportMode = $importMode,
    TargetBehavior = $targetBehavior,
    Status = $status,
    FinishedAtUtc = $finished,
    Summary = $summary
WHERE Id = $id;";

        command.Parameters.AddWithValue("$id", job.Id);
        command.Parameters.AddWithValue("$sourceType", job.SourceType);
        command.Parameters.AddWithValue("$importMode", Db(job.ImportMode));
        command.Parameters.AddWithValue("$targetBehavior", Db(job.TargetBehavior));
        command.Parameters.AddWithValue("$status", job.Status);
        command.Parameters.AddWithValue("$finished", Db(Date(job.FinishedAtUtc)));
        command.Parameters.AddWithValue("$summary", Db(job.Summary));

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Finishes an import job.
    /// </summary>
    public bool FinishJob(
        string jobId,
        string status,
        string? summary = null)
    {
        if (string.IsNullOrWhiteSpace(jobId))
            throw new ArgumentException("Job ID is required.", nameof(jobId));

        if (string.IsNullOrWhiteSpace(status))
            throw new ArgumentException("Status is required.", nameof(status));

        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
UPDATE ImportJobs
SET
    Status = $status,
    FinishedAtUtc = $finished,
    Summary = $summary
WHERE Id = $id;";

        command.Parameters.AddWithValue("$id", jobId);
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$finished", Date(DateTime.UtcNow));
        command.Parameters.AddWithValue("$summary", Db(summary));

        return command.ExecuteNonQuery() > 0;
    }

    private static void ValidateJob(ImportJobRecord job)
    {
        if (string.IsNullOrWhiteSpace(job.Id))
            throw new ArgumentException("Job ID is required.");

        if (job.SourceType is not ("Local" or "Civitai"))
            throw new ArgumentException(
                "SourceType must be Local or Civitai.");

        if (string.IsNullOrWhiteSpace(job.Status))
            throw new ArgumentException("Job status is required.");
    }

    private static void ValidateItem(ImportItemRecord item)
    {
        if (string.IsNullOrWhiteSpace(item.Id))
            throw new ArgumentException("Item ID is required.");

        if (string.IsNullOrWhiteSpace(item.JobId))
            throw new ArgumentException("Job ID is required.");

        if (string.IsNullOrWhiteSpace(item.Status))
            throw new ArgumentException("Item status is required.");
    }

    private static void AddJobParameters(
        SqliteCommand command,
        ImportJobRecord job)
    {
        command.Parameters.AddWithValue("$id", job.Id);
        command.Parameters.AddWithValue("$sourceType", job.SourceType);
        command.Parameters.AddWithValue("$importMode", Db(job.ImportMode));
        command.Parameters.AddWithValue("$targetBehavior", Db(job.TargetBehavior));
        command.Parameters.AddWithValue("$status", job.Status);
        command.Parameters.AddWithValue("$started", Date(job.StartedAtUtc));
        command.Parameters.AddWithValue("$finished", Db(Date(job.FinishedAtUtc)));
        command.Parameters.AddWithValue("$summary", Db(job.Summary));
    }

    private static void AddItemParameters(
        SqliteCommand command,
        ImportItemRecord item)
    {
        command.Parameters.AddWithValue("$id", item.Id);
        command.Parameters.AddWithValue("$jobId", item.JobId);
        command.Parameters.AddWithValue("$sourcePath", Db(item.SourcePath));
        command.Parameters.AddWithValue("$baseName", Db(item.PlannedBaseName));
        command.Parameters.AddWithValue("$fullPath", Db(item.PlannedFullPath));
        command.Parameters.AddWithValue("$metadataPath", Db(item.PlannedMetadataPath));
        command.Parameters.AddWithValue("$thumbnailPath", Db(item.PlannedThumbnailPath));
        command.Parameters.AddWithValue("$status", item.Status);
        command.Parameters.AddWithValue("$issueType", Db(item.IssueType));
        command.Parameters.AddWithValue("$issueDetails", Db(item.IssueDetails));
        command.Parameters.AddWithValue("$resolution", Db(item.Resolution));
        command.Parameters.AddWithValue("$resolvedBaseName", Db(item.ResolvedBaseName));
        command.Parameters.AddWithValue("$created", Date(item.CreatedAtUtc));
        command.Parameters.AddWithValue("$updated", Date(item.UpdatedAtUtc));
    }

    private static ImportJobRecord ReadJob(SqliteDataReader reader)
    {
        return new ImportJobRecord
        {
            Id = reader.GetString(reader.GetOrdinal("Id")),
            SourceType = reader.GetString(reader.GetOrdinal("SourceType")),
            ImportMode = S(reader, "ImportMode"),
            TargetBehavior = S(reader, "TargetBehavior"),
            Status = reader.GetString(reader.GetOrdinal("Status")),
            StartedAtUtc = ReadDate(reader, "StartedAtUtc")!.Value,
            FinishedAtUtc = ReadDate(reader, "FinishedAtUtc"),
            Summary = S(reader, "Summary")
        };
    }

    private static ImportItemRecord ReadItem(SqliteDataReader reader)
    {
        return new ImportItemRecord
        {
            Id = reader.GetString(reader.GetOrdinal("Id")),
            JobId = reader.GetString(reader.GetOrdinal("JobId")),
            SourcePath = S(reader, "SourcePath"),
            PlannedBaseName = S(reader, "PlannedBaseName"),
            PlannedFullPath = S(reader, "PlannedFullPath"),
            PlannedMetadataPath = S(reader, "PlannedMetadataPath"),
            PlannedThumbnailPath = S(reader, "PlannedThumbnailPath"),
            Status = reader.GetString(reader.GetOrdinal("Status")),
            IssueType = S(reader, "IssueType"),
            IssueDetails = S(reader, "IssueDetails"),
            Resolution = S(reader, "Resolution"),
            ResolvedBaseName = S(reader, "ResolvedBaseName"),
            CreatedAtUtc = ReadDate(reader, "CreatedAtUtc")!.Value,
            UpdatedAtUtc = ReadDate(reader, "UpdatedAtUtc")!.Value
        };
    }

    private static object Db(object? value) =>
        value ?? DBNull.Value;

    private static string Date(DateTime value) =>
        value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private static string? Date(DateTime? value) =>
        value.HasValue ? Date(value.Value) : null;

    private static string? S(SqliteDataReader reader, string name)
    {
        var ordinal = reader.GetOrdinal(name);

        return reader.IsDBNull(ordinal)
            ? null
            : reader.GetString(ordinal);
    }

    private static DateTime? ReadDate(
        SqliteDataReader reader,
        string name)
    {
        var value = S(reader, name);

        return value is null
            ? null
            : DateTime.Parse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind);
    }
}
