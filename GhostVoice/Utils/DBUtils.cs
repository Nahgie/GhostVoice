using LinqToDB;
using LinqToDB.Data;
using Microsoft.Data.Sqlite;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GhostVoice.Utils;

public static partial class DBUtils
{
    private const string DataFolderName = "DATA";
    private const string DbFileName = "GhostVoice.db";
    private static readonly Lock WriteLock = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private static string DbDirectoryPath { get; } = AppPaths.FromExe(DataFolderName);
    private static string DbFilePath { get; } = Path.Combine(DbDirectoryPath, DbFileName);
    private static string ConnectionString { get; } = new SqliteConnectionStringBuilder
    {
        DataSource = DbFilePath,
        Mode = SqliteOpenMode.ReadWriteCreate,
        Cache = SqliteCacheMode.Shared,
        ForeignKeys = true,
        Pooling = true,
        DefaultTimeout = 5,
    }.ToString();
    private static DataOptions ConnectionOptions { get; } =
        new DataOptions().UseConnectionString(ProviderName.SQLiteMS, ConnectionString);

    public static void Initialize()
    {
        using DataConnection db = CreateConnection();
        CreateTables(db);
        MigrateSchema(db);
        OptimizeSQLite(db);
        CreateIndexes(db);
        ImportJsonProfilesIfNeeded(db);
        LogUtils.Info($"Database initialized. Path={DbFilePath}");
    }

    private static DataConnection CreateConnection()
    {
        Directory.CreateDirectory(DbDirectoryPath);

        DataConnection db = new(ConnectionOptions);
        db.CommandTimeout = 5;
        db.Execute("PRAGMA foreign_keys = ON;");

        return db;
    }
}
