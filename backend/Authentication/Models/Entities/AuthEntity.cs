using LinqToDB.Mapping;

namespace Authentication.Models.Entities
{
        [Table(Schema = "user", Name = "auth")]
        public class AuthEntity
        {
            [PrimaryKey, Column(Name = "id"), NotNull]
            public int Id { get; set; }

            [Column(Name = "email"), NotNull]
            public string Email { get; set; } = string.Empty;

            [Column(Name = "password_hash"), NotNull]
            public string PasswordHash { get; set; } = string.Empty;

            [Column(Name = "role"), NotNull]
            public string Role { get; set; } = "User";

            [Column(Name = "is_active"), NotNull]
            public bool IsActive { get; set; } = true;

            [Column(Name = "created_at"), NotNull]
            public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        }
}

