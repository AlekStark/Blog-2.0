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

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(builder.Configuration.GetSection("AppSettings:Token").Value)),
                    ValidateIssuer = false,
                    ValidateAudience = false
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

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseRouting();

        app.UseAuthentication();
        app.UseAuthorization();

        // ⚠️ ВАЖНО: Middleware обработки ошибок должен идти ДО MapControllers!
        // Но ПОСЛЕ UseAuthentication/UseAuthorization, чтобы они успели отработать
        app.Use(async (context, next) =>
        {
            await next();

            // Проверяем, не начат ли уже ответ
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
            }
        });

        app.MapStaticAssets();
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}")
            .WithStaticAssets();

        app.Run();
    }
}