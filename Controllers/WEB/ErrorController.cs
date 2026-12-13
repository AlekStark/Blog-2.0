using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers.WEB;

public class ErrorController : Controller
{
    // 500 «Что-то пошло не так» (глобальный: UseExceptionHandler → /Error/InternalServerError)
    [AllowAnonymous]
    [HttpGet]
    public IActionResult InternalServerError()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View();                    // Views/Error/InternalServerError.cshtml «Что-то пошло не так»
    }

    // 404 (fallback MapFallbackToController("NotFound","Error")) — только если экшена НЕТ (grep; нет → добавить, есть → не дублирую)
    [AllowAnonymous]
    [HttpGet]
    public IActionResult NotFoundAction() // имя = "NotFound" если так зарегистрирован fallback; имя экшена = "NotFound" (MapFallbackToController зовёт действие "NotFound" — экшен ИМЯ "NotFound", не "NotFoundAction")
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("NotFound");          // Views/Error/NotFound.cshtml
    }

    // 403 (AddCookie AccessDeniedPath → /Error/AccessDenied) — если экшена нет — 1 метод AccessDenied (не дублирую если есть)
}