using Blog.Data;
using Blog.Models;
using Blog.Utils;
using Blog.ViewModels.Users;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Services.Users;

public class UserService : IUserService
{
    private readonly BlogContext _db;
    public UserService(BlogContext db) => _db = db;

    // Редактирование профиля
    public async Task<Result> EditAsync(int id, EditUserViewModel model, int currentUserId, bool isAdmin)
    {
        // Защита от null-модели
        if (model is null) return Result.Fail("Данные не получены");

        // Совпадение ID
        if (id != model.Id) return Result.Fail("ID пользователя в URL и теле запроса не совпадают");

        // Валидация полей (вместо ModelState)
        var cleanUsername = (model.Username ?? "").Trim();
        var cleanEmail = (model.Email ?? "").Trim();

        if (cleanUsername.Length is < 2 or > 50)
            return Result.Fail("Имя пользователя от 2 до 50 символов");

        if (string.IsNullOrWhiteSpace(cleanEmail) || !cleanEmail.Contains('@'))
            return Result.Fail("Некорректный email");

        var user = await _db.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return Result.Fail("Пользователь не найден");

        // Права доступа проверяются в контроллере, здесь можно дополнительно убедиться что админ не меняет чужой профиль если нужно
        // Но основная проверка прав уже сделана в контроллере

        // Уникальность логина
        if (await _db.Users.AnyAsync(u => u.Username == cleanUsername && u.Id != id))
            return Result.Fail($"Пользователь с логином «{cleanUsername}» уже существует");

        // Уникальность email
        if (await _db.Users.AnyAsync(u => u.Email == cleanEmail && u.Id != id))
            return Result.Fail($"Пользователь с email «{cleanEmail}» уже существует");

        // Обновление полей
        user.Username = cleanUsername;
        user.Email = cleanEmail;

        // Смена пароля
        if (!string.IsNullOrEmpty(model.Password))
        {
            var (_, passwordHash) = PasswordHasher.HashPassword(model.Password);
            user.PasswordHash = passwordHash;
        }

        // Смена роли (только админ)
        if (isAdmin && !string.IsNullOrEmpty(model.Role))
        {
            var newRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == model.Role);
            if (newRole != null)
            {
                user.UserRoles ??= new List<UserRole>();
                user.UserRoles.Clear();
                user.UserRoles.Add(new UserRole { RoleId = newRole.Id });
            }
        }

        user.UpdatedAt = DateTime.UtcNow;
        _db.Users.Update(user);
        await _db.SaveChangesAsync();

        return Result.Success();
    }

    // Удаление пользователя (только Admin)
    public async Task<Result<int>> DeleteAsync(int id, int currentUserId)
    {
        if (currentUserId == id)
            return Result<int>.Fail("Нельзя удалить собственный аккаунт!");

        var user = await _db.Users.FindAsync(id);
        if (user is null) return Result<int>.Fail("Пользователь не найден");

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();

        return Result<int>.Success(id);
    }

    // Проверки уникальности
    public async Task<bool> ExistsByUsernameAsync(string username, int? excludeId = null)
    {
        var query = _db.Users.Where(u => u.Username == username);
        if (excludeId.HasValue) query = query.Where(u => u.Id != excludeId.Value);
        return await query.AnyAsync();
    }

    public async Task<bool> ExistsByEmailAsync(string email, int? excludeId = null)
    {
        var query = _db.Users.Where(u => u.Email == email);
        if (excludeId.HasValue) query = query.Where(u => u.Id != excludeId.Value);
        return await query.AnyAsync();
    }

    // Получение пользователя
    public async Task<User?> GetByIdAsync(int id) =>
        await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id);

    // UserService.cs
    public async Task<User?> GetCurrentUserProfileAsync(int currentUserId)
    {
        return await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == currentUserId);
    }
}