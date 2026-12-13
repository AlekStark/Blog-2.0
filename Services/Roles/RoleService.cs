using Blog.Data;
using Blog.Models;
using Blog.Services.Logger;        // ← ДОБАВИТЬ (IUserActionLogger — CS0246 нет; без Microsoft.IdentityModel.Tokens — CS0104 нет)
using Blog.Services.Validation;    // ← остаётся (IValidator<RoleCreateViewModel> из «переделай роли» — не причина аудита, не откатываю)
using Blog.ViewModels.Roles;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Services.Roles;

public class RoleService : IRoleService
{
    private readonly BlogContext _db;
    private readonly IValidator<RoleCreateViewModel> _validator;   // ← остаётся (валидация ролей — внесено)
    private readonly IUserActionLogger _audit;                    // ← ДОБАВИТЬ поле (аудит)

    public RoleService(BlogContext db, IValidator<RoleCreateViewModel> validator, IUserActionLogger audit)   // ← + параметр audit
    {
        _db = db;
        _validator = validator;
        _audit = audit;                                            // ← ДОБАВИТЬ присвоение
    }

    // ─── Создание роли (валидация по полям + аудит успешного создания) ───
    public async Task<Result> CreateAsync(RoleCreateViewModel model)
    {
        var errors = _validator.Validate(model);
        if (errors.Count > 0)
            return Result.Fail(errors[0].Error);

        var name = (model.Name ?? "").Trim();

        if (await _db.Roles.AnyAsync(r => r.NormalizedName == name.ToUpperInvariant()))
            return Result.Fail($"Роль «{name}» уже существует");   // fail — не аудит

        var role = new Role
        {
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            Description = model.Description?.Trim()
        };

        _db.Roles.Add(role);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("СОЗДАНИЕ_РОЛИ", $"Роль «{name}» (id={role.Id})");   // ← ДОБАВИТЬ (после SaveChanges, до return)
        return Result.Success();
    }

    // ─── Редактирование роли (валидация по полям + аудит успешного редактирования; id-чек/защита/каскад/NormalName — сервис, не аудит) ───
    public async Task<Result> EditAsync(int id, RoleCreateViewModel model)
    {
        if (id != model.Id)
            return Result.Fail("ID роли в URL и теле запроса не совпадают");   // fail, не аудит

        var errors = _validator.Validate(model);
        if (errors.Count > 0)
            return Result.Fail(errors[0].Error);

        var role = await _db.Roles.FindAsync(id);
        if (role is null)
            return Result.Fail("Роль не найдена");                            // fail

        if (role.Name == "Администратор")
            return Result.Fail("Базовую роль «Администратор» нельзя изменять"); // fail

        var name = (model.Name ?? "").Trim();
        var normalizedName = name.ToUpperInvariant();

        if (await _db.Roles.AnyAsync(r => r.NormalizedName == normalizedName && r.Id != id))
            return Result.Fail($"Роль «{name}» уже существует");               // fail

        role.Name = name;
        role.NormalizedName = normalizedName;
        role.Description = model.Description?.Trim();

        _db.Roles.Update(role);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("РЕДАКТИРОВАНИЕ_РОЛИ", $"Роль id={id} «{name}»"); // ← ДОБАВИТЬ
        return Result.Success();
    }

    // ─── Удаление роли (аудит успешного удаления; fail-ветки — не аудит; каскад — сервис) ───
    public async Task<Result<int>> DeleteAsync(int id)
    {
        var role = await _db.Roles.FindAsync(id);
        if (role is null)
            return Result<int>.Fail("Роль не найдена");                        // fail

        if (role.Name == "Администратор")
            return Result<int>.Fail("Нельзя удалить базовую роль «Администратор»"); // fail

        var links = _db.UserRoles.Where(ur => ur.RoleId == id);
        _db.UserRoles.RemoveRange(links);

        _db.Roles.Remove(role);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("УДАЛЕНИЕ_РОЛИ", $"Роль id={id}");              // ← ДОБАВИТЬ (после SaveChanges, до return Success)
        return Result<int>.Success(id);
    }

    // ─── ExistsByNameAsync (БД-правило уникальности — не действие-аудит, не длина-поле; не трогаю) ───
    public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
    {
        var query = _db.Roles.Where(r => r.NormalizedName == name.ToUpperInvariant());
        if (excludeId.HasValue) query = query.Where(r => r.Id != excludeId.Value);
        return await query.AnyAsync();
    }
}