using Blog.Models;
using Blog.Services.Validation;
using Blog.ViewModels.Users;
using System.Threading.Tasks;

namespace Blog.Services.Users;

public interface IUserService
{
    // Редактирование профиля
    Task<Result> EditAsync(int id, EditUserViewModel model, int currentUserId, bool isAdmin);

    // Удаление пользователя (только Admin)
    Task<Result<int>> DeleteAsync(int id, int currentUserId);

    // Проверка существования пользователя по имени/email (для уникальности)
    Task<bool> ExistsByUsernameAsync(string username, int? excludeId = null);
    Task<bool> ExistsByEmailAsync(string email, int? excludeId = null);

    // Получение пользователя для отображения
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetCurrentUserProfileAsync(int currentUserId);
}