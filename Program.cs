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
        var nlogLogger = NLog.LogManager.GetCurrentClassLogger();
        try
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllersWithViews();

            builder.Services.AddDbContext<BlogContext>(options =>
                options.UseSqlite("Data Source=blog.db"));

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
                options.AccessDeniedPath = "/Error/AccessDenied";
                options.LoginPath = "/Auth/Login";
                options.LogoutPath = "/Auth/Logout";
                options.ExpireTimeSpan = TimeSpan.FromDays(7);
                options.SlidingExpiration = true;
            });

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("AuthenticatedUser", p => p.RequireAuthenticatedUser());
                options.AddPolicy("UserOrModerator", p => p.RequireRole("Пользователь", "Модератор"));
                options.AddPolicy("ModeratorOnly", p => p.RequireRole("Модератор"));
                options.AddPolicy("AdminOrModerator", p => p.RequireRole("Администратор", "Модератор"));
            });

            builder.Services.AddScoped<IArticleService, ArticleService>();
            builder.Services.AddScoped<ITagService, TagService>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IRoleService, RoleService>();
            builder.Services.AddScoped<ICommentService, CommentService>();
            builder.Services.AddScoped<IAuthService, AuthService>();

            builder.Services.AddScoped<IValidator<ArticleCreateViewModel>, ArticleValidator>();
            builder.Services.AddScoped<IArticleEditValidator, ArticleValidator>();
            builder.Services.AddScoped<IValidator<EditUserViewModel>, UserValidator>();
            builder.Services.AddScoped<IValidator<TagCreateViewModel>, TagValidator>();
            builder.Services.AddScoped<IValidator<TagEditViewModel>, TagEditValidator>();
            builder.Services.AddScoped<IValidator<RoleCreateViewModel>, RoleValidator>();

            builder.Services.AddScoped<IArticleFeedRepository, ArticleFeedRepository>();
            builder.Services.AddScoped<ITagFeedRepository, TagFeedRepository>();
            builder.Services.AddScoped<IRoleFeedRepository, RoleFeedRepository>();
            builder.Services.AddScoped<ICommentFeedRepository, CommentFeedRepository>();
            builder.Services.AddScoped<IUserFeedRepository, UserFeedRepository>();

            builder.Services.AddSingleton<IUserActionLogger, UserActionLogger>();
            builder.Services.AddHttpContextAccessor();

            var app = builder.Build();

            app.UseExceptionHandler("/Error/InternalServerError");

            if (!app.Environment.IsDevelopment())
            {
                app.UseHsts();
            }
            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapFallbackToController("NotFound", "Error");
            /*app.MapGet("/boom", () =>
             {
                 throw new InvalidOperationException("Тестовый сбой");
             });*/
            app.Run();
        }
        catch (Exception ex)
        {
            nlogLogger.Fatal(ex, "Приложение не запустилось");
            throw;
        }
        finally
        {
            NLog.LogManager.Shutdown();
        }
    }
}