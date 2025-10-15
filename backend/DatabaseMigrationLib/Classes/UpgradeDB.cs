using Npgsql;
using Serilog;
using MicroServices.DataAccess.Interfaces;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;
using System.Text;
using System.Security.Cryptography;
using DatabaseMigrationLib.Interface;

namespace DatabaseMigrationLib.Classes
{
    public class UpgradeDB : IUpgradeDB
    {
        private readonly IConnection _connection;
        private readonly string _scriptsPath;
        private readonly string _mutablePath;
        private readonly string _schemaName;
        private readonly string _historyTableName;
        private readonly string _upgradeRoleName;
        private readonly string _dbUserName;
        private readonly string _dbName;

        private UpgradeDB(IConnection connection, IConfiguration configuration, string serviceName)
        {
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));

            var connectionStringKey = $"{serviceName}_CONN";
            var connectionString = configuration[connectionStringKey]
                ?? throw new InvalidOperationException($"Missing {connectionStringKey} in configuration");

            Log.Information("Using connection string ({Key}): {ConnectionString}", connectionStringKey, connectionString);

            _scriptsPath = configuration["DatabaseMigration:ScriptsPath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "Scripts");
            _mutablePath = configuration["DatabaseMigration:MutablePath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "Mutable");
            _schemaName = configuration["DatabaseMigration:SchemaName"] ?? "upgrade";
            _historyTableName = configuration["DatabaseMigration:HistoryTableName"] ?? "upgrade_history";
            _upgradeRoleName = configuration["DatabaseMigration:UpgradeRoleName"] ?? "upgrade";
            _dbName = configuration["DatabaseMigration:DatabaseName"] ?? new NpgsqlConnectionStringBuilder(connectionString).Database
                ?? throw new InvalidOperationException("Database name not specified");
            _dbUserName = new NpgsqlConnectionStringBuilder(connectionString).Username
                ?? throw new InvalidOperationException("Database username not specified in connection string");
        }

        public static async Task<UpgradeDB> CreateAsync(IConnection connection, IConfiguration configuration, string serviceName)
        {
            var instance = new UpgradeDB(connection, configuration, serviceName);
            await instance.InitializeDatabase();
            return instance;
        }

        private async Task InitializeDatabase()
        {
            if (!await UpgradeHistoryTableExists())
            {
                Log.Information("Creating upgrade history infrastructure...");
                await ExecuteScriptTransactionAsync(GetBaseSchemaScript());
            }
        }

        private string GetBaseSchemaScript() => $@"
        DO $$
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = '{_upgradeRoleName}') THEN
                CREATE ROLE {_upgradeRoleName} WITH NOLOGIN;
                COMMENT ON ROLE {_upgradeRoleName} IS 'Role for managing database migrations';
            END IF;

            IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = '{_dbUserName}') THEN
                CREATE ROLE {_dbUserName} WITH LOGIN;
                COMMENT ON ROLE {_dbUserName} IS 'Application role for task services';
            END IF;
        END $$;

        CREATE SCHEMA IF NOT EXISTS {_schemaName} AUTHORIZATION {_upgradeRoleName};

        CREATE TABLE IF NOT EXISTS {_schemaName}.{_historyTableName} (
            id SERIAL PRIMARY KEY,
            upgraded_on TIMESTAMPTZ NOT NULL DEFAULT NOW(),
            version INT NOT NULL CHECK (version >= 0),
            file_name TEXT NOT NULL CHECK (file_name ~ '^\d{{3}}_[a-zA-Z0-9_-]+\.sql$'),
            checksum TEXT NOT NULL,
            status TEXT NOT NULL,
            error_message TEXT,
            execution_time INTERVAL,
            executed_by TEXT DEFAULT current_user
        );

        CREATE INDEX IF NOT EXISTS idx_upgrade_history_version 
            ON {_schemaName}.{_historyTableName}(version);

        CREATE INDEX IF NOT EXISTS idx_upgrade_history_filename 
            ON {_schemaName}.{_historyTableName}(file_name);

        CREATE INDEX IF NOT EXISTS idx_upgrade_history_status 
            ON {_schemaName}.{_historyTableName}(status);

        GRANT USAGE ON SCHEMA {_schemaName} TO {_dbUserName};
        GRANT SELECT, INSERT ON {_schemaName}.{_historyTableName} TO {_dbUserName};
        GRANT USAGE, SELECT ON SEQUENCE {_schemaName}.{_historyTableName}_id_seq TO {_dbUserName};
        ";

        public async Task<string> UpgradeAsync()
        {
            try
            {
                Log.Information("Starting database upgrade process...");
                var versionedResult = await RunVersionedMigrations();
                if (!string.IsNullOrEmpty(versionedResult)) return versionedResult;

                var mutableResult = await RunMutableMigrations();
                return mutableResult;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database upgrade failed");
                return $"Upgrade failed: {ex.Message}";
            }
        }

        private async Task<string> RunVersionedMigrations()
        {
            if (!Directory.Exists(_scriptsPath))
            {
                Log.Warning("Scripts directory not found at {Path}", _scriptsPath);
                return string.Empty;
            }

            var files = Directory.GetFiles(_scriptsPath, "*.sql")
                .OrderBy(f => Path.GetFileName(f))
                .ToList();

            Log.Information("Found {Count} versioned migration files", files.Count);

            foreach (var file in files)
            {
                var fileName = Regex.Replace(Path.GetFileName(file), @"\s", "");
                Log.Debug("Inserting filename: '{FileName}' (length: {Length})", fileName, fileName.Length);

                Log.Debug("Processing migration: {FileName}", fileName);

                if (await IsScriptAlreadyExecuted(fileName))
                {
                    Log.Information("Migration {FileName} already executed, skipping", fileName);
                    continue;
                }

                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    var script = await File.ReadAllTextAsync(file);
                    await ExecuteScriptTransactionAsync(script);

                    stopwatch.Stop();

                    await RecordMigrationSuccess(
                        version: ExtractVersionNumber(fileName),
                        fileName: fileName,
                        checksum: CalculateChecksum(script),
                        executionTime: stopwatch.Elapsed
                    );

                    Log.Information("Successfully executed migration {FileName} in {ElapsedMs}ms",
                        fileName, stopwatch.ElapsedMilliseconds);
                }
                catch (Exception ex)
                {
                    stopwatch.Stop();
                    await RecordMigrationFailure(
                        version: ExtractVersionNumber(fileName),
                        fileName: fileName,
                        checksum: CalculateChecksum(await File.ReadAllTextAsync(file)),
                        error: ex.Message,
                        executionTime: stopwatch.Elapsed
                    );

                    Log.Error(ex, "Migration failed: {FileName}", fileName);
                    return $"Migration failed in {fileName}: {ex.Message}";
                }
            }

            Log.Information("All versioned migrations completed successfully");
            return string.Empty;
        }

        private async Task<string> RunMutableMigrations()
        {
            if (!Directory.Exists(_mutablePath))
            {
                Log.Information("No mutable migrations directory found at {Path}", _mutablePath);
                return string.Empty;
            }

            var files = Directory.GetFiles(_mutablePath, "*.sql");
            Log.Information("Found {Count} mutable migration files", files.Length);

            foreach (var file in files)
            {
                var fileName = Regex.Replace(Path.GetFileName(file), @"\s", "");
                Log.Debug("Inserting filename: '{FileName}' (length: {Length})", fileName, fileName.Length);

                Log.Debug("Processing mutable script: {FileName}", fileName);

                try
                {
                    var script = (await File.ReadAllTextAsync(file))
                        .Replace("db_name_placeholder", _dbName)
                        .Replace("TO upgrade", $"TO {_dbUserName}");

                    await ExecuteScriptTransactionAsync(script);
                    Log.Information("Executed mutable script {FileName}", fileName);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Mutable script failed: {FileName}", fileName);
                    return $"Mutable script {fileName} failed: {ex.Message}";
                }
            }

            Log.Information("All mutable migrations completed successfully");
            return string.Empty;
        }

        private async Task ExecuteScriptTransactionAsync(string script)
        {
            var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
                .Where(b => !string.IsNullOrWhiteSpace(b));

            using var transaction = await _connection.BeginTransactionAsync();
            try
            {
                foreach (var batch in batches)
                {
                    await _connection.ExecuteQueryAsync(batch);
                }
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task<bool> UpgradeHistoryTableExists()
        {
            var sql = $@"SELECT EXISTS (
                SELECT 1 FROM information_schema.tables 
                WHERE table_schema = '{_schemaName.Replace("'", "''")}' 
                AND table_name = '{_historyTableName.Replace("'", "''")}'
            )";
            return await _connection.ExecuteScalarAsync<bool>(sql);
        }

        private async Task<bool> IsScriptAlreadyExecuted(string fileName)
        {
            var sql = $@"
            SELECT COUNT(1) 
            FROM {_schemaName}.{_historyTableName} 
            WHERE file_name = '{fileName.Replace("'", "''")}'
            AND status = 'completed'";
            var count = await _connection.ExecuteScalarAsync<int>(sql);
            return count > 0;
        }

        private async Task RecordMigrationSuccess(int version, string fileName, string checksum, TimeSpan executionTime)
        {
            var sql = $@"
            INSERT INTO {_schemaName}.{_historyTableName} 
            (version, file_name, checksum, status, execution_time) 
            VALUES (
                {version}, 
                '{fileName.Replace("'", "''")}', 
                '{checksum.Replace("'", "''")}',
                'completed',
                '{executionTime}'
            )";
            await _connection.ExecuteQueryAsync(sql);
        }

        private async Task RecordMigrationFailure(int version, string fileName, string checksum, string error, TimeSpan executionTime)
        {
            var sql = $@"
            INSERT INTO {_schemaName}.{_historyTableName} 
            (version, file_name, checksum, status, error_message, execution_time) 
            VALUES (
                {version}, 
                '{fileName.Replace("'", "''")}', 
                '{checksum.Replace("'", "''")}',
                'failed', 
                '{error.Replace("'", "''")}',
                '{executionTime}'
            )";
            await _connection.ExecuteQueryAsync(sql);
        }

        public async Task<List<MigrationRecord>> GetMigrationStatus()
        {
            var sql = $@"
            SELECT 
                file_name as FileName,
                upgraded_on as ExecutedAt,
                status as Status,
                version as Version,
                error_message as ErrorMessage,
                execution_time as ExecutionTime,
                executed_by as ExecutedBy
            FROM {_schemaName}.{_historyTableName} 
            ORDER BY version, upgraded_on";
            return (await _connection.QueryAsync<MigrationRecord>(sql)).ToList();
        }

        public async Task<string> GenerateStatusReport()
        {
            var migrations = await GetMigrationStatus();
            var report = new StringBuilder();

            report.AppendLine("=== DATABASE MIGRATION STATUS REPORT ===");
            report.AppendLine($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            report.AppendLine($"Database: {_dbName}");
            report.AppendLine();

            var successful = migrations.Count(m => m.Status == "completed");
            var failed = migrations.Count(m => m.Status == "failed");

            report.AppendLine($"Total Migrations: {migrations.Count}");
            report.AppendLine($"Successful: {successful}");
            report.AppendLine($"Failed: {failed}");
            report.AppendLine();

            foreach (var migration in migrations)
            {
                var statusIcon = migration.Status == "completed" ? "completed" : "failed";
                report.AppendLine($"{statusIcon} {migration.FileName}");
                report.AppendLine($"   Version: {migration.Version} | Status: {migration.Status}");
                report.AppendLine($"   Executed: {migration.ExecutedAt:yyyy-MM-dd HH:mm:ss} by {migration.ExecutedBy}");

                if (migration.ExecutionTime.HasValue)
                    report.AppendLine($"Duration: {migration.ExecutionTime.Value.TotalMilliseconds}ms");

                if (!string.IsNullOrEmpty(migration.ErrorMessage))
                    report.AppendLine($"Error: {migration.ErrorMessage}");

                report.AppendLine();
            }

            return report.ToString();
        }

        private int ExtractVersionNumber(string fileName)
        {
            var match = Regex.Match(fileName, @"^(\d{3})");
            return match.Success ? int.Parse(match.Groups[1].Value) : 0;
        }

        private string CalculateChecksum(string content)
        {
            using var sha = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(content);
            var hash = sha.ComputeHash(bytes);
            return BitConverter.ToString(hash).Replace("-", "");
        }
    }

    public class MigrationRecord
    {
        public string FileName { get; set; } = string.Empty;
        public DateTime ExecutedAt { get; set; }
        public string Status { get; set; } = string.Empty;
        public int Version { get; set; }
        public string? ErrorMessage { get; set; }
        public TimeSpan? ExecutionTime { get; set; }
        public string ExecutedBy { get; set; } = string.Empty;
    }
}
