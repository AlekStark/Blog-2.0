using Blog.Models;
using Blog.Services.Validation;
using Blog.ViewModels.Users;
using System.Threading.Tasks;

namespace Blog.Services.Users;

public interface IAuthService
{
    // Регистрация нового пользователя
    Task<Result<int>> RegisterAsync(RegisterViewModel model);

    // Вход пользователя (возвращает JWT-токен)
    Task<Result<string>> LoginAsync(LoginViewModel model);
}