using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers;

[Route("[controller]/[action]")]
public class ErrorController : Controller
{
    /// <summary>
    /// 403 — Доступ запрещён (нет прав / не та роль)
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = 403;
        ViewData["Title"] = "Доступ запрещён";
        return View();
    }

    /// <summary>
    /// 404 — Ресурс не найден (маршрут не существует)
    /// </summary>
    [HttpGet("{*url}")]
    [AllowAnonymous]
    public IActionResult NotFound(string? url = null)
    {
        Response.StatusCode = 404;
        ViewData["Title"] = "Страница не найдена";
        return View("NotFound");
    }
    [AllowAnonymous]
    [HttpGet]
    public IActionResult InternalServerError()
    {
        Response.StatusCode = 500;
        ViewData["Title"] = "Что-то пошло не так"; 
        return View(); 
    }
}