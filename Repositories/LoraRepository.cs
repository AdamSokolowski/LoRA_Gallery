using LoRA_Gallery.Models;
using LoRA_Gallery.Services;
using Microsoft.Data.Sqlite;

namespace LoRA_Gallery.Repositories;

/// <summary>Stores CivitAI model and version records.</summary>
public sealed class LoraRepository
{
    private readonly SqliteConnectionFactory _connections;
    public LoraRepository(SqliteConnectionFactory connections) => _connections = connections ?? throw new ArgumentNullException(nameof(connections));

    /// <summary>Inserts or updates a model and its version atomically; returns the local version row ID.</summary>
    public long SaveModelAndVersion(LoraModelRecord model, LoraVersionRecord version)
    {
        ArgumentNullException.ThrowIfNull(model); ArgumentNullException.ThrowIfNull(version);
        if (model.CivitaiModelId <= 0) throw new ArgumentException("A positive CivitAI model ID is required.", nameof(model));
        if (version.CivitaiVersionId <= 0) throw new ArgumentException("A positive CivitAI version ID is required.", nameof(version));
        if (string.IsNullOrWhiteSpace(model.Title)) throw new ArgumentException("Model title is required.", nameof(model));

        using var connection = _connections.CreateOpenConnection();
        using var transaction = connection.BeginTransaction();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = @"
INSERT INTO LoraModels (CivitaiModelId, Title, Creator, ModelJsonPath, CreatedAtUtc, UpdatedAtUtc)
VALUES ($civitaiId, $title, $creator, $jsonPath, $created, $updated)
ON CONFLICT(CivitaiModelId) DO UPDATE SET
 Title=excluded.Title, Creator=excluded.Creator, ModelJsonPath=excluded.ModelJsonPath,
 UpdatedAtUtc=excluded.UpdatedAtUtc;";
            command.Parameters.AddWithValue("$civitaiId", model.CivitaiModelId);
            command.Parameters.AddWithValue("$title", model.Title);
            command.Parameters.AddWithValue("$creator", Db(model.Creator));
            command.Parameters.AddWithValue("$jsonPath", Db(model.ModelJsonPath));
            command.Parameters.AddWithValue("$created", Db(Date(model.CreatedAtUtc)));
            command.Parameters.AddWithValue("$updated", Date(model.UpdatedAtUtc ?? DateTime.UtcNow));
            command.ExecuteNonQuery();
        }

        long modelId;
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT Id FROM LoraModels WHERE CivitaiModelId=$id;";
            command.Parameters.AddWithValue("$id", model.CivitaiModelId);
            modelId = (long)(command.ExecuteScalar() ?? throw new InvalidOperationException("Could not retrieve saved LoRA model."));
        }

        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = @"
INSERT INTO LoraVersions (ModelId, CivitaiVersionId, VersionName, BaseModel, BaseModelType,
 SafetensorsFileName, SafetensorsPath, TrainedWordsJson)
VALUES ($modelId, $versionId, $name, $baseModel, $baseModelType, $fileName, $filePath, $words)
ON CONFLICT(CivitaiVersionId) DO UPDATE SET
 ModelId=excluded.ModelId, VersionName=excluded.VersionName, BaseModel=excluded.BaseModel,
 BaseModelType=excluded.BaseModelType, SafetensorsFileName=excluded.SafetensorsFileName,
 SafetensorsPath=excluded.SafetensorsPath, TrainedWordsJson=excluded.TrainedWordsJson;";
            command.Parameters.AddWithValue("$modelId", modelId);
            command.Parameters.AddWithValue("$versionId", version.CivitaiVersionId);
            command.Parameters.AddWithValue("$name", Db(version.VersionName));
            command.Parameters.AddWithValue("$baseModel", Db(version.BaseModel));
            command.Parameters.AddWithValue("$baseModelType", Db(version.BaseModelType));
            command.Parameters.AddWithValue("$fileName", Db(version.SafetensorsFileName));
            command.Parameters.AddWithValue("$filePath", Db(version.SafetensorsPath));
            command.Parameters.AddWithValue("$words", Db(version.TrainedWordsJson));
            command.ExecuteNonQuery();
        }

        long versionId;
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT Id FROM LoraVersions WHERE CivitaiVersionId=$id;";
            command.Parameters.AddWithValue("$id", version.CivitaiVersionId);
            versionId = (long)(command.ExecuteScalar() ?? throw new InvalidOperationException("Could not retrieve saved LoRA version."));
        }
        transaction.Commit();
        return versionId;
    }

    public LoraModelRecord? GetModelByCivitaiId(long civitaiModelId)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM LoraModels WHERE CivitaiModelId=$id;";
        command.Parameters.AddWithValue("$id", civitaiModelId);
        using var r = command.ExecuteReader();
        if (!r.Read()) return null;
        return new LoraModelRecord
        {
            Id = r.GetInt64(r.GetOrdinal("Id")), CivitaiModelId = r.GetInt64(r.GetOrdinal("CivitaiModelId")),
            Title = r.GetString(r.GetOrdinal("Title")), Creator = S(r, "Creator"), ModelJsonPath = S(r, "ModelJsonPath"),
            CreatedAtUtc = NDate(r, "CreatedAtUtc"), UpdatedAtUtc = NDate(r, "UpdatedAtUtc")
        };
    }

    public IReadOnlyList<LoraVersionRecord> GetVersions(long localModelId)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM LoraVersions WHERE ModelId=$id ORDER BY VersionName COLLATE NOCASE;";
        command.Parameters.AddWithValue("$id", localModelId);
        using var r = command.ExecuteReader();
        var list = new List<LoraVersionRecord>();
        while (r.Read()) list.Add(new LoraVersionRecord
        {
            Id = r.GetInt64(r.GetOrdinal("Id")), ModelId = r.GetInt64(r.GetOrdinal("ModelId")),
            CivitaiVersionId = r.GetInt64(r.GetOrdinal("CivitaiVersionId")), VersionName = S(r, "VersionName"),
            BaseModel = S(r, "BaseModel"), BaseModelType = S(r, "BaseModelType"),
            SafetensorsFileName = S(r, "SafetensorsFileName"), SafetensorsPath = S(r, "SafetensorsPath"),
            TrainedWordsJson = S(r, "TrainedWordsJson")
        });
        return list;
    }

    public bool UpdateSafetensorsPath(long civitaiVersionId, string? path)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE LoraVersions SET SafetensorsPath=$path WHERE CivitaiVersionId=$id;";
        command.Parameters.AddWithValue("$path", Db(path)); command.Parameters.AddWithValue("$id", civitaiVersionId);
        return command.ExecuteNonQuery() > 0;
    }

    private static object Db(object? value) => value ?? DBNull.Value;
    private static string? Date(DateTime? value) => value?.ToUniversalTime().ToString("O");
    private static string Date(DateTime value) => value.ToUniversalTime().ToString("O");
    private static string? S(SqliteDataReader r, string n) => r.IsDBNull(r.GetOrdinal(n)) ? null : r.GetString(r.GetOrdinal(n));
    private static DateTime? NDate(SqliteDataReader r, string n) => S(r, n) is { } value ? DateTime.Parse(value, null, System.Globalization.DateTimeStyles.RoundtripKind) : null;
}
