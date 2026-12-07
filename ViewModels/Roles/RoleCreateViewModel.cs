using System.ComponentModel.DataAnnotations;

namespace Blog.ViewModels.Roles;

public class RoleCreateViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Название роли обязательно")]
    [StringLength(50, MinimumLength = 2)]
    [Display(Name = "Название роли")]
    public string Name { get; set; } = "";

    [StringLength(300)]
    [Display(Name = "Описание")]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }
}