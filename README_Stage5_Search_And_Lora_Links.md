# LoRA_Gallery – Stage 5: image–LoRA links and advanced search

## Added files
- `Models/ImageSearchCriteria.cs`
- `Models/ImageSearchPage.cs`
- `Repositories/ImageLoraVersionRepository.cs`
- `Repositories/AdvancedImageSearchRepository.cs`

No existing files, schema, project settings, or NuGet package versions are changed.

## Important ID convention
`ImageLoraVersionRepository` and `ImageSearchCriteria.LoraVersionIds` use the local
primary key `LoraVersions.Id`, not the external CivitAI `CivitaiVersionId`.

## Link API
```csharp
var links = new ImageLoraVersionRepository(connectionFactory);
links.SetForImage(imageId, new[] { localLoraVersionId1, localLoraVersionId2 });
var versions = links.GetVersionIdsForImage(imageId);
var imageIds = links.GetImageIdsForVersion(localLoraVersionId);
```

## Advanced search API
```csharp
var search = new AdvancedImageSearchRepository(connectionFactory);
var page = search.Search(new ImageSearchCriteria
{
    Text = "portrait",
    SourceType = "Civitai",
    IsAvailable = true,
    LoraVersionIds = new[] { localLoraVersionId },
    TagIds = new[] { tagId1, tagId2 },
    MatchAllTags = false, // false = any selected tag; true = all selected tags
    OrderBy = "ImportedAtUtc",
    Descending = true,
    Page = 1,
    PageSize = 60
});
```

Allowed sort keys: `ImportedAtUtc`, `LastModifiedUtc`, `FileSizeBytes`,
`Width`, `Height`, `Seed`. Page size is restricted to 1–250.
All user values are SQL parameters; only the sort column is selected from a fixed whitelist.
JSON1 (`json_each`) is used to pass arrays of selected IDs without generating dynamic SQL.
The SQLite library bundled with the project should be checked for JSON1 support on first runtime test.

## Scope
This stage only creates the indexed image-to-LoRA relation and query layer.
It does not parse metadata JSON, infer LoRA usage from prompts, or modify image files.
