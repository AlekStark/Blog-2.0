using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Controllers.WEB;

[Route("[controller]/[action]")]
public class TagsController : Controller
{
    // GET: /Tags - список всех тегов
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // GET: /Tags/Details/{id} - детали тега со статьями
    [HttpGet("{id}")]
    public IActionResult Details(int id)
    {
        return View();
    }
}