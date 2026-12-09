using Blog.Data;
using Blog.Services.Roles;
using Blog.ViewModels.Roles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Blog.Controllers.WEB;

[Route("[controller]/[action]")]
public class RolesController : Controller
{
    private readonly BlogContext _context;
    private readonly IRoleService _service;

    public RolesController(BlogContext context, IRoleService service)
    {
        _context = context;
        _service = service;
    }

    #region — Список ролей

    // GET: /Roles/AllRoles — список всех ролей (только админ)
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

    #region — Создать роль

    // GET: /Roles/CreateRole — форма создания роли
    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public IActionResult CreateRole()
    {
        return View();
    }

    // POST: /Roles/CreateRole — создание роли
    [Authorize(Roles = "Администратор")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRole(RoleCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _service.CreateAsync(model);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError("", result.Error!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Роль «{model.Name.Trim()}» успешно создана!";
        return RedirectToAction("AllRoles");
    }

    #endregion

    #region — Удаление роли

    // POST: /Roles/DeleteRole/{id} — удаление роли
    [Authorize(Roles = "Администратор")]
    [HttpPost("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRole(int id)
    {
        var result = await _service.DeleteAsync(id);
        if (!result.IsSuccess)
        {
            TempData["ErrorMessage"] = result.Error!;
            return RedirectToAction("AllRoles");
        }

        TempData["SuccessMessage"] = $"Роль удалена";
        return RedirectToAction("AllRoles");
    }

    #endregion

    #region — Редактирование роли (WEB)

    // GET: /Roles/EditRole/{id} — форма редактирования роли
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

        // Нельзя редактировать базовую роль "Администратор"
        if (role.Name == "Администратор")
        {
            TempData["ErrorMessage"] = "Базовую роль «Администратор» нельзя редактировать";
            return RedirectToAction("AllRoles");
        }

        var viewModel = new RoleCreateViewModel
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description
        };

        return View(viewModel);
    }

    // POST: /Roles/EditRole/{id} — сохранение изменений роли
    [Authorize(Roles = "Администратор")]
    [HttpPost("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRole(int id, RoleCreateViewModel model)
    {
        // Защита от подмены ID в форме
        if (id != model.Id)
        {
            ModelState.AddModelError("", "ID роли в URL и теле запроса не совпадают");
            return View(model);
        }

        // Загружаем роль для проверки существования и базовой защиты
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

        var result = await _service.EditAsync(id, model);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError("", result.Error!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Роль «{model.Name.Trim()}» успешно обновлена!";
        return RedirectToAction("AllRoles");
    }

    #endregion
}