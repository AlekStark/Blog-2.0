using System.ComponentModel.DataAnnotations;

namespace Blog.ViewModels.Users;

// Модель для регистрации
public class RegisterViewModel
{
    [Required]
    [Display(Name = "Логин")]
    public required string Username { get; set; }

    [Required]
    [EmailAddress]
    [Display(Name = "Email")]
    public required string Email { get; set; }

    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Пароль")]
    public required string Password { get; set; }

    [Compare("Password", ErrorMessage = "Пароли не совпадают")]
    [DataType(DataType.Password)] 
    public string ConfirmPassword { get; set; } = "";

    [Display(Name = "Роль")]
    public string? Role { get; set; } = "Пользователь";
}
