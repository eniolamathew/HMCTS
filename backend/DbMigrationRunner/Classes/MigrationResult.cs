namespace DbMigrationRunner.Classes
{
    public class MigrationResult
    {
        public List<string> SuccessfulServices { get; set; } = new List<string>();
        public Dictionary<string, string> FailedServices { get; set; } = new Dictionary<string, string>();
        public bool AllSuccess => FailedServices.Count == 0;
    }
}