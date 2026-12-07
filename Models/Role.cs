using System.ComponentModel.DataAnnotations;

namespace Blog.Models;

public class Role
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Название роли обязательно")]
    [StringLength(50, MinimumLength = 2)]
    public string Name { get; set; } = "";

    // ДОБАВЬ ЭТУ СТРОКУ:
    public string NormalizedName { get; set; } = "";   // = Name.ToUpperInvariant()

    [StringLength(300)]
    public string? Description { get; set; }

    public ICollection<UserRole> UserRoles { get; set; }
}
