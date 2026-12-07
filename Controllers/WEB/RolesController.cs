using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Roles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Blog.Controllers.WEB;

[Route("[controller]/[action]")]
public class RolesController : Controller
{
    private readonly BlogContext _context;

    public RolesController(BlogContext context)
    {
        _context = context;
    }

    #region - Список ролей

    // GET: /Roles/Index — список всех ролей (только админ)
    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public async Task<IActionResult> AllRoles()
    {
        var roles = await _context.Roles
            .OrderBy(r => r.Name)
            .Select(r => new RoleListViewModel
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                UserCount = r.UserRoles.Count
            })
            .ToListAsync();

        return View(roles);
    }
    #endregion

    #region - Создать роль
    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public IActionResult CreateRole()
    {
        return View();
    }

    [Authorize(Roles = "Администратор")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRole(RoleCreateViewModel model) // ← ViewModel вместо строки
    {
        // 1. Валидация — через ModelState (атрибуты [Required] работают автоматически)
        if (!ModelState.IsValid)
            return View(model); // ← передаём model обратно в форму (сохраняет введённое)

        var name = model.Name.Trim();

        // 2. Проверка уникальности
        bool exists = await _context.Roles
            .AnyAsync(r => r.NormalizedName == name.ToUpperInvariant());

        if (exists)
        {
            ModelState.AddModelError("Name", $"Роль «{name}» уже существует");
            return View(model);
        }

        // 3. Создаём роль — данные из model, не из параметров
        var role = new Role
        {
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            Description = model.Description?.Trim() // ← из ViewModel
        };

        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Роль «{role.Name}» успешно создана!";
        return RedirectToAction("AllRoles");
    }

    #endregion

    #region - Удаление роли
    [Authorize(Roles = "Администратор")]
    [HttpPost("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRole(int id)
    {
        var role = await _context.Roles.FindAsync(id);
        if (role == null)
        {
            TempData["ErrorMessage"] = "Роль не найдена";
            return RedirectToAction("AllRoles");
        }

        // Нельзя удалить базовую роль "Администратор"
        if (role.Name == "Администратор")
        {
            TempData["ErrorMessage"] = "Нельзя удалить базовую роль «Администратор»";
            return RedirectToAction("AllRoles");
        }

        // Удаляем связи пользователей с этой ролью (иначе FK-нарушение)
        var links = _context.UserRoles.Where(ur => ur.RoleId == id);
        _context.UserRoles.RemoveRange(links);

        _context.Roles.Remove(role);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Роль «{role.Name}» удалена";
        return RedirectToAction("AllRoles");
    }

    #endregion
    #region — Редактирование роли (WEB)

    /// <summary>
    /// GET: /Roles/EditRole/{id} — форма редактирования роли (только Админ)
    /// </summary>
    [Authorize(Roles = "Администратор")]
    [HttpGet("{id}")]
    public async Task<IActionResult> EditRole(int id)
    {
        var role = await _context.Roles.FindAsync(id);
        if (role == null)
        {
            TempData["ErrorMessage"] = "Роль не найдена";
            return RedirectToAction("AllRoles");
        }

        // Нельзя редактировать базовую роль "Администратор" (защита от случайного сломания доступа)
        if (role.Name == "Администратор")
        {
            TempData["ErrorMessage"] = "Базовую роль «Администратор» нельзя редактировать";
            return RedirectToAction("AllRoles");
        }

        var viewModel = new RoleCreateViewModel
        {
            Name = role.Name,
            Description = role.Description
        };

        return View(viewModel);
    }

    /// <summary>
    /// POST: /Roles/EditRole/{id} — сохранение изменений роли (только Админ)
    /// </summary>
    [Authorize(Roles = "Администратор")]
    [HttpPost("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRole(int id, RoleCreateViewModel model)
    {
        // Статья не найдена / ID не совпадают — защита
        if (id != model.Id)
        {
            ModelState.AddModelError("", "ID роли в URL и теле запроса не совпадают");
            return View(model);
        }

        // Загружаем роль ДО валидации формы (нужна для проверки существования)
        var role = await _context.Roles.FindAsync(id);
        if (role == null)
        {
            TempData["ErrorMessage"] = "Роль не найдена";
            return RedirectToAction("AllRoles");
        }

        // Базовую роль не редактируем
        if (role.Name == "Администратор")
        {
            TempData["ErrorMessage"] = "Базовую роль «Администратор» нельзя изменить";
            return RedirectToAction("AllRoles");
        }

        // Валидация модели
        if (!ModelState.IsValid)
            return View(model);

        var name = model.Name.Trim();
        var normalizedName = name.ToUpperInvariant();

        // Проверка уникальности (кроме самой себя — исключаем role.Id)
        bool duplicate = await _context.Roles
            .AnyAsync(r => r.NormalizedName == normalizedName && r.Id != id);

        if (duplicate)
        {
            ModelState.AddModelError("Name", $"Роль «{name}» уже существует");
            return View(model);
        }

        // Обновляем поля
        role.Name = name;
        role.NormalizedName = normalizedName;          // ← синхронизируем нормализованное имя
        role.Description = model.Description?.Trim();

        _context.Roles.Update(role);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Роль «{role.Name}» успешно обновлена!";
        return RedirectToAction("AllRoles");
    }

    #endregion
}