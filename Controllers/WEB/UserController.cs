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

namespace Blog.Controllers
{
    [Route("[controller]/[action]")] // Маршруты: /User/Register, /User/Edit/{id}, /User/Delete/{id} и т.д.
    public class UserController : Controller
    {
        private readonly BlogContext _context;

        public UserController(BlogContext context)
        {
            _context = context;
        }

        #region Регистрация пользователя

        // GET: /User/Register - форма регистрации
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // POST: /User/Register - обработка регистрации
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Register(EditUserViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Проверка уникальности логина и email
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

            // Хешируем пароль
            var (salt, passwordHash) = PasswordHasher.HashPassword(model.Password);

            var user = new User
            {
                Username = model.Username,
                Email = model.Email,
                PasswordHash = passwordHash,
                CreatedAt = DateTime.UtcNow,
                UserRoles = new List<UserRole>()
            };

            // Присваиваем роль "Пользователь" по умолчанию
            var defaultRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Пользователь");
            if (defaultRole != null)
            {
                user.UserRoles.Add(new UserRole { Role = defaultRole });
            }

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Регистрация успешна! Теперь вы можете войти.";
            return RedirectToAction("Login", "Auth"); // Перенаправляем на страницу входа
        }

        #endregion

        #region Редактирование профиля пользователя

        // GET: /User/Edit/{id} - форма редактирования
        [Authorize]
        [HttpGet("{id}")]
        public async Task<IActionResult> EditUser(int id)
        {
            // Проверка прав доступа
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            bool isAdmin = User.IsInRole("Администратор");
            bool isOwner = currentUserId == id;

            if (!isAdmin && !isOwner)
                return Forbid();

            var user = await _context.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
                return NotFound();

            var viewModel = new EditUserViewModel
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email
            };

            return View(viewModel);
        }

        // POST: /User/Edit/{id} - сохранение изменений
        [Authorize]
        [HttpPost("{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(int id, EditUserViewModel model)
        {
            if (id != model.Id)
                return BadRequest("ID пользователя в URL и теле запроса не совпадают");

            if (!ModelState.IsValid)
                return View(model);

            // Проверка прав доступа
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            bool isAdmin = User.IsInRole("Администратор");
            bool isOwner = currentUserId == id;

            if (!isAdmin && !isOwner)
                return Forbid();

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
                return NotFound();

            // Проверяем уникальность логина и email (кроме себя)
            if (await _context.Users.AnyAsync(u =>
                u.Username == model.Username && u.Id != id))
            {
                ModelState.AddModelError("Username", "Пользователь с таким логином уже существует");
                return View(model);
            }

            if (await _context.Users.AnyAsync(u =>
                u.Email == model.Email && u.Id != id))
            {
                ModelState.AddModelError("Email", "Пользователь с таким email уже существует");
                return View(model);
            }

            // Обновляем данные
            user.Username = model.Username;
            user.Email = model.Email;

            if (!string.IsNullOrEmpty(model.Password))
            {
                var (_, passwordHash) = PasswordHasher.HashPassword(model.Password);
                user.PasswordHash = passwordHash;
            }

            // Только админ может менять роль
            if (isAdmin && !string.IsNullOrEmpty(model.Role))
            {
                var newRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == model.Role);
                if (newRole != null)
                {
                    user.UserRoles.Clear();
                    user.UserRoles.Add(new UserRole { Role = newRole });
                }
            }

            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Профиль успешно обновлён!";

            // Если пользователь редактировал свой профиль - перенаправляем на просмотр
            if (isOwner)
                return RedirectToAction("Profile", "User");

            // Если админ редактировал чужой профиль - возвращаемся к списку
            return RedirectToAction("List");
        }

        #endregion

        #region Удаление пользователя (только Admin)

        // POST: /User/Delete/{id} - удаление пользователя
        [Authorize(Roles = "Администратор")]
        [HttpPost("{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            // Нельзя удалить самого себя
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            if (currentUserId == id)
            {
                TempData["ErrorMessage"] = "Нельзя удалить собственный аккаунт!";
                return RedirectToAction("List");
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Пользователь успешно удалён!";
            return RedirectToAction("List");
        }

        #endregion

        #region Получение пользователей (только Admin)

        // GET: /User/List - список всех пользователей
        [Authorize(Roles = "Администратор")]
        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _context.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .Select(u => new
                {
                    u.Id,
                    u.Username,
                    u.Email,
                    u.CreatedAt,
                    u.UpdatedAt,
                    Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
                })
                                .ToListAsync();

            return View(users);
        }

        // GET: /User/Profile - просмотр своего профиля
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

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
                UpdatedAt = user.UpdatedAt//,
                //Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList()
            };

            return View(viewModel);
        }

        // GET: /User/Get/{id} - получение одного пользователя по id (только Admin или сам пользователь)
        [Authorize]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserById(int id)
        {
            // Проверка прав доступа
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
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
    }
    #endregion
}