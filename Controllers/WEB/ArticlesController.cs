using Blog.Data;
using Blog.Services.Articles;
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
    private readonly IArticleService _service;

    public ArticlesController(BlogContext context, IArticleService service)
    {
        _context = context;
        _service = service;
    }

    #region — Все статьи (чтение списка — пока здесь, шаг 2 позже в репозиторий чтения)

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Articles()
    {
        var articles = await _context.Articles
            .Include(a => a.Author)
            .Include(a => a.ArticleTags).ThenInclude(at => at.Tag)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        ViewBag.CanCreate = User.Identity?.IsAuthenticated == true &&
            (User.IsInRole("Пользователь") || User.IsInRole("Модератор") || User.IsInRole("Администратор"));

        return View(articles);
    }

    // Дублирующий GET-список (старое имя) — оставляем как есть
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllArticles()
    {
        var articles = await _context.Articles
            .Include(a => a.Author)
            .Include(a => a.ArticleTags).ThenInclude(at => at.Tag)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        ViewBag.CanCreateArticle = User.Identity?.IsAuthenticated == true &&
            (User.IsInRole("Пользователь") || User.IsInRole("Модератор") || User.IsInRole("Администратор"));

        return View("Articles", articles);
    }

    #endregion

    #region — Создание статьи

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> CreateArticle()
    {
        var vm = new ArticleCreateViewModel
        {
            AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync()
        };
        return View(vm);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateArticle(ArticleCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
            return View(model);
        }

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            model.AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
            return View(model);
        }

        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");

        var result = await _service.CreateAsync(model, uid);   // бизнес-правила вынесены
        if (!result.IsSuccess)
        {
            model.AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
            ModelState.AddModelError("", result.Error!);
            return View(model);
        }

        TempData["SuccessMessage"] = "Статья успешно создана!";
        return RedirectToAction("Articles");
    }

    #endregion

    #region — Детальный просмотр

    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> Details(int id)
    {
        var article = await _context.Articles
            .Include(a => a.Author)
            .Include(a => a.ArticleTags).ThenInclude(at => at.Tag)
            .FirstOrDefaultAsync(a => a.Id == id);

        ViewBag.ArticleComments = await _context.Comments
            .Where(c => c.ArticleId == id)
            .Include(c => c.User)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        if (article is null) return NotFound();

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool canEdit = false;
        if (!string.IsNullOrEmpty(uidStr) && int.TryParse(uidStr, out int uid))
        {
            bool isAuthor = article.AuthorId == uid;
            bool isAdmin = User.IsInRole("Администратор");
            canEdit = isAuthor || isAdmin;
        }

        ViewBag.CanEdit = canEdit;
        return View(article);
    }

    #endregion

    #region — WEB редактирование статьи

    [Authorize]
    [HttpGet("Edit/{id}")]
    public async Task<IActionResult> EditArticleWeb(int id)
    {
        var article = await _context.Articles
            .Include(a => a.ArticleTags).ThenInclude(at => at.Tag)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (article is null) return NotFound();

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        int.TryParse(uidStr, out int uid);
        bool isOwner = article.AuthorId == uid;
        bool isAdmin = User.IsInRole("Администратор") || User.IsInRole("Модератор");
        if (!isOwner && !isAdmin) return Forbid();

        var vm = new ArticleEditViewModel
        {
            Id = article.Id,
            Title = article.Title,
            Content = article.Content,
            SelectedTagIds = article.ArticleTags?.Select(at => at.TagId).ToList() ?? new List<int>(),
            AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync()
        };
        return View("EditArticle", vm);
    }

    [Authorize]
    [HttpPost("Edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditArticleWeb(int id, ArticleEditViewModel model)
    {
        if (id != model.Id)
        {
            ModelState.AddModelError("", "ID статьи в URL и теле запроса не совпадают");
            model.AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
            return View(model);
        }

        if (!ModelState.IsValid)
        {
            model.AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
            return View(model);
        }

        var article = await _context.Articles.Include(a => a.ArticleTags).FirstOrDefaultAsync(a => a.Id == id);
        if (article is null) return NotFound();

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        int.TryParse(uidStr, out int uid);
        bool isOwner = article.AuthorId == uid;
        bool isAdmin = User.IsInRole("Администратор") || User.IsInRole("Модератор");
        if (!isOwner && !isAdmin) return Forbid();

        var result = await _service.EditAsync(id, model, uid, isAdmin);   // бизнес-правила вынесены
        if (!result.IsSuccess)
        {
            model.AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
            ModelState.AddModelError("", result.Error!);
            return View(model);
        }

        TempData["SuccessMessage"] = "Статья успешно обновлена!";
        return RedirectToAction("Details", new { id = article.Id });
    }

    #endregion

    #region — Удаление статьи (WEB)

    [Authorize]
    [HttpPost("Delete/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteArticleWeb(int id)
    {
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid))
        {
            TempData["ErrorMessage"] = "Неверный формат идентификатора пользователя";
            return RedirectToAction("Articles");
        }

        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");

        var result = await _service.DeleteAsync(id, uid, isAdminOrMod);   // бизнес-правила вынесены
        if (!result.IsSuccess)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction("Articles");
        }

        TempData["SuccessMessage"] = "Статья успешно удалена!";
        return RedirectToAction("Articles");
    }

    #endregion
}