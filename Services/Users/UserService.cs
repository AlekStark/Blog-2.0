using Blog.Data;
using Blog.Models;
using Blog.Services.Logger;       // ← ДОБАВИТЬ (IUserActionLogger — CS0246 нет; без Microsoft.IdentityModel.Tokens → CS0104 нет)
using Blog.Services.Validation;  // ← остаётся (IValidator<EditUserViewModel> — валидация User внесена; не откатываю; не причина аудита)
using Blog.Utils;
using Blog.ViewModels.Users;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Services.Users;

public class UserService : IUserService
{
    private readonly BlogContext _db;
    private readonly IValidator<EditUserViewModel> _validator;   // ← остаётся (валидация User — внесено)
    private readonly IUserActionLogger _audit;                  // ← ДОБАВИТЬ поле (аудит)

    public UserService(BlogContext db,
                       IValidator<EditUserViewModel> validator,
                       IUserActionLogger audit)                  // ← ДОБАВИТЬ параметр
    {
        _db = db;
        _validator = validator;
        _audit = audit;                                         // ← ДОБАВИТЬ присвоение
    }

    // ─── Редактирование профиля (валидация по полям внесена + аудит успешного редактирования) ───
    public async Task<Result> EditAsync(int id, EditUserViewModel model, int currentUserId, bool isAdmin)
    {
        if (model is null) return Result.Fail("Данные не получены");          // fail
        if (id != model.Id) return Result.Fail("ID пользователя в URL и теле запроса не совпадают"); // fail

        var errors = _validator.Validate(model);
        if (errors.Count > 0)
            return Result.Fail(errors[0].Error);                              // fail (индивид. тексты — валидатор, не аудит)

        var cleanUsername = (model.Username ?? "").Trim();
        var cleanEmail = (model.Email ?? "").Trim();

        var user = await _db.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return Result.Fail("Пользователь не найден");                     // fail

        // Права — контроллер; сервис не дублирует

        // Уникальность логина КРОМЕ себя (БД-правило)
        if (await _db.Users.AnyAsync(u => u.Username == cleanUsername && u.Id != id))
            return Result.Fail($"Пользователь с логином «{cleanUsername}» уже существует"); // fail

        // Уникальность email КРОМЕ себя (БД-правило)
        if (await _db.Users.AnyAsync(u => u.Email == cleanEmail && u.Id != id))
            return Result.Fail($"Пользователь с email «{cleanEmail}» уже существует");     // fail

        // Обновление полей
        user.Username = cleanUsername;
        user.Email = cleanEmail;

        // Смена пароля (хеш — сервис; длина поля — валидатор если пароль передан не-null)
        if (!string.IsNullOrEmpty(model.Password))
        {
            var (_, passwordHash) = PasswordHasher.HashPassword(model.Password);
            user.PasswordHash = passwordHash;
        }

        // Смена роли (только админ) — сервис (детали edit — один аудит успешного редактирования ниже)
        if (isAdmin && !string.IsNullOrEmpty(model.Role))
        {
            var newRole = await _db.Roles
                .FirstOrDefaultAsync(r => r.Name != null && r.Name.Equals(model.Role, StringComparison.OrdinalIgnoreCase));
            if (newRole is not null)
            {
                user.UserRoles ??= new List<UserRole>();
                user.UserRoles.Clear();
                user.UserRoles.Add(new UserRole { RoleId = newRole.Id });
            }
            else
            {
                return Result.Fail($"Роль «{model.Role}» не найдена");
            }
        }

        user.UpdatedAt = DateTime.UtcNow;
        _db.Users.Update(user);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("РЕДАКТИРОВАНИЕ_ПОЛЬЗОВАТЕЛЯ", $"Пользователь id={id} «{cleanUsername}»"); // ← ДОБАВИТЬ (после SaveChanges, до return)
        return Result.Success();
    }

    // ─── Удаление пользователя (аудит успешного удаления; fail-ветки — не аудит; валидации полей нет — id+права) ───
    public async Task<Result<int>> DeleteAsync(int id, int currentUserId)
    {
        if (currentUserId == id)
            return Result<int>.Fail("Нельзя удалить собственный аккаунт!");   // fail

        var user = await _db.Users.FindAsync(id);
        if (user is null)
            return Result<int>.Fail("Пользователь не найден");                // fail

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("УДАЛЕНИЕ_ПОЛЬЗОВАТЕЛЯ", $"Пользователь id={id}"); // ← ДОБАВИТЬ (после SaveChanges, до return Success)
        return Result<int>.Success(id);
    }

    // ─── Проверки уникальности (БД-правила — не действия-аудит, не поля-валидация; аудит не добавляю — правильно) ───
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

    // ─── Получение (чтение — не действие-аудит; не трогаю) ───
    public async Task<User?> GetByIdAsync(int id) =>
        await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id);

    // ─── Профиль текущего (чтение) ───
    public async Task<User?> GetCurrentUserProfileAsync(int currentUserId)
    {
        return await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == currentUserId);
    }
}