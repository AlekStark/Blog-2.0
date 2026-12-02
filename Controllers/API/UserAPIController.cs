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

namespace Blog.Controllers.API
{
    [Route("api/[controller]")]
    public class UsersAPIController : ControllerBase
    {
        private readonly BlogContext _context;
        public UsersAPIController(BlogContext context)
        {
            _context = context;
        }

        /// <summary>
        /// POST: api/Users/register — регистрация нового пользователя (доступно всем)
        /// </summary>
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterViewModel model)
        {
            if (!ModelState.IsValid) return BadRequest(new { message = "Некорректные данные" });

            if (await _context.Users.AnyAsync(u => u.Username == model.Username))
            {
                ModelState.AddModelError("Username", "Пользователь с таким логином уже существует");
                return BadRequest(ModelState);
            }

            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Пользователь с таким email уже существует");
                return BadRequest(ModelState);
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
                user.UserRoles.Add(new UserRole { Role = defaultRole });
            }

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Пользователь успешно создан", userId = user.Id, role = defaultRole?.Name });
        }

        /// <summary>
        /// PUT: api/Users/{id} — редактирование профиля
        /// Сам пользователь может редактировать только себя; Админ может редактировать любого пользователя
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> EditUser(int id, [FromBody] EditUserViewModel model)
        {
            if (id != model.Id)
                return BadRequest(new { message = "ID пользователя в URL и теле запроса не совпадают" });

            if (!ModelState.IsValid)
                return BadRequest(new { message = "Некорректные данные" });

            // Получаем id текущего пользователя из токена ДО обращения к БД
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            bool isAdmin = User.IsInRole("Администратор");
            bool isOwner = int.Parse(currentUserId) == id;

            // Проверка прав ДО загрузки пользователя из БД
            if (!isAdmin && !isOwner)
                return Forbid(); // Доступ запрещён - запрос к БД не выполняется!

            // Теперь загружаем пользователя для обновления
            var user = await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
                return NotFound(new { message = "Пользователь не найден" });

            // Проверяем уникальность логина и email (кроме текущего пользователя)
            if (await _context.Users.AnyAsync(u => u.Username == model.Username && u.Id != id))
            {
                ModelState.AddModelError("Username", "Пользователь с таким логином уже существует");
                return BadRequest(ModelState);
            }

            if (await _context.Users.AnyAsync(u => u.Email == model.Email && u.Id != id))
            {
                ModelState.AddModelError("Email", "Пользователь с таким email уже существует");
                return BadRequest(ModelState);
            }

            // Обновляем данные
            user.Username = model.Username;
            user.Email = model.Email;

            if (!string.IsNullOrEmpty(model.Password))
            {
                var (_, passwordHash) = PasswordHasher.HashPassword(model.Password);
                user.PasswordHash = passwordHash;
            }

            if (!string.IsNullOrEmpty(model.Role))
            {
                if (!isAdmin)
                    return Forbid();

                var newRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == model.Role);
                if (newRole != null)
                {
                    user.UserRoles.Clear();
                    user.UserRoles.Add(new UserRole { Role = newRole });
                }
            }

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Пользователь успешно обновлён", userId = user.Id });
        }

        /// <summary>
        /// DELETE: api/Users/{id} — удаление пользователя (только Admin)
        /// </summary>
        [Authorize(Roles = "Администратор")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            // Проверка роли уже есть через [Authorize], но можно добавить явную проверку
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId) || !User.IsInRole("Администратор"))
                return Forbid();

            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { message = "Пользователь не найден" });

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Пользователь успешно удалён", userId = id });
        }

        /// <summary>
        /// GET: api/Users — список всех пользователей (только Admin)
        /// </summary>
        [Authorize(Roles = "Администратор")]
        [HttpGet]
        public async Task<IActionResult> GetAllUser()
        {
            // Проверка роли уже есть через [Authorize]
            var users = await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .Select(u => new
                {
                    u.Id,
                    u.Username,
                    u.Email,
                    u.CreatedAt,
                    Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
                })
                .ToListAsync();

            return Ok(users);
        }

        /// <summary>
        /// GET: api/Users/{id} — один пользователь по id
        /// Сам пользователь может смотреть свой профиль; Админ может смотреть любого пользователя
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetByUserId(int id)
        {
            // Проверка прав ДО обращения к БД
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            bool isAdmin = User.IsInRole("Администратор");
            bool isOwner = int.Parse(currentUserId) == id;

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
                    Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
                })
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound(new { message = "Пользователь не найден" });

            return Ok(user);
        }
    }
}