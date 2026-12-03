using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Articles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Blog.Controllers.WEB;

[Route("[controller]/[action]")]
public class ArticlesController : Controller
{
    private readonly BlogContext _context;

    public ArticlesController(BlogContext context)
    {
        _context = context;
    }

    // GET: /Articles - список всех статей
    [HttpGet]
    public async Task<IActionResult> Articles()
    {
        var articles = await _context.Articles
            .Include(a => a.Author)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        return View(articles);
    }

    // GET: /Articles/Create - форма создания
    [Authorize]
    [HttpGet]
    public IActionResult CreateArticle()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateArticle(ArticleCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        // Преобразуем строку в int
        if (!int.TryParse(currentUserIdStr, out int currentUserId))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            return View(model);
        }

        var article = new Article
        {
            Title = model.Title,
            Content = model.Content,
            AuthorId = currentUserId, // Теперь присваиваем int
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Articles.Add(article);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Статья успешно создана!";
        return RedirectToAction("Articles");
    }

    // GET: /Articles/Details/{id} - просмотр статьи
    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> Details(int id)
    {
        var article = await _context.Articles
            .Include(a => a.Author)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (article == null)
            return NotFound();

        return View(article);
    }
}