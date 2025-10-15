namespace DbMigrationRunner.Classes
{
    public class ServiceMigrationResult
        {
            public bool Success { get; set; }
            public string ServiceName { get; set; } = string.Empty;
            public string? ErrorMessage { get; set; }
        }
}