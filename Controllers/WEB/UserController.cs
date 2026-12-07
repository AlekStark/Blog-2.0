using Blog.Data;
using Blog.Filters;
using Blog.Models;
using Blog.Utils;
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

    public UserController(BlogContext context)
    {
        _context = context;
    }
/*
    #region Регистрация пользователя

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Register(EditUserViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        if (await _context.Users.AnyAsync(u => u.Username == model.Username))
        {
            ModelState.AddModelError("Username", "Пользователь с таким логином уже существует");
            return View(model);
        }

        if (await _context.Users.AnyAsync(u => u.Email == model.Email))
        {
            ModelState.AddModelError("Email", "Пользователь с таким email уже существует");
            return View(model);
        }

        var (salt, passwordHash) = PasswordHasher.HashPassword(model.Password);

        var user = new User
        {
            Username = model.Username,
            Email = model.Email,
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow,
            UserRoles = new List<UserRole>()
        };

        var defaultRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Пользователь");
        if (defaultRole != null)
        {
            user.UserRoles.Add(new UserRole { RoleId = defaultRole.Id }); // ← RoleId, не Role
        }

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Регистрация успешна! Теперь вы можете войти.";
        return RedirectToAction("Login", "Auth");
    }

    #endregion
*/
    #region Редактирование профиля пользователя

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> EditUser(int id)
    {
        // БЕЗОПАСНОЕ получение ID — без int.Parse на null
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        if (!int.TryParse(currentUserIdStr, out int currentUserId))
        {
            TempData["ErrorMessage"] = "Неверный формат идентификатора пользователя";
            return RedirectToAction("Index", "Home");
        }

        bool isAdmin = User.IsInRole("Администратор");
        bool isOwner = currentUserId == id;

        if (!isAdmin && !isOwner)
            return Forbid();

        var user = await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null) // ← ПРОВЕРКА ДО обращения к свойствам
            return NotFound();

        var viewModel = new EditUserViewModel
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email
        };

        return View(viewModel);
    }

    [Authorize]
    [HttpPost("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(int id, EditUserViewModel model)
    {
        // Защита от model == null
        if (model == null)
            return BadRequest("Данные не получены");

        if (id != model.Id)
            return BadRequest("ID пользователя в URL и теле запроса не совпадают");

        if (!ModelState.IsValid)
            return View(model);

        // Безопасное получение ID
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        if (!int.TryParse(currentUserIdStr, out int currentUserId))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            return View(model);
        }

        bool isAdmin = User.IsInRole("Администратор");
        bool isOwner = currentUserId == id;

        if (!isAdmin && !isOwner)
            return Forbid();

        var user = await _context.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) // ← ПРОВЕРКА ДО обновления
            return NotFound();

        if (await _context.Users.AnyAsync(u => u.Username == model.Username && u.Id != id))
        {
            ModelState.AddModelError("Username", "Пользователь с таким логином уже существует");
            return View(model);
        }

        if (await _context.Users.AnyAsync(u => u.Email == model.Email && u.Id != id))
        {
            ModelState.AddModelError("Email", "Пользователь с таким email уже существует");
            return View(model);
        }

        user.Username = model.Username;
        user.Email = model.Email;

        if (!string.IsNullOrEmpty(model.Password))
        {
            var (_, passwordHash) = PasswordHasher.HashPassword(model.Password);
            user.PasswordHash = passwordHash;
        }

        if (isAdmin && !string.IsNullOrEmpty(model.Role))
        {
            var newRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == model.Role);
            if (newRole != null)
            {
                // СТРАХОВКА ПЕРЕД .Clear():
                user.UserRoles ??= new List<UserRole>();

                user.UserRoles.Clear();
                user.UserRoles.Add(new UserRole { RoleId = newRole.Id }); // RoleId, не Role!
            }
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Профиль успешно обновлён!";

        if (isOwner)
            return RedirectToAction("Profile", "User");

        return RedirectToAction("GetAllUsers"); // ← Имя метода совпадает
    }

    #endregion

    #region Удаление пользователя (только Admin)

    [Authorize(Roles = "Администратор")]
    [HttpPost("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
            return NotFound();

        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(currentUserIdStr) && int.TryParse(currentUserIdStr, out int currentUserId))
        {
            if (currentUserId == id)
            {
                TempData["ErrorMessage"] = "Нельзя удалить собственный аккаунт!";
                return RedirectToAction("GetAllUsers");
            }
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Пользователь успешно удалён!";
        return RedirectToAction("GetAllUsers");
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
            .Select(u => new UserListViewModel // ← Строготипизированная проекция!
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
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return RedirectToAction("Login", "Auth");

        if (!int.TryParse(currentUserIdStr, out int currentUserId))
        {
            TempData["ErrorMessage"] = "Неверный формат ID пользователя";
            return RedirectToAction("Index", "Home");
        }

        var user = await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == currentUserId);

        if (user == null)
            return NotFound();

        var viewModel = new EditUserViewModel
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };

        return View(viewModel);
    }

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetUserById(int id)
    {
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        if (!int.TryParse(currentUserIdStr, out int currentUserId))
            return BadRequest("Неверный формат ID");

        bool isAdmin = User.IsInRole("Администратор");
        bool isOwner = currentUserId == id;

        if (!isAdmin && !isOwner)
            return Forbid();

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

        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        return Ok(user);
    }

    #endregion
}