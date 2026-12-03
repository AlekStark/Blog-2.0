using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Route("[controller]/[action]")]
public class CommentsController : Controller
{
    // GET: /Comments - список всех комментариев
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // GET: /Comments/Details/{id} - детали комментария
    [HttpGet("{id}")]
    public IActionResult Details(int id)
    {
        return View();
    }
}