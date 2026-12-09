using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Roles;
using Microsoft.EntityFrameworkCore;

namespace Blog.Services.Roles;

public class RoleService : IRoleService
{
    private readonly BlogContext _db;

    public RoleService(BlogContext db) => _db = db;

    // Создание роли
    public async Task<Result> CreateAsync(RoleCreateViewModel model)
    {
        var name = (model.Name ?? "").Trim();
        if (string.IsNullOrEmpty(name))
            return Result.Fail("Название роли обязательно");

        // Уникальность (регистронезависимо через NormalizedName)
        if (await _db.Roles.AnyAsync(r => r.NormalizedName == name.ToUpperInvariant()))
            return Result.Fail($"Роль «{name}» уже существует");

        var role = new Role
        {
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            Description = model.Description?.Trim()
        };

        _db.Roles.Add(role);
        await _db.SaveChangesAsync();

        return Result.Success();
    }

    // Редактирование роли
    public async Task<Result> EditAsync(int id, RoleCreateViewModel model)
    {
        if (id != model.Id)
            return Result.Fail("ID роли в URL и теле запроса не совпадают");

        var role = await _db.Roles.FindAsync(id);
        if (role is null)
            return Result.Fail("Роль не найдена");

        // Защита базовой роли
        if (role.Name == "Администратор")
            return Result.Fail("Базовую роль «Администратор» нельзя изменять");

        var name = (model.Name ?? "").Trim();
        if (string.IsNullOrEmpty(name))
            return Result.Fail("Название роли обязательно");

        var normalizedName = name.ToUpperInvariant();

        // Уникальность кроме себя
        if (await _db.Roles.AnyAsync(r => r.NormalizedName == normalizedName && r.Id != id))
            return Result.Fail($"Роль «{name}» уже существует");

        // Обновляем поля
        role.Name = name;
        role.NormalizedName = normalizedName;   // синхронизируем нормализованное имя
        role.Description = model.Description?.Trim();

        _db.Roles.Update(role);
        await _db.SaveChangesAsync();

        return Result.Success();
    }

    // Удаление роли
    public async Task<Result<int>> DeleteAsync(int id)
    {
        var role = await _db.Roles.FindAsync(id);
        if (role is null)
            return Result<int>.Fail("Роль не найдена");

        // Защита базовой роли
        if (role.Name == "Администратор")
            return Result<int>.Fail("Нельзя удалить базовую роль «Администратор»");

        // Каскадное удаление связей пользователей с этой ролью
        var links = _db.UserRoles.Where(ur => ur.RoleId == id);
        _db.UserRoles.RemoveRange(links);

        _db.Roles.Remove(role);
        await _db.SaveChangesAsync();

        return Result<int>.Success(id);
    }

    // Проверка существования по имени
    public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
    {
        var query = _db.Roles.Where(r => r.NormalizedName == name.ToUpperInvariant());
        if (excludeId.HasValue) query = query.Where(r => r.Id != excludeId.Value);
        return await query.AnyAsync();
    }
}