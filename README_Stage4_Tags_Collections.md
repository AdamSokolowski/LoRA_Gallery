# Stage 4 – Tags and Collections

Copy the `Models` and `Repositories` folders into the project. These are additive files;
do not replace existing files and do not change the .csproj or NuGet versions.

Added:
- `TagRecord` and `CollectionRecord`
- `TagRepository`: GetOrCreate, GetAll, GetForImage, SetForImage, DeleteUnused
- `CollectionRepository`: Create, GetAll, GetById, Rename, Delete, AddImage,
  RemoveImage, GetImageIds, SetImageOrder

`SetForImage` replaces the image's tag assignments atomically.
Tags are trimmed and unique case-insensitively using the existing schema.
Deleting a collection does not delete images; foreign-key cascade removes membership rows.
No image JSON or image files are modified. JSON remains the source of truth for metadata.

Build with `dotnet build`.
