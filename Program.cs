using Blog.Data;
using Blog.Filters;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json;

namespace Blog;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddControllersWithViews();

        builder.Services.AddDbContext<BlogContext>(options =>
            options.UseSqlite("Data Source=blog.db"));

        // Настройка аутентификации через JWT
        builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            // Получаем ключ из конфигурации
            var keyString = builder.Configuration.GetSection("AppSettings:Token").Value
                ?? throw new InvalidOperationException("Ключ AppSettings:Token не настроен!");

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyString)),
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.Zero
            };

            // Читать токен из куки auth_token вместо заголовка Authorization
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var token = context.Request.Cookies["auth_token"];
                    if (!string.IsNullOrEmpty(token))
                    {
                        context.Token = token;
                    }
                    return Task.CompletedTask;
                }
            };
        });

        builder.Services.AddControllers(options =>
        {
            options.Filters.Add<CustomForbidFilter>();
        });
        builder.Services.AddTransient<CustomForbidFilter>();

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("AuthenticatedUser", policy =>
                policy.RequireAuthenticatedUser());

            options.AddPolicy("UserOrModerator", policy =>
                policy.RequireRole("Пользователь", "Модератор"));

            options.AddPolicy("ModeratorOnly", policy =>
                policy.RequireRole("Модератор"));

            options.AddPolicy("AdminOrModerator", policy =>
                policy.RequireRole("Администратор", "Модератор"));
        });
        builder.Services.ConfigureApplicationCookie(options => 
        {
            options.AccessDeniedPath = "/Error/AccessDenied"; // ← 403
            options.LoginPath = "/Auth/Login"; // ← вход
        });

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/InternalServerError");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles(); // Для статических файлов (если есть wwwroot)

        app.UseRouting();

        // Порядок важен: сначала UseAuthentication, потом UseAuthorization
        app.UseAuthentication();
        app.UseAuthorization();

        // Обработка ошибок 401/403 для API-запросов
        app.Use(async (context, next) =>
        {
            await next();

            if (!context.Response.HasStarted)
            {
                if (context.Response.StatusCode == StatusCodes.Status403Forbidden)
                {
                    context.Response.ContentType = "application/json";
                    var result = JsonSerializer.Serialize(new { message = "Доступ запрещён" });
                    await context.Response.WriteAsync(result);
                }
                else if (context.Response.StatusCode == StatusCodes.Status401Unauthorized)
                {
                    context.Response.ContentType = "application/json";
                    var result = JsonSerializer.Serialize(new { message = "Требуется аутентификация" });
                    await context.Response.WriteAsync(result);
                }
                else if (!context.Response.HasStarted && context.Response.StatusCode == StatusCodes.Status500InternalServerError)
                {
                    // Не зацикливаемся: если уже идёт наша страница — пропускаем
                    if (!context.Request.Path.StartsWithSegments("/Error/InternalServerError"))
                    {
                        context.Response.Redirect("/Error/InternalServerError");
                    }
                }
            }
        });

        app.MapStaticAssets();
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}")
            .WithStaticAssets();
        app.MapFallbackToController("NotFound", "Error");
        app.Run();
    }
}