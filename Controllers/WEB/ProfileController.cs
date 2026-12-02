using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Blog.Controllers
{
    [Authorize] // Только для авторизованных пользователей
    public class ProfileController : Controller
    {
        private readonly BlogContext _context;

        public ProfileController(BlogContext context)
        {
            _context = context;
        }

        // GET: /Profile
        public async Task<IActionResult> Index()
        {
            // Получаем ID текущего пользователя из claims
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
                return RedirectToAction("Login", "Auth");

            int.TryParse(userIdClaim.Value, out int userId);

            // Загружаем пользователя с ролями
            var user = await _context.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return NotFound();

            return View(user);
        }

        // GET: /Profile/Edit - форма редактирования профиля
        [HttpGet]
        public async Task<IActionResult> EditUser()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
                return RedirectToAction("Login", "Auth");

            int.TryParse(userIdClaim.Value, out int userId);

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return NotFound();

            var viewModel = new ProfileEditViewModel
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email
            };

            return View(viewModel);
        }

        // POST: /Profile/Edit - сохранение изменений
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(ProfileEditViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
                return RedirectToAction("Login", "Auth");

            int.TryParse(userIdClaim.Value, out int currentUserId);

            // Проверяем что редактируем свой профиль
            if (currentUserId != model.Id)
                return Forbid();

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == model.Id);
            if (user == null)
                return NotFound();

            // Проверяем уникальность логина и email (кроме себя)
            if (await _context.Users.AnyAsync(u =>
                u.Username == model.Username && u.Id != model.Id))
            {
                ModelState.AddModelError("Username", "Пользователь с таким логином уже существует");
                return View(model);
            }

            if (await _context.Users.AnyAsync(u =>
                u.Email == model.Email && u.Id != model.Id))
            {
                ModelState.AddModelError("Email", "Пользователь с таким email уже существует");
                return View(model);
            }

            // Обновляем данные
            user.Username = model.Username;
            user.Email = model.Email;
            //user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Профиль успешно обновлён!";
            return RedirectToAction("Index");
        }
    }
}