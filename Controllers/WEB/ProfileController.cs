using Blog.Services.Users;
using Blog.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Blog.Controllers.WEB;

[Route("[controller]/[action]")]
public class ProfileController : Controller
{
    private readonly IUserService _service;

    public ProfileController(IUserService service)
    {
        _service = service;
    }

    // GET: /Profile — просмотр профиля текущего пользователя
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr))
            return RedirectToAction("Login", "Auth");

        if (!int.TryParse(uidStr, out int uid))
        {
            TempData["ErrorMessage"] = "Неверный формат ID пользователя";
            return RedirectToAction("Index", "Home");
        }

        var user = await _service.GetCurrentUserProfileAsync(uid);
        if (user is null)
            return NotFound();

        var vm = new EditUserViewModel
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };

        return View(vm);
    }
}