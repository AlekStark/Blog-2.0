using System.ComponentModel.DataAnnotations;

namespace Blog.ViewModels.Tags;

public class TagCreateViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Название обязательно")]
    [StringLength(50, MinimumLength = 2)]
    public string Name { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
