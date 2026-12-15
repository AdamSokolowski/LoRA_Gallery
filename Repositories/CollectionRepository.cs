using LoRA_Gallery.Models;
using LoRA_Gallery.Services;
using Microsoft.Data.Sqlite;

namespace LoRA_Gallery.Repositories;

public sealed class CollectionRepository
{
    private readonly SqliteConnectionFactory _connections;
    public CollectionRepository(SqliteConnectionFactory connections) =>
        _connections = connections ?? throw new ArgumentNullException(nameof(connections));

    public long Create(string name, string? description = null)
    {
        name = Normalize(name);
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO Collections(Name, Description, CreatedAtUtc)
VALUES($name, $description, $created); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$name", name);
        cmd.Parameters.AddWithValue("$description", (object?)description?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("O"));
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    public IReadOnlyList<CollectionRecord> GetAll()
    {
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT c.Id,c.Name,c.Description,c.CreatedAtUtc,COUNT(ci.ImageId)
FROM Collections c LEFT JOIN CollectionImages ci ON ci.CollectionId=c.Id
GROUP BY c.Id,c.Name,c.Description,c.CreatedAtUtc ORDER BY c.Name COLLATE NOCASE;";
        using var r = cmd.ExecuteReader();
        var result = new List<CollectionRecord>();
        while (r.Read()) result.Add(Read(r));
        return result;
    }

    public CollectionRecord? GetById(long id)
    {
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT c.Id,c.Name,c.Description,c.CreatedAtUtc,COUNT(ci.ImageId)
FROM Collections c LEFT JOIN CollectionImages ci ON ci.CollectionId=c.Id
WHERE c.Id=$id GROUP BY c.Id,c.Name,c.Description,c.CreatedAtUtc;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Read(r) : null;
    }

    public bool Rename(long id, string name, string? description = null)
    {
        name = Normalize(name);
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE Collections SET Name=$name, Description=$description WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$name", name);
        cmd.Parameters.AddWithValue("$description", (object?)description?.Trim() ?? DBNull.Value);
        return cmd.ExecuteNonQuery() > 0;
    }

    public bool Delete(long id)
    {
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM Collections WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        return cmd.ExecuteNonQuery() > 0;
    }

    public bool AddImage(long collectionId, string imageId, int sortOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(imageId)) throw new ArgumentException("Image ID is required.", nameof(imageId));
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO CollectionImages(CollectionId,ImageId,SortOrder,AddedAtUtc)
VALUES($collectionId,$imageId,$sortOrder,$added)
ON CONFLICT(CollectionId,ImageId) DO UPDATE SET SortOrder=excluded.SortOrder;";
        cmd.Parameters.AddWithValue("$collectionId", collectionId);
        cmd.Parameters.AddWithValue("$imageId", imageId);
        cmd.Parameters.AddWithValue("$sortOrder", sortOrder);
        cmd.Parameters.AddWithValue("$added", DateTime.UtcNow.ToString("O"));
        return cmd.ExecuteNonQuery() > 0;
    }

    public bool RemoveImage(long collectionId, string imageId)
    {
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM CollectionImages WHERE CollectionId=$collectionId AND ImageId=$imageId;";
        cmd.Parameters.AddWithValue("$collectionId", collectionId);
        cmd.Parameters.AddWithValue("$imageId", imageId);
        return cmd.ExecuteNonQuery() > 0;
    }

    public IReadOnlyList<string> GetImageIds(long collectionId)
    {
        using var c = _connections.CreateOpenConnection();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT ImageId FROM CollectionImages WHERE CollectionId=$id ORDER BY SortOrder,AddedAtUtc;";
        cmd.Parameters.AddWithValue("$id", collectionId);
        using var r = cmd.ExecuteReader();
        var result = new List<string>();
        while (r.Read()) result.Add(r.GetString(0));
        return result;
    }

    public void SetImageOrder(long collectionId, IReadOnlyList<string> imageIds)
    {
        ArgumentNullException.ThrowIfNull(imageIds);
        using var c = _connections.CreateOpenConnection();
        using var tx = c.BeginTransaction();
        for (var i = 0; i < imageIds.Count; i++)
        {
            using var cmd = c.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE CollectionImages SET SortOrder=$order WHERE CollectionId=$collection AND ImageId=$image;";
            cmd.Parameters.AddWithValue("$order", i);
            cmd.Parameters.AddWithValue("$collection", collectionId);
            cmd.Parameters.AddWithValue("$image", imageIds[i]);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    private static CollectionRecord Read(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0), Name = r.GetString(1),
        Description = r.IsDBNull(2) ? null : r.GetString(2),
        CreatedAtUtc = DateTime.Parse(r.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind),
        ImageCount = r.GetInt32(4)
    };

    private static string Normalize(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Collection name cannot be empty.", nameof(name));
        return name.Trim();
    }
}
