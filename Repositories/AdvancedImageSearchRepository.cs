using LoRA_Gallery.Models;
using LoRA_Gallery.Services;
using Microsoft.Data.Sqlite;

namespace LoRA_Gallery.Repositories;

/// <summary>Advanced, parameterized image search with combined LoRA, tag and availability filters.</summary>
public sealed class AdvancedImageSearchRepository
{
    private readonly SqliteConnectionFactory _connections;

    public AdvancedImageSearchRepository(SqliteConnectionFactory connections) =>
        _connections = connections ?? throw new ArgumentNullException(nameof(connections));

    public ImageSearchPage Search(ImageSearchCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        if (criteria.Page < 1) throw new ArgumentOutOfRangeException(nameof(criteria.Page));
        if (criteria.PageSize is < 1 or > 250)
            throw new ArgumentOutOfRangeException(nameof(criteria.PageSize), "Page size must be between 1 and 250.");
        if (criteria.SourceType is not null and not ("Local" or "Civitai"))
            throw new ArgumentException("SourceType must be Local or Civitai.");

        var loraIds = criteria.LoraVersionIds.Where(x => x > 0).Distinct().ToArray();
        var tagIds = criteria.TagIds.Where(x => x > 0).Distinct().ToArray();
        var orderColumn = criteria.OrderBy switch
        {
            "ImportedAtUtc" => "i.ImportedAtUtc",
            "LastModifiedUtc" => "i.LastModifiedUtc",
            "FileSizeBytes" => "i.FileSizeBytes",
            "Width" => "i.Width",
            "Height" => "i.Height",
            "Seed" => "i.Seed",
            _ => throw new ArgumentException("Unsupported sort column.", nameof(criteria))
        };
        var direction = criteria.Descending ? "DESC" : "ASC";

        var fromWhere = @"
FROM Images i
WHERE ($sourceType IS NULL OR i.SourceType = $sourceType)
  AND ($availability IS NULL OR i.IsAvailable = $availability)
  AND ($text IS NULL OR $text = '' OR
       i.Prompt LIKE $pattern OR i.NegativePrompt LIKE $pattern OR
       i.Seed LIKE $pattern OR i.Sampler LIKE $pattern OR
       i.FullRelativePath LIKE $pattern OR i.SourceUrl LIKE $pattern)
  AND ($loraFilter = 0 OR EXISTS (
       SELECT 1 FROM ImageLoraVersions ilv
       WHERE ilv.ImageId = i.Id AND ilv.LoraVersionId IN (SELECT value FROM json_each($loraIds))))
  AND ($tagFilter = 0 OR (
       CASE WHEN $matchAllTags = 1 THEN
          (SELECT COUNT(DISTINCT it.TagId) FROM ImageTags it
           WHERE it.ImageId = i.Id AND it.TagId IN (SELECT value FROM json_each($tagIds))) = $tagCount
       ELSE EXISTS (SELECT 1 FROM ImageTags it
                    WHERE it.ImageId = i.Id AND it.TagId IN (SELECT value FROM json_each($tagIds)))
       END
  ));";

        using var connection = _connections.CreateOpenConnection();
        int totalCount;
        using (var count = connection.CreateCommand())
        {
            count.CommandText = "SELECT COUNT(*) " + fromWhere;
            AddFilters(count, criteria, loraIds, tagIds);
            totalCount = Convert.ToInt32(count.ExecuteScalar());
        }

        var offset = checked((criteria.Page - 1) * criteria.PageSize);
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT i.*
" + fromWhere + $@"
ORDER BY {orderColumn} {direction}, i.Id ASC
LIMIT $limit OFFSET $offset;";
        AddFilters(command, criteria, loraIds, tagIds);
        command.Parameters.AddWithValue("$limit", criteria.PageSize);
        command.Parameters.AddWithValue("$offset", offset);

        using var reader = command.ExecuteReader();
        var items = new List<ImageRecord>();
        while (reader.Read()) items.Add(ReadImage(reader));

        return new ImageSearchPage
        {
            Items = items,
            TotalCount = totalCount,
            Page = criteria.Page,
            PageSize = criteria.PageSize
        };
    }

    private static void AddFilters(SqliteCommand command, ImageSearchCriteria criteria,
        long[] loraIds, long[] tagIds)
    {
        command.Parameters.AddWithValue("$sourceType", (object?)criteria.SourceType ?? DBNull.Value);
        command.Parameters.AddWithValue("$availability",
            criteria.IsAvailable.HasValue ? (object)(criteria.IsAvailable.Value ? 1 : 0) : DBNull.Value);
        command.Parameters.AddWithValue("$text", (object?)criteria.Text ?? DBNull.Value);
        command.Parameters.AddWithValue("$pattern", $"%{criteria.Text}%");
        command.Parameters.AddWithValue("$loraFilter", loraIds.Length > 0 ? 1 : 0);
        command.Parameters.AddWithValue("$loraIds", System.Text.Json.JsonSerializer.Serialize(loraIds));
        command.Parameters.AddWithValue("$tagFilter", tagIds.Length > 0 ? 1 : 0);
        command.Parameters.AddWithValue("$tagIds", System.Text.Json.JsonSerializer.Serialize(tagIds));
        command.Parameters.AddWithValue("$matchAllTags", criteria.MatchAllTags ? 1 : 0);
        command.Parameters.AddWithValue("$tagCount", tagIds.Length);
    }

    private static ImageRecord ReadImage(SqliteDataReader r) => new()
    {
        Id = r.GetString(r.GetOrdinal("Id")),
        SourceType = r.GetString(r.GetOrdinal("SourceType")),
        StorageMode = r.GetString(r.GetOrdinal("StorageMode")),
        FullRelativePath = r.GetString(r.GetOrdinal("FullRelativePath")),
        MetadataRelativePath = S(r, "MetadataRelativePath"),
        ThumbnailRelativePath = S(r, "ThumbnailRelativePath"),
        OriginalPath = S(r, "OriginalPath"),
        IsAvailable = r.GetInt64(r.GetOrdinal("IsAvailable")) != 0,
        FileSizeBytes = NL(r, "FileSizeBytes"),
        LastModifiedUtc = ND(r, "LastModifiedUtc"),
        Sha256 = S(r, "Sha256"),
        Width = NI(r, "Width"),
        Height = NI(r, "Height"),
        Prompt = S(r, "Prompt"),
        NegativePrompt = S(r, "NegativePrompt"),
        Seed = S(r, "Seed"),
        Sampler = S(r, "Sampler"),
        Steps = NDouble(r, "Steps"),
        Cfg = NDouble(r, "Cfg"),
        ImportedAtUtc = DateTime.Parse(r.GetString(r.GetOrdinal("ImportedAtUtc")), null,
            System.Globalization.DateTimeStyles.RoundtripKind),
        SourceImageId = NL(r, "SourceImageId"),
        SourceUrl = S(r, "SourceUrl")
    };

    private static string? S(SqliteDataReader r, string n) =>
        r.IsDBNull(r.GetOrdinal(n)) ? null : r.GetString(r.GetOrdinal(n));
    private static long? NL(SqliteDataReader r, string n) =>
        r.IsDBNull(r.GetOrdinal(n)) ? null : r.GetInt64(r.GetOrdinal(n));
    private static int? NI(SqliteDataReader r, string n) =>
        r.IsDBNull(r.GetOrdinal(n)) ? null : r.GetInt32(r.GetOrdinal(n));
    private static double? NDouble(SqliteDataReader r, string n) =>
        r.IsDBNull(r.GetOrdinal(n)) ? null : r.GetDouble(r.GetOrdinal(n));
    private static DateTime? ND(SqliteDataReader r, string n) =>
        S(r, n) is { } value ? DateTime.Parse(value, null,
            System.Globalization.DateTimeStyles.RoundtripKind) : null;
}
