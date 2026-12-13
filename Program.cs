using Blog.Data;
using Blog.Repositories;
using Blog.Services.Articles;
using Blog.Services.Comments;
using Blog.Services.Logger;
using Blog.Services.Roles;
using Blog.Services.Tags;
using Blog.Services.Users;
using Blog.Services.Validation;
using Blog.ViewModels.Articles;
using Blog.ViewModels.Roles;
using Blog.ViewModels.Tags;
using Blog.ViewModels.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NLog.Web;
using System.Text;

namespace Blog;

public class Program
{
    public static void Main(string[] args)
    {
        //var nlogLogger = NLogBuilder.ConfigureNLog("NLog.config").GetCurrentClassLogger();
        var nlogLogger = NLog.LogManager.GetCurrentClassLogger();
        try
        {
            
            var builder = WebApplication.CreateBuilder(args);
        
            builder.Logging.ClearProviders(); 
        
            builder.Host.UseNLog();
        
            builder.Logging.SetMinimumLevel(LogLevel.Trace);
            // ── 1. MVC ──
            builder.Services.AddControllersWithViews();

            // ── 2. DbContext ──
            builder.Services.AddDbContext<BlogContext>(options =>
                options.UseSqlite("Data Source=blog.db"));

            // ── 3. Аутентификация: JWT (API/токен-кука) + Cookies (веб-401/403 → страницы) ──
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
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

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Cookies["auth_token"];
                        if (!string.IsNullOrEmpty(token)) context.Token = token;
                        return Task.CompletedTask;
                    }
                };
            })
            .AddCookie("Cookies", options =>
            {
                options.AccessDeniedPath = "/Error/AccessDenied";   // 403 → страница, не JSON
                options.LoginPath = "/Auth/Login";                 // 401 → вход
                options.LogoutPath = "/Auth/Logout";
                options.ExpireTimeSpan = TimeSpan.FromDays(7);
                options.SlidingExpiration = true;
            });

            // ── 4. Авторизация (политики) ──
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("AuthenticatedUser", p => p.RequireAuthenticatedUser());
                options.AddPolicy("UserOrModerator", p => p.RequireRole("Пользователь", "Модератор"));
                options.AddPolicy("ModeratorOnly", p => p.RequireRole("Модератор"));
                options.AddPolicy("AdminOrModerator", p => p.RequireRole("Администратор", "Модератор"));
            });



            // ── 5. СЕРВИСЫ (все до Build()) — НЕ после ──
            builder.Services.AddScoped<IArticleService, ArticleService>();
            builder.Services.AddScoped<ITagService, TagService>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IRoleService, RoleService>();
            builder.Services.AddScoped<ICommentService, CommentService>();
            builder.Services.AddScoped<IAuthService, AuthService>();

            // ── 6. ВАЛИДАТОРЫ (все до Build()) — НЕ после ──
            builder.Services.AddScoped<IValidator<ArticleCreateViewModel>, ArticleValidator>();      
            builder.Services.AddScoped<IArticleEditValidator, ArticleValidator>();
            builder.Services.AddScoped<IValidator<EditUserViewModel>, UserValidator>();
            builder.Services.AddScoped<IValidator<TagCreateViewModel>, TagValidator>();
            builder.Services.AddScoped<IValidator<TagEditViewModel>, TagEditValidator>();
            builder.Services.AddScoped<IValidator<RoleCreateViewModel>, RoleValidator>();

            // ── 7. РЕПОЗИТОРИИ (все до Build()) — НЕ после ──
            builder.Services.AddScoped<IArticleFeedRepository, ArticleFeedRepository>();
            builder.Services.AddScoped<ITagFeedRepository, TagFeedRepository>();
            builder.Services.AddScoped<IRoleFeedRepository, RoleFeedRepository>();
            builder.Services.AddScoped<ICommentFeedRepository, CommentFeedRepository>();
            builder.Services.AddScoped<IUserFeedRepository, UserFeedRepository>();

            builder.Services.AddSingleton<IUserActionLogger, UserActionLogger>();
            builder.Services.AddHttpContextAccessor();

            var app = builder.Build();   // ← ПОСЛЕ всех builder.Services.* (ниже — только app.Use*/Map*)

            // ── pipeline (после Build — только app.*) ──
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error/InternalServerError");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();   // порядок фиксирован: Routing → Authn → Authz → Map
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapFallbackToController("NotFound", "Error");

            app.Run();
        }
        catch (Exception ex)
        {
            nlogLogger.Fatal(ex, "Приложение не запустилось");   // стартовые ошибки — в файл
            throw;
        }
        finally
        {
            NLog.LogManager.Shutdown();
        }
    }
}