using Blog.Data;
using Blog.Models;
using Blog.Utils;
using Blog.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Blog.Controllers.WEB;

[Route("[controller]/[action]")]
public class AuthController : Controller
{
    private readonly BlogContext _context;
    private readonly IConfiguration _configuration;

    public AuthController(BlogContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    // GET: /auth/register - отображение формы регистрации
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        return View(); // Ищет Views/Auth/Register.cshtml
    }

    // POST: /Auth/Register - обработка регистрации
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken] // ← ОБЯЗАТЕЛЬНО для защиты от CSRF!
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model); // Возвращаем форму с ошибками валидации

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
            user.UserRoles.Add(new UserRole { RoleId = defaultRole.Id }); // ← Используем RoleId!
        }

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Для веб-формы перенаправляем на страницу входа
        TempData["SuccessMessage"] = "Регистрация успешна! Теперь вы можете войти.";
        return RedirectToAction("Login", "Auth"); // ← Перенаправление, а не JSON!
    }

    private string GenerateJwtToken(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email)
        };

        foreach (var userRole in user.UserRoles)
        {
            claims.Add(new Claim(ClaimTypes.Role, userRole.Role.Name));
        }

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_configuration.GetSection("AppSettings:Token").Value));

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.Now.AddDays(7),
            SigningCredentials = creds
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
    // GET: /auth/login - отображение формы входа
    [AllowAnonymous]
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    // POST: /auth/login - обработка формы входа
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Username == model.Username);

        if (user == null || !PasswordHasher.VerifyPassword(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError("", "Неверный логин или пароль");
            return View(model);
        }

        // Создаем claims для JWT-токена
        var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.Email, user.Email)
    };

        foreach (var userRole in user.UserRoles)
        {
            claims.Add(new Claim(ClaimTypes.Role, userRole.Role.Name));
        }

        var tokenKey = _configuration.GetValue<string>("AppSettings:Token")
            ?? throw new InvalidOperationException("Ключ AppSettings:Token не настроен!");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(tokenKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.Now.AddDays(7),
            SigningCredentials = creds
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        var jwt = tokenHandler.WriteToken(token);

        // Сохраняем токен в куку
        Response.Cookies.Append("auth_token", jwt, new CookieOptions
        {
            HttpOnly = true,
            Secure = true, // Для HTTPS
            SameSite = SameSiteMode.Strict,
            Expires = DateTime.Now.AddDays(7)
        });

        // Перенаправляем на главную или на указанный URL
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // Выход из системы
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("auth_token");
        return RedirectToAction("Index", "Home");
    }
}