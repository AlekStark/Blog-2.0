using System.ComponentModel.DataAnnotations;

namespace Blog.ViewModels.Users
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Логин обязателен")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Пароль обязателен")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Display(Name = "Запомнить меня")]
        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; } // Куда перенаправить после входа
    }
}
