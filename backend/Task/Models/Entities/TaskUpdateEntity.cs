using LinqToDB.Mapping;

namespace Task.Models.Entities
{
    [Table(Schema = "task", Name = "tasks")]
    public class TaskUpdateEntity
    {
        [PrimaryKey, Identity, Column(Name = "id"), NotNull]
        public int Id { get; set; }

        [Column(Name = "casenumber"), NotNull]
        public string CaseNumber { get; set; } = string.Empty;

        [Column(Name = "title"), NotNull]
        public string Title { get; set; } = string.Empty;

        [Column(Name = "description"), NotNull]
        public string Description { get; set; } = string.Empty;

        [Column(Name = "status"), NotNull]
        public string Status { get; set; } = string.Empty;

        [Column(Name = "createddate"), NotNull]
        public DateTime CreatedDate { get; set; }

        [Column(Name = "isdeleted"), NotNull]
        public bool IsDeleted { get; set; }
    }
}
