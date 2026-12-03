using Blog.Data;
using Blog.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace Blog.Controllers.WEB;

public class HomeController : Controller
{
    private readonly BlogContext _context;
    public HomeController(BlogContext context)
    {
        _context = context;
    }
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var articles = await _context.Articles
            .Include(a => a.Author)
            .Include(a => a.ArticleTags).ThenInclude(at => at.Tag)
            .OrderByDescending(a => a.CreatedAt)
            .Take(6) // или .ToListAsync() без Take
            .ToListAsync();

        // ГАРАНТИРУЕМ, что никогда не вернём null!
        return View(articles ?? new List<Article>());
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // GET: /Home/About - О проекте
    [HttpGet]
    public IActionResult About()
    {
        ViewData["Title"] = "О проекте";
        return View();
    }

    // GET: /Home/Contacts - Контакты
    [HttpGet]
    public IActionResult Contacts()
    {
        ViewData["Title"] = "Контакты";
        return View();
    }
}
