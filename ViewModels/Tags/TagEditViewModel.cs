using System.ComponentModel.DataAnnotations;

namespace Blog.ViewModels.Tags;

public class TagEditViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Имя тега должно быть от 2 до 50 символов")]
    public required string Name { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
