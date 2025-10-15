namespace Task.Models.Domain
{
    public class TaskUpdateDomainEntity
    {
        public int Id { get; set; }

        public required string CaseNumber { get; set; }

        public required string Title { get; set; }

        public required string Description { get; set; }

        public required string Status { get; set; }

        public DateTime CreatedDate { get; set; }

        public bool IsDeleted { get; set; }
    }
}
