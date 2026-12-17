using LoRA_Gallery.Services;

namespace LoRA_Gallery.Repositories;

/// <summary>Manages many-to-many links between images and locally indexed LoRA versions.</summary>
public sealed class ImageLoraVersionRepository
{
    private readonly SqliteConnectionFactory _connections;

    public ImageLoraVersionRepository(SqliteConnectionFactory connections) =>
        _connections = connections ?? throw new ArgumentNullException(nameof(connections));

    public void SetForImage(string imageId, IEnumerable<long> localLoraVersionIds)
    {
        if (string.IsNullOrWhiteSpace(imageId))
            throw new ArgumentException("Image ID is required.", nameof(imageId));
        ArgumentNullException.ThrowIfNull(localLoraVersionIds);

        var ids = localLoraVersionIds.Where(id => id > 0).Distinct().ToArray();
        using var connection = _connections.CreateOpenConnection();
        using var transaction = connection.BeginTransaction();

        using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM ImageLoraVersions WHERE ImageId = $imageId;";
            delete.Parameters.AddWithValue("$imageId", imageId);
            delete.ExecuteNonQuery();
        }

        foreach (var versionId in ids)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = @"
INSERT INTO ImageLoraVersions (ImageId, LoraVersionId)
VALUES ($imageId, $versionId);";
            insert.Parameters.AddWithValue("$imageId", imageId);
            insert.Parameters.AddWithValue("$versionId", versionId);
            insert.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public IReadOnlyList<long> GetVersionIdsForImage(string imageId)
    {
        if (string.IsNullOrWhiteSpace(imageId))
            throw new ArgumentException("Image ID is required.", nameof(imageId));

        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT LoraVersionId FROM ImageLoraVersions
WHERE ImageId = $imageId ORDER BY LoraVersionId;";
        command.Parameters.AddWithValue("$imageId", imageId);
        using var reader = command.ExecuteReader();
        var result = new List<long>();
        while (reader.Read()) result.Add(reader.GetInt64(0));
        return result;
    }

    public IReadOnlyList<string> GetImageIdsForVersion(long localLoraVersionId)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT ImageId FROM ImageLoraVersions
WHERE LoraVersionId = $versionId ORDER BY ImageId;";
        command.Parameters.AddWithValue("$versionId", localLoraVersionId);
        using var reader = command.ExecuteReader();
        var result = new List<string>();
        while (reader.Read()) result.Add(reader.GetString(0));
        return result;
    }

    public bool Add(long localLoraVersionId, string imageId)
    {
        if (localLoraVersionId <= 0) throw new ArgumentOutOfRangeException(nameof(localLoraVersionId));
        if (string.IsNullOrWhiteSpace(imageId)) throw new ArgumentException("Image ID is required.", nameof(imageId));

        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO ImageLoraVersions (ImageId, LoraVersionId)
VALUES ($imageId, $versionId)
ON CONFLICT(ImageId, LoraVersionId) DO NOTHING;";
        command.Parameters.AddWithValue("$imageId", imageId);
        command.Parameters.AddWithValue("$versionId", localLoraVersionId);
        return command.ExecuteNonQuery() > 0;
    }

    public bool Remove(long localLoraVersionId, string imageId)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
DELETE FROM ImageLoraVersions
WHERE ImageId = $imageId AND LoraVersionId = $versionId;";
        command.Parameters.AddWithValue("$imageId", imageId);
        command.Parameters.AddWithValue("$versionId", localLoraVersionId);
        return command.ExecuteNonQuery() > 0;
    }
}
