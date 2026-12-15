# LoRA_Gallery – Stage 3: repository foundation

This patch adds the first repository layer on top of the existing SQLite schema v1. It does not modify existing project files or the database schema.

## Files
- `Models/ImageRecord.cs` – image index record matching the existing `Images` table.
- `Models/LoraModelRecord.cs` and `Models/LoraVersionRecord.cs` – CivitAI model/version records.
- `Services/SqliteConnectionFactory.cs` – creates connections and enables foreign keys for each connection.
- `Repositories/ImageRepository.cs` – add, get, search, update, availability update, delete.
- `Repositories/LoraRepository.cs` – transactional model/version upsert, model lookup, version listing, safetensors path update.

## Install
Copy the `Models`, `Repositories`, and `Services` folders into the existing project and merge folders. Do not replace the `.csproj`, `DatabaseService.cs`, `AppSettings.cs`, or any existing files.

Create repository instances after the database has been initialized:

```csharp
var connectionFactory = new SqliteConnectionFactory(settings.DatabasePath);
var images = new ImageRepository(connectionFactory);
var loras = new LoraRepository(connectionFactory);
```

The database must already exist and have schema version 1. This patch does not scan folders or read/write metadata JSON files. `ImageRecord` contains indexed/cache fields only; JSON remains authoritative.

All filesystem path handling remains outside repositories. If later code uses `Path`, `File`, or `Directory`, include `using System.IO;` in that file.
