using Blog.Data;
using Blog.Models;
using Blog.Repositories;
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
    private readonly BlogContext _context;              // только GET-чтения (Details статья+комментарии, Edit-GET форма) — шаг 2: репозиторий чтения по слову
    private readonly IArticleService _service;          // бизнес записи: Create/Edit/Delete + CanEdit (одно место)
    private readonly IArticleFeedRepository _feedRepo;  // чтение списка статей (шаг 2 репозиторий)
    private readonly ITagFeedRepository _tagFeed;       // справочник тегов для форм (единый источник, шаг 2)

    public ArticlesController(BlogContext context, IArticleService service,
                              IArticleFeedRepository feedRepo, ITagFeedRepository tagFeed)
    {
        _context = context;
        _service = service;
        _feedRepo = feedRepo;
        _tagFeed = tagFeed;
    }

    #region — Все статьи (чтение списка — репозиторий, не бизнес)

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Articles()
    {
        List<Article> articles = await _feedRepo.GetAllArticlesAsync();

        ViewBag.CanCreateArticle = User.Identity?.IsAuthenticated == true &&
            (User.IsInRole("Пользователь") || User.IsInRole("Модератор") || User.IsInRole("Администратор"));

        return View(articles);
    }

    // Дублирующий GET-список (старое имя) — оставляем (404 нет), тоже репозиторий, не бизнес
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllArticles()
    {
        List<Article> articles = await _feedRepo.GetAllArticlesAsync();

        ViewBag.CanCreateArticle = User.Identity?.IsAuthenticated == true &&
            (User.IsInRole("Пользователь") || User.IsInRole("Модератор") || User.IsInRole("Администратор"));

        return View("Articles", articles);
    }

    #endregion

    #region — Создание статьи (бизнес — сервис; контроллер: токен→int, AvailableTags из репозитория, TempData/redirect)

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> CreateArticle()
    {
        var vm = new ArticleCreateViewModel
        {
            AvailableTags = await _tagFeed.GetAllTagsAsync()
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
            model.AvailableTags = await _tagFeed.GetAllTagsAsync();       // единый источник
            return View(model);
        }

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            model.AvailableTags = await _tagFeed.GetAllTagsAsync();       // единый источник
            return View(model);
        }

        // роль для создания НЕ вычисляем: CreateAsync роль не принимает — автор всегда текущий юзер (правило в сервисе)
        var result = await _service.CreateAsync(model, uid);              // валидация по полям + теги существуют + Save — сервис
        if (!result.IsSuccess)
        {
            model.AvailableTags = await _tagFeed.GetAllTagsAsync();       // единый источник (было _context.Tags)
            ModelState.AddModelError("", result.Error!);                  // индивидуальный текст поля из валидатора
            return View(model);
        }

        TempData["SuccessMessage"] = "Статья успешно создана!";
        return RedirectToAction("Articles");
    }

    #endregion

    #region — Детальный просмотр (чтение + право «кнопка» — сервис, не ручной isOwner)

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
            // ПРАВО — сервис (одно место), не ручной isAuthor/isAdmin; модератор учтён в CanEditAsync (не «только Админ» как было)
            bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");
            canEdit = await _service.CanEditAsync(id, uid, isAdminOrMod);   // ← было: isAuthor = article.AuthorId == uid; isAdmin(role only) — дубль+расхождение
        }

        ViewBag.CanEdit = canEdit;
        return View(article);
    }

    #endregion

    #region — WEB редактирование статьи (бизнес — СЕРВИС, одно место; контроллер: CanEdit + вызов + AvailableTags + redirect)

    [Authorize]
    [HttpGet("Edit/{id}")]
    public async Task<IActionResult> EditArticleWeb(int id)
    {
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid)) return Forbid();

        // ПРАВО — сервис (одно место), не ручная загрузка+isOwner/isAdmin в контроллере:
        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");
        if (!await _service.CanEditAsync(id, uid, isAdminOrMod)) return Forbid();   // ← было: загрузка статьи для прав + 2 ручных сравнения

        var article = await _context.Articles                                   // чтение ФОРМЫ (не бизнес; шаг 2 — репозиторий GetArticleForEditAsync по слову)
            .Include(a => a.ArticleTags).ThenInclude(at => at.Tag)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (article is null) return NotFound();

        var vm = new ArticleEditViewModel
        {
            Id = article.Id,
            Title = article.Title,
            Content = article.Content,
            SelectedTagIds = article.ArticleTags?.Select(at => at.TagId).ToList() ?? new List<int>(),
            AvailableTags = await _tagFeed.GetAllTagsAsync()                    // ← единый источник (было _context.Tags)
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
            model.AvailableTags = await _tagFeed.GetAllTagsAsync();             // единый источник
            return View("EditArticle", model);
        }

        if (!ModelState.IsValid)
        {
            model.AvailableTags = await _tagFeed.GetAllTagsAsync();             // единый источник
            return View("EditArticle", model);
        }

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            model.AvailableTags = await _tagFeed.GetAllTagsAsync();
            return View("EditArticle",model);
        }

        // ПРАВО + загрузка-для-сохранения + Trim/теги/Update/Save — ВСЁ в сервисе (EditAsync). Контроллер НЕ делает этого.
        // isOwner/isAdmin вручную УБРАНЫ (дубль: сервис проверяет сам в EditAsync — одно место).
        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");
        var result = await _service.EditAsync(id, model, uid, isAdminOrMod);    // ← бизнес-правила: право/Trim/UtcNow/теги/Update/Save (одно место)
        if (!result.IsSuccess)
        {
            model.AvailableTags = await _tagFeed.GetAllTagsAsync();
            ModelState.AddModelError("", result.Error!);
            return View("EditArticle", model);
        }

        TempData["SuccessMessage"] = "Статья успешно обновлена!";
        return RedirectToAction("Details", new { id = model.Id });              // id из model (article в контроллере не грузим)
    }

    #endregion

    #region — Удаление статьи (WEB) — уже тонко (право+каскад+Save в сервисе; вызов+TempData+redirect)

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

        var result = await _service.DeleteAsync(id, uid, isAdminOrMod);         // бизнес (право/каскад/Save) — сервис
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