namespace Task.Models.Domain
{
    public class TaskAddDomainEntity
    {
        public required string CaseNumber { get; set; }

        public required string Title { get; set; }

        public required string Description { get; set; }

        public required string Status { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}
