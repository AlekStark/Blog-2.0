namespace Blog.Models;

public class User
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public required string Username { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required ICollection<UserRole> UserRoles { get; set; }
    public ICollection<Article> Articles { get; set; } = [];
}