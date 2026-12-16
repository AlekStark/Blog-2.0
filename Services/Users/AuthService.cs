using Blog.Data;
using Blog.Models;
using Blog.Services.Validation;
using Blog.Utils;
using Blog.ViewModels.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Blog.Services.Users;

public class AuthService : IAuthService
{
    private readonly BlogContext _db;
    private readonly string _tokenKey;

    public AuthService(BlogContext db, IConfiguration configuration)
    {
        _db = db;
        _tokenKey = configuration.GetValue<string>("AppSettings:Token")
            ?? throw new InvalidOperationException("Ключ AppSettings:Token не настроен!");
    }

    // Регистрация
    public async Task<Result<int>> RegisterAsync(RegisterViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Username) || string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Password))
            return Result<int>.Fail("Все поля обязательны для заполнения");

        // Уникальность логина
        if (await _db.Users.AnyAsync(u => u.Username == model.Username))
            return Result<int>.Fail("Пользователь с таким логином уже существует");

        // Уникальность email
        if (await _db.Users.AnyAsync(u => u.Email == model.Email))
            return Result<int>.Fail("Пользователь с таким email уже существует");

        // Хешируем пароль
        var (_, passwordHash) = PasswordHasher.HashPassword(model.Password);

        var user = new User
        {
            Username = model.Username,
            Email = model.Email,
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow,
            UserRoles = new List<UserRole>()
        };

        // Присваиваем роль "Пользователь" по умолчанию
        var defaultRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "Пользователь");
        if (defaultRole != null)
        {
            user.UserRoles.Add(new UserRole { RoleId = defaultRole.Id });
        }

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Result<int>.Success(user.Id);
    }

    // Вход
    public async Task<Result<string>> LoginAsync(LoginViewModel model)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Username == model.Username);

        if (user is null || !PasswordHasher.VerifyPassword(model.Password, user.PasswordHash))
            return Result<string>.Fail("Неверный логин или пароль");

        // Создаем claims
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

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_tokenKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddDays(7),
            SigningCredentials = creds
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        var jwt = tokenHandler.WriteToken(token);

        return Result<string>.Success(jwt);
    }
}