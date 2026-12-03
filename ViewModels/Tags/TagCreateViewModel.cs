using System.ComponentModel.DataAnnotations;

namespace Blog.ViewModels.Tags;

public class TagCreateViewModel
{
    [Required(ErrorMessage = "Название обязательно")]
    [StringLength(50, MinimumLength = 2)]
    public string Name { get; set; } = "";
}
