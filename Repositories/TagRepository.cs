using LoRA_Gallery.Models;
using LoRA_Gallery.Services;
using Microsoft.Data.Sqlite;

namespace LoRA_Gallery.Repositories;

public sealed class TagRepository
{
    private readonly SqliteConnectionFactory _connections;
    public TagRepository(SqliteConnectionFactory connections) =>
        _connections = connections ?? throw new ArgumentNullException(nameof(connections));

    public long GetOrCreate(string name)
    {
        name = Normalize(name);
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO Tags(Name) VALUES($name) ON CONFLICT(Name) DO NOTHING;
SELECT Id FROM Tags WHERE Name=$name;";
        cmd.Parameters.AddWithValue("$name", name);
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    public IReadOnlyList<TagRecord> GetAll()
    {
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id, Name FROM Tags ORDER BY Name COLLATE NOCASE;";
        using var r = cmd.ExecuteReader();
        var result = new List<TagRecord>();
        while (r.Read()) result.Add(new TagRecord { Id = r.GetInt64(0), Name = r.GetString(1) });
        return result;
    }

    public IReadOnlyList<TagRecord> GetForImage(string imageId)
    {
        if (string.IsNullOrWhiteSpace(imageId)) throw new ArgumentException("Image ID is required.", nameof(imageId));
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT t.Id, t.Name FROM Tags t
INNER JOIN ImageTags it ON it.TagId=t.Id WHERE it.ImageId=$id
ORDER BY t.Name COLLATE NOCASE;";
        cmd.Parameters.AddWithValue("$id", imageId);
        using var r = cmd.ExecuteReader();
        var result = new List<TagRecord>();
        while (r.Read()) result.Add(new TagRecord { Id = r.GetInt64(0), Name = r.GetString(1) });
        return result;
    }

    public void SetForImage(string imageId, IEnumerable<string> names)
    {
        if (string.IsNullOrWhiteSpace(imageId)) throw new ArgumentException("Image ID is required.", nameof(imageId));
        ArgumentNullException.ThrowIfNull(names);
        var values = names.Where(x => !string.IsNullOrWhiteSpace(x)).Select(Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        using var c = _connections.CreateOpenConnection();
        using var tx = c.BeginTransaction();
        using (var delete = c.CreateCommand())
        {
            delete.Transaction = tx;
            delete.CommandText = "DELETE FROM ImageTags WHERE ImageId=$id;";
            delete.Parameters.AddWithValue("$id", imageId);
            delete.ExecuteNonQuery();
        }

        foreach (var name in values)
        {
            long tagId;
            using (var upsert = c.CreateCommand())
            {
                upsert.Transaction = tx;
                upsert.CommandText = @"INSERT INTO Tags(Name) VALUES($name) ON CONFLICT(Name) DO NOTHING;
SELECT Id FROM Tags WHERE Name=$name;";
                upsert.Parameters.AddWithValue("$name", name);
                tagId = Convert.ToInt64(upsert.ExecuteScalar());
            }
            using var link = c.CreateCommand();
            link.Transaction = tx;
            link.CommandText = "INSERT INTO ImageTags(ImageId, TagId) VALUES($imageId, $tagId);";
            link.Parameters.AddWithValue("$imageId", imageId);
            link.Parameters.AddWithValue("$tagId", tagId);
            link.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public bool DeleteUnused(long tagId)
    {
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"DELETE FROM Tags WHERE Id=$id
AND NOT EXISTS(SELECT 1 FROM ImageTags WHERE TagId=$id);";
        cmd.Parameters.AddWithValue("$id", tagId);
        return cmd.ExecuteNonQuery() > 0;
    }

    private static string Normalize(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Tag name cannot be empty.", nameof(name));
        return name.Trim();
    }
}
