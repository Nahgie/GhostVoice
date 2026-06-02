using GhostVoice.Models;
using LinqToDB;
using LinqToDB.Data;

namespace GhostVoice.Utils;

public static partial class DBUtils
{
    private const int CurrentSchemaVersion = 5;
    private const string GetSchemaVersionSql = "PRAGMA user_version;";
    private static readonly string SetSchemaVersionSql = $"PRAGMA user_version = {CurrentSchemaVersion};";
    private const string EnableIncrementalVacuumSql = "PRAGMA auto_vacuum=INCREMENTAL;";
    private const string HasStepAutoPlayNextColumnSql =
        "SELECT COUNT(*) FROM pragma_table_info('Steps') WHERE name = 'AutoPlayNext';";
    private const string AddStepAutoPlayNextColumnSql =
        "ALTER TABLE Steps ADD COLUMN AutoPlayNext INTEGER NOT NULL DEFAULT 0;";
    private const string HasStepOriginalScriptTextColumnSql =
        "SELECT COUNT(*) FROM pragma_table_info('Steps') WHERE name = 'OriginalScriptText';";
    private const string AddStepOriginalScriptTextColumnSql =
        "ALTER TABLE Steps ADD COLUMN OriginalScriptText TEXT NOT NULL DEFAULT '';";
    private static readonly string[] SQLiteOptimizationSqls =
    [
        EnableIncrementalVacuumSql,
        "PRAGMA journal_mode=WAL;",
        "PRAGMA synchronous=NORMAL;",
        "PRAGMA busy_timeout=5000;",
        "PRAGMA temp_store=MEMORY;",
        "PRAGMA optimize;",
    ];
    private static readonly string[] IndexSqls =
    [
        """
        CREATE INDEX IF NOT EXISTS IX_Steps_ProfileId_SortOrder
        ON Steps(ProfileId, SortOrder);
        """,
        """
        CREATE INDEX IF NOT EXISTS IX_AudioCache_LanguageCode_VoiceName
        ON AudioCache(LanguageCode, VoiceName);
        """,
    ];

    private static void CreateTables(DataConnection db)
    {
        db.CreateTable<VoiceProfile>(tableOptions: TableOptions.CreateIfNotExists);
        db.CreateTable<VoiceScriptStep>(tableOptions: TableOptions.CreateIfNotExists);
        db.CreateTable<AudioCacheEntry>(tableOptions: TableOptions.CreateIfNotExists);
        db.CreateTable<AppSetting>(tableOptions: TableOptions.CreateIfNotExists);
        LogUtils.Info("Database tables checked.");
    }

    private static void MigrateSchema(DataConnection db)
    {
        int version = db.Execute<int>(GetSchemaVersionSql);
        if (version < CurrentSchemaVersion)
        {
            if (version < 3)
            {
                db.Execute(EnableIncrementalVacuumSql);
                LogUtils.Info("Database incremental vacuum setting checked.");
            }

            if (version < 4)
                EnsureStepAutoPlayNextColumn(db);

            if (version < 5)
                EnsureStepOriginalScriptTextColumn(db);

            db.Execute(SetSchemaVersionSql);
            LogUtils.Info($"Database schema migrated. PreviousVersion={version}, CurrentVersion={CurrentSchemaVersion}");
        }
        else
        {
            LogUtils.Info($"Database schema is current. Version={version}");
        }
    }

    private static void OptimizeSQLite(DataConnection db)
    {
        ExecuteAll(db, SQLiteOptimizationSqls);
        LogUtils.Info("SQLite optimization PRAGMAs applied.");
    }

    private static void CreateIndexes(DataConnection db)
    {
        ExecuteAll(db, IndexSqls);
        LogUtils.Info("Database indexes checked.");
    }

    private static void ExecuteAll(DataConnection db, IEnumerable<string> sqls)
    {
        foreach (string sql in sqls)
            db.Execute(sql);
    }

    private static void EnsureStepAutoPlayNextColumn(DataConnection db)
    {
        int columnCount = db.Execute<int>(HasStepAutoPlayNextColumnSql);
        if (columnCount > 0)
        {
            LogUtils.Info("Step auto play column already exists.");
            return;
        }

        db.Execute(AddStepAutoPlayNextColumnSql);
        LogUtils.Info("Step auto play column added.");
    }

    private static void EnsureStepOriginalScriptTextColumn(DataConnection db)
    {
        int columnCount = db.Execute<int>(HasStepOriginalScriptTextColumnSql);
        if (columnCount > 0)
        {
            LogUtils.Info("Step original script column already exists.");
            return;
        }

        db.Execute(AddStepOriginalScriptTextColumnSql);
        LogUtils.Info("Step original script column added.");
    }
}
