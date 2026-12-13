using Blog.Services.Logger;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace Blog.Services.Logger;

public class UserActionLogger : IUserActionLogger
{
    private readonly ILogger _audit;                       // именованный логгер "Audit" — см. правило в nlog.config
    private readonly IHttpContextAccessor _http;           // нужен для HttpContext (User/Request.Path)

    public UserActionLogger(ILoggerFactory loggerFactory, IHttpContextAccessor http)
    {
        _audit = loggerFactory.CreateLogger("Audit");      // имя ровно "Audit" → правило сработает
        _http = http;
    }

    public Task LogAsync(string action, string? details = null, string? username = null)
    {
        var user = _http.HttpContext?.User;
        var name = username ?? user?.FindFirstValue(ClaimTypes.Name) ?? "Гость";
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "-";
        var path = _http.HttpContext?.Request.Path ?? "-";

        _audit.LogInformation("[AUDIT] {Action} | user={Username} (id={UserId}) | path={Path} | {Details}",
            action, name, userId, path, details ?? "");

        return Task.CompletedTask;
    }
}