using DatabaseMigrationLib.Interface;
using Microsoft.Extensions.Configuration;
using System;

namespace DatabaseMigrationLib.Classes
{
    public class UpgradeDBProxy : IDisposable, IUpgradeDBProxy
    {
        private readonly IUpgradeDBFactory _factory;
        private readonly IConfiguration _config;
        private readonly IConnectionFactory _connectionFactory;
        private bool _disposed;

        public UpgradeDBProxy(
            IUpgradeDBFactory factory,
            IConfiguration config,
            IConnectionFactory connectionFactory)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        public async Task<IUpgradeDB> GetForServiceAsync(string serviceName)
        {
            if (string.IsNullOrWhiteSpace(serviceName))
                throw new ArgumentException("Service name cannot be null or empty", nameof(serviceName));

            var connectionStringKey = $"{serviceName}_CONN";
            var connectionString = _config.GetConnectionString(connectionStringKey);

            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException($"Connection string '{connectionStringKey}' not found in configuration.");

            var scriptPath = Path.Combine(
                _config["DatabaseMigration:ScriptsPath"] ?? "/app/Scripts",
                serviceName);

            if (!Directory.Exists(scriptPath))
                throw new DirectoryNotFoundException($"Migration scripts directory not found: {scriptPath}");

            var serviceConfig = CreateServiceConfiguration(_config, serviceName, connectionString, scriptPath);

            var connection = _connectionFactory.Create(connectionString);
            return await UpgradeDB.CreateAsync(connection, serviceConfig, serviceName);
        }

        private IConfiguration CreateServiceConfiguration(IConfiguration rootConfig, string serviceName, string connectionString, string scriptPath)
        {
            var connectionStringKey = $"{serviceName}_CONN";

            var inMemoryCollection = new List<KeyValuePair<string, string?>>
            {
                new($"ConnectionStrings:{connectionStringKey}", connectionString),
                new("DatabaseMigration:ServiceName", serviceName),
                new("DatabaseMigration:ScriptsPath", scriptPath),
                new("DatabaseMigration:ConfigurationCreatedAt", DateTime.UtcNow.ToString("O"))
            };

            return new ConfigurationBuilder()
                .AddConfiguration(rootConfig)
                .AddInMemoryCollection(inMemoryCollection)
                .Build();
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;
            _disposed = true;
        }

        ~UpgradeDBProxy() => Dispose(false);
    }
}