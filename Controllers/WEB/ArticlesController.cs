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
            .Include(a => a.Author) // Загружаем автора
            .Include(a => a.ArticleTags) // ← ДОБАВЬ ЭТУ СТРОКУ!
                .ThenInclude(at => at.Tag) // ← И ЭТУ ТОЖЕ!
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

    // GET: /Articles/Details/{id} - детальный просмотр статьи
    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> Details(int id)
    {
        var article = await _context.Articles
            .Include(a => a.Author) // Загружаем автора
            .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag) // Загружаем теги
            .FirstOrDefaultAsync(a => a.Id == id);

        if (article == null)
            return NotFound();

        // Получаем ID текущего пользователя как строку
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Преобразуем в int для сравнения, если пользователь авторизован
        bool isAuthor = false;
        if (!string.IsNullOrEmpty(currentUserIdStr))
        {
            // Если AuthorId в базе int, преобразуем строку в число
            if (int.TryParse(currentUserIdStr, out int currentUserId))
            {
                isAuthor = article.AuthorId == currentUserId;
            }
        }

        bool isAdmin = User.IsInRole("Администратор");
        bool canEdit = isAuthor || isAdmin;

        ViewBag.CanEdit = canEdit;

        return View(article);
    }

    [HttpGet("Edit/{id}")]
    public async Task<IActionResult> Edit(int id)
    {
        var article = await _context.Articles
            .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (article == null) return NotFound();

        // Проверка прав доступа...

        var viewModel = new ArticleEditViewModel
        {
            Id = article.Id,
            Title = article.Title,
            Content = article.Content,
            TagNames = string.Join(", ",
                article.ArticleTags?.Select(at => at.Tag.Name) ?? Enumerable.Empty<string>()),
            AllTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync()
        };

        return View(viewModel);
    }

    [HttpPost("Edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ArticleEditViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        // Загружаем статью ДО проверки прав!
        var article = await _context.Articles
            .Include(a => a.ArticleTags)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (article == null)
            return NotFound();

        // Проверка прав доступа - теперь у нас есть article
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool isAuthor = false;
        bool isAdmin = User.IsInRole("Администратор");

        if (!string.IsNullOrEmpty(currentUserIdStr))
        {
            if (int.TryParse(currentUserIdStr, out int parsedUserId))
            {
                isAuthor = article.AuthorId == parsedUserId; // Теперь работает!
            }
        }

        if (!isAuthor && !isAdmin)
            return Forbid();

        if (!ModelState.IsValid)
        {
            model.AllTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
            return View(model);
        }

        // Обновляем данные статьи - переменная article доступна!
        article.Title = model.Title.Trim();
        article.Content = model.Content;
        article.UpdatedAt = DateTime.UtcNow;

        // ОБРАБОТКА ТЕГОВ
        if (!string.IsNullOrWhiteSpace(model.TagNames))
        {
            var tagNames = model.TagNames.Split(',')
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct()
                .ToList();

            // Удаляем старые связи
            _context.ArticleTags.RemoveRange(article.ArticleTags);

            foreach (var tagName in tagNames)
            {
                var existingTag = await _context.Tags
                    .FirstOrDefaultAsync(t => t.Name.ToLower() == tagName.ToLower());

                if (existingTag == null)
                {
                    existingTag = new Tag { Name = tagName };
                    _context.Tags.Add(existingTag);
                    await _context.SaveChangesAsync(); // Сохраняем чтобы получить Id
                }

                article.ArticleTags.Add(new ArticleTag
                {
                    TagId = existingTag.Id,
                    ArticleId = article.Id
                });
            }
        }
        else
        {
            _context.ArticleTags.RemoveRange(article.ArticleTags);
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Статья успешно обновлена!";
        return RedirectToAction("Details", new { id = article.Id });
    }
}