using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers.WEB;

public class ErrorController : Controller
{

    [AllowAnonymous]
    [HttpGet]
    public IActionResult InternalServerError()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View();
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult NotFound() 
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("NotFound");
    }
}