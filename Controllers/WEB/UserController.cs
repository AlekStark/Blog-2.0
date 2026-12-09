using Blog.Data;
using Blog.Services.Users;
using Blog.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Blog.Controllers.WEB;

[Route("[controller]/[action]")]
public class UserController : Controller
{
    private readonly BlogContext _context;
    private readonly IUserService _service;

    public UserController(BlogContext context, IUserService service)
    {
        _context = context;
        _service = service;
    }

    #region Редактирование профиля пользователя

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> EditUser(int id)
    {
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid))
        {
            TempData["ErrorMessage"] = "Неверный формат идентификатора пользователя";
            return RedirectToAction("Index", "Home");
        }

        bool isAdmin = User.IsInRole("Администратор");
        bool isOwner = uid == id;
        if (!isAdmin && !isOwner) return Forbid();

        var user = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        var vm = new EditUserViewModel
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email
        };

        return View(vm);
    }

    [Authorize]
    [HttpPost("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(int id, EditUserViewModel model)
    {
        if (model is null) return BadRequest("Данные не получены");
        if (id != model.Id) return BadRequest("ID пользователя в URL и теле запроса не совпадают");
        if (!ModelState.IsValid) return View(model);

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            return View(model);
        }

        bool isAdmin = User.IsInRole("Администратор");
        bool isOwner = uid == id;
        if (!isAdmin && !isOwner) return Forbid();

        var result = await _service.EditAsync(id, model, uid, isAdmin);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError("", result.Error!);
            return View(model);
        }

        TempData["SuccessMessage"] = "Профиль успешно обновлён!";
        return isOwner ? RedirectToAction("Profile") : RedirectToAction("AllUsers");
    }

    #endregion

    #region Удаление пользователя (только Admin)

    [Authorize(Roles = "Администратор")]
    [HttpPost("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr) || !int.TryParse(uidStr, out int uid)) return Unauthorized();

        var result = await _service.DeleteAsync(id, uid);
        if (!result.IsSuccess)
        {
            TempData["ErrorMessage"] = result.Error!;
            return RedirectToAction("AllUsers");
        }

        TempData["SuccessMessage"] = "Пользователь успешно удалён!";
        return RedirectToAction("AllUsers");
    }

    #endregion

    #region Получение пользователей (только Admin)

    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public async Task<IActionResult> AllUsers()
    {
        var users = await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .OrderBy(u => u.Username)
            .Select(u => new UserListViewModel
            {
                Id = u.Id,
                Username = u.Username,
                Email = u.Email,
                CreatedAt = u.CreatedAt,
                UpdatedAt = u.UpdatedAt,
                Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
            })
            .ToListAsync();

        return View(users);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return RedirectToAction("Login", "Auth");
        if (!int.TryParse(uidStr, out int uid))
        {
            TempData["ErrorMessage"] = "Неверный формат ID пользователя";
            return RedirectToAction("Index", "Home");
        }

        var user = await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == uid);

        if (user is null) return NotFound();

        var vm = new EditUserViewModel
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };

        return View(vm);
    }

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetUserById(int id)
    {
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid)) return BadRequest("Неверный формат ID");

        bool isAdmin = User.IsInRole("Администратор");
        bool isOwner = uid == id;
        if (!isAdmin && !isOwner) return Forbid();

        var user = await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .Where(u => u.Id == id)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                u.CreatedAt,
                u.UpdatedAt,
                Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
            })
            .FirstOrDefaultAsync();

        if (user is null) return NotFound(new { message = "Пользователь не найден" });

        return Ok(user);
    }

    #endregion
}