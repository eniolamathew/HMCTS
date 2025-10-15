using DbMigrationRunner.Classes;
using DatabaseMigrationLib.Classes;
using DatabaseMigrationLib.Factory;
using DatabaseMigrationLib.Interface;
using DbMigrationRunner.Enums;
using Npgsql;
using Polly;
using Polly.Wrap;
using System.Net.Sockets;

var builder = Host.CreateDefaultBuilder(args)
    .ConfigureLogging(logging =>
    {
        logging.ClearProviders();
        logging.AddConsole();
    })
    .ConfigureServices((hostContext, services) =>
    {
        services.AddScoped<DatabaseMigrationLib.Interface.IConnectionFactory, ConnectionFactory>();
        services.AddScoped<IUpgradeDBFactory, UpgradeDBFactory>();
        services.AddScoped<UpgradeDBProxy>();

        services.AddSingleton(provider =>
            CreateResiliencePolicy(
                provider.GetRequiredService<ILogger<Program>>(),
                provider.GetRequiredService<IConfiguration>()
            )
        );
    });

var host = builder.Build();
var logger = host.Services.GetRequiredService<ILogger<Program>>();
var config = host.Services.GetRequiredService<IConfiguration>();

try
{
    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
    var migrationResult = await RunDatabaseUpgradeAsync(host.Services);
    stopwatch.Stop();

    if (migrationResult.AllSuccess)
    {
        var completionMarkerPath = config.GetValue<string>("CompletionMarkerPath", "/tmp/migrations-complete");
        File.WriteAllText(completionMarkerPath, DateTime.UtcNow.ToString());
        
        logger.LogInformation("All migrations completed successfully in {ElapsedMilliseconds}ms", stopwatch.ElapsedMilliseconds);
        return (int)ExitCodes.Success;
    }
    else
    {
        logger.LogError("Some migrations failed. Successful: {SuccessfulCount}, Failed: {FailedCount}", 
            migrationResult.SuccessfulServices.Count, migrationResult.FailedServices.Count);
        return (int)ExitCodes.MigrationFailure;
    }
}
catch (Exception ex)
{
    logger.LogCritical(ex, "Migrations failed with critical error");
    return (int)ExitCodes.GeneralFailure;
}

AsyncPolicyWrap CreateResiliencePolicy(ILogger<Program> logger, IConfiguration config)
{
    var retryCount = config.GetValue<int>("MigrationSettings:RetryCount", 5);
    var timeoutSeconds = config.GetValue<int>("MigrationSettings:TimeoutSeconds", 30);

    var retryPolicy = Policy
        .Handle<NpgsqlException>()
        .Or<SocketException>()
        .Or<TimeoutException>()
        .WaitAndRetryAsync(
            retryCount,
            attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
            (ex, delay, attempt, ctx) =>
            {
                logger.LogWarning(ex, "Retry attempt {Attempt} failed, retrying in {Delay}s", attempt, delay.TotalSeconds);
            });

    var timeoutPolicy = Policy.TimeoutAsync(TimeSpan.FromSeconds(timeoutSeconds));
    return Policy.WrapAsync(timeoutPolicy, retryPolicy);
}


async Task<MigrationResult> RunDatabaseUpgradeAsync(IServiceProvider services)
{
    var config = services.GetRequiredService<IConfiguration>();
    var servicesToMigrate = config.GetSection("MigrationSettings:Services").Get<string[]>()
                           ?? new[] { "TaskService" };

    var result = new MigrationResult();
    
    foreach (var serviceName in servicesToMigrate)
    {
        using var scope = services.CreateScope();
        var scopedServices = scope.ServiceProvider;

        var logger = scopedServices.GetRequiredService<ILogger<Program>>();
        var policy = scopedServices.GetRequiredService<AsyncPolicyWrap>();
        var dbProxy = scopedServices.GetRequiredService<UpgradeDBProxy>();

        var serviceResult = await MigrateServiceAsync(policy, dbProxy, logger, serviceName);
        
        if (serviceResult.Success)
        {
            result.SuccessfulServices.Add(serviceName);
            logger.LogInformation("{Service} migration completed successfully", serviceName);
        }
        else
        {
            result.FailedServices.Add(serviceName, serviceResult.ErrorMessage ?? "Unknown error");
            logger.LogError("{Service} migration failed: {Error}", serviceName, serviceResult.ErrorMessage);
        }
    }
    
    return result;
}

async Task<ServiceMigrationResult> MigrateServiceAsync(AsyncPolicyWrap policy, UpgradeDBProxy dbProxy, ILogger logger, string serviceName)
{
    try
    {
        var success = await policy.ExecuteAsync(async () =>
        {

            logger.LogInformation("Starting database upgrade for {Service}...", serviceName);

            var upgradeDb = await dbProxy.GetForServiceAsync(serviceName);
            var result = await upgradeDb.UpgradeAsync();

            if (!string.IsNullOrEmpty(result))
            {
                logger.LogError("{Service} database upgrade failed: {Error}", serviceName, result);
                throw new Exception(result);
            }

            // Generate and log migration status report if available
            await LogMigrationStatus(upgradeDb, logger, serviceName);

            return true;
        });

        return new ServiceMigrationResult
        {
            Success = success,
            ServiceName = serviceName
        };
    }
    catch (TimeoutException tex)
    {
        logger.LogCritical("{Service} migration timed out: {Error}", serviceName, tex.Message);
        return new ServiceMigrationResult
        {
            Success = false,
            ServiceName = serviceName,
            ErrorMessage = $"Timeout: {tex.Message}"
        };
    }
    catch (NpgsqlException nex)
    {
        logger.LogCritical("{Service} database connection failed: {Error}", serviceName, nex.Message);
        return new ServiceMigrationResult
        {
            Success = false,
            ServiceName = serviceName,
            ErrorMessage = $"Database error: {nex.Message}"
        };
    }
    catch (Exception ex)
    {
        logger.LogCritical("{Service} critical failure during migration: {Error}", serviceName, ex.Message);
        return new ServiceMigrationResult
        {
            Success = false,
            ServiceName = serviceName,
            ErrorMessage = ex.Message
        };
    }
}


async Task LogMigrationStatus(IUpgradeDB upgradeDb, ILogger logger, string serviceName)
{

    try
    {
        var migrations = await upgradeDb.GetMigrationStatus();

        if (migrations.Count == 0)
        {
            logger.LogInformation("{Service}: No migration history found.", serviceName);
            return;
        }

        logger.LogInformation("=== {Service} Migration Summary ===", serviceName);
        logger.LogInformation("Total Migrations: {Count}", migrations.Count);
        logger.LogInformation("Successful: {SuccessCount} | Failed: {FailedCount}",
            migrations.Count(m => m.Status == "completed"),
            migrations.Count(m => m.Status == "failed"));

        foreach (var migration in migrations.OrderBy(m => m.Version))
        {
            logger.LogInformation("{FileName}", migration.FileName);
            logger.LogInformation("   Version: {Version} | Status: {Status}", migration.Version, migration.Status);
            logger.LogInformation("   Executed: {Time} by {User}", migration.ExecutedAt.ToString("yyyy-MM-dd HH:mm:ss"), migration.ExecutedBy);

            if (migration.ExecutionTime.HasValue)
                logger.LogInformation("   Duration: {Duration}ms", migration.ExecutionTime.Value.TotalMilliseconds);

            if (!string.IsNullOrEmpty(migration.ErrorMessage))
                logger.LogInformation("   Error: {Error}", migration.ErrorMessage);
        }

        logger.LogInformation("============\n");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to log detailed migration status for {Service}", serviceName);
    }
}