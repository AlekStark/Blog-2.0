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

    #region  - Все статьи
    // GET: /Articles/Articles — список всех статей
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Articles()
    {
        var articles = await _context.Articles
            .Include(a => a.Author)
            .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        ViewBag.CanCreate = User.Identity?.IsAuthenticated == true &&
            (User.IsInRole("Пользователь") || User.IsInRole("Модератор") || User.IsInRole("Администратор"));

        return View(articles);
    }
    #endregion
    #region - Создание статьи
    // GET: /Articles/CreateArticle — форма создания с чекбоксами тегов
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> CreateArticle()
    {
        var viewModel = new ArticleCreateViewModel
        {
            // Загружаем ВСЕ теги из БД для отображения чекбоксов
            AvailableTags = await _context.Tags
                .OrderBy(t => t.Name)
                .ToListAsync()
        };

        return View(viewModel);
    }

    // POST: /Articles/CreateArticle — создание статьи с выбранными тегами
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateArticle(ArticleCreateViewModel model)
    {
        // Если данные невалидны — возвращаем форму с тегами
        if (!ModelState.IsValid)
        {
            model.AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
            return View(model);
        }

        // Получаем ID текущего пользователя из токена
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        if (!int.TryParse(currentUserIdStr, out int currentUserId))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            model.AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
            return View(model);
        }

        // Проверяем права: пользователь может создать статью только от своего имени
        // (или админ/модератор — от любого)
        bool isAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор");

        // В этой версии AuthorId всегда = текущему пользователю
        // (поле AuthorId из формы не используем для WEB)
        int finalAuthorId = currentUserId;

        // === ОБРАБОТКА ТЕГОВ (флаги/чекбоксы) ===
        List<Tag> selectedTags = new List<Tag>();

        if (model.SelectedTagIds != null && model.SelectedTagIds.Any())
        {
            // Получаем теги по выбранным ID из чекбоксов
            selectedTags = await _context.Tags
                .Where(t => model.SelectedTagIds.Contains(t.Id))
                .ToListAsync();

            // Проверяем что все указанные теги найдены
            if (selectedTags.Count != model.SelectedTagIds.Distinct().Count())
            {
                ModelState.AddModelError("", "Один или несколько выбранных тегов не найдены");
                model.AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
                return View(model);
            }
        }

        // Создаём статью
        var article = new Article
        {
            Title = model.Title.Trim(),
            Content = model.Content,
            AuthorId = finalAuthorId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ArticleTags = selectedTags.Select(t => new ArticleTag { Tag = t }).ToList()
        };

        _context.Articles.Add(article);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Статья успешно создана!";
        return RedirectToAction("Articles");
    }

    #endregion
    #region — детальный просмотр

    // GET: /Articles/Details/{id} — детальный просмотр
    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> Details(int id)
    {
        var article = await _context.Articles
            .Include(a => a.Author)
            .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
            .FirstOrDefaultAsync(a => a.Id == id);

        ViewBag.ArticleComments = await _context.Comments
            .Where(c => c.ArticleId == id)
            .Include(c => c.User)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        if (article == null)
            return NotFound();

        // Проверка прав для отображения кнопок редактирования
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool canEdit = false;

        if (!string.IsNullOrEmpty(currentUserIdStr) &&
            int.TryParse(currentUserIdStr, out int currentUserId))
        {
            bool isAuthor = article.AuthorId == currentUserId;
            bool isAdmin = User.IsInRole("Администратор");
            canEdit = isAuthor || isAdmin;
        }

        ViewBag.CanEdit = canEdit;
        return View(article);
    }
    #endregion

    #region — WEB редактирование статьи

    // GET: /Articles/Edit/{id} — форма редактирования
    [Authorize]
    [HttpGet("Edit/{id}")]
    public async Task<IActionResult> EditArticleWeb(int id)
    {
        // Загружаем статью с тегами
        var article = await _context.Articles
            .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (article == null)
            return NotFound();

        // Проверка прав доступа
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        int.TryParse(currentUserIdStr, out int currentUserId);
        bool isOwner = article.AuthorId == currentUserId;
        bool isAdmin = User.IsInRole("Администратор") || User.IsInRole("Модератор");

        if (!isOwner && !isAdmin)
            return Forbid();

        // Формируем ViewModel для формы
        var viewModel = new ArticleEditViewModel
        {
            Id = article.Id,
            Title = article.Title,
            Content = article.Content,
            SelectedTagIds = article.ArticleTags?.Select(at => at.TagId).ToList() ?? new List<int>(),
            AvailableTags = await _context.Tags.OrderBy(t => t.Name).ToListAsync()
        };

        return View("EditArticle",viewModel); // ← Возвращаем View, а не JSON!
    }

    // POST: /Articles/Edit/{id} — сохранение изменений (WEB)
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

        // Загружаем статью
        var article = await _context.Articles
            .Include(a => a.ArticleTags)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (article == null)
            return NotFound();

        // Проверка прав доступа
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        int.TryParse(currentUserIdStr, out int currentUserId);
        bool isOwner = article.AuthorId == currentUserId;
        bool isAdmin = User.IsInRole("Администратор") || User.IsInRole("Модератор");

        if (!isOwner && !isAdmin)
            return Forbid();

        // Обновляем данные статьи
        article.Title = model.Title.Trim();
        article.Content = model.Content;
        article.UpdatedAt = DateTime.UtcNow;

        // Обновляем теги из чекбоксов
        if (model.SelectedTagIds != null && model.SelectedTagIds.Any())
        {
            // Удаляем старые связи
            _context.ArticleTags.RemoveRange(article.ArticleTags);

            // Добавляем новые
            foreach (var tagId in model.SelectedTagIds.Distinct())
            {
                article.ArticleTags.Add(new ArticleTag { TagId = tagId, ArticleId = article.Id });
            }
        }
        else
        {
            _context.ArticleTags.RemoveRange(article.ArticleTags);
        }

        _context.Articles.Update(article);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Статья успешно обновлена!";
        return RedirectToAction("Details", new { id = article.Id }); // ← Редирект, а не Ok()
    }

    #endregion
    #region — Удаление статьи (WEB)

    // POST: /Articles/Delete/{id} — удаление статьи (веб-версия)
    [Authorize]
    [HttpPost("Delete/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteArticleWeb(int id)
    {
        // Получаем id текущего пользователя ДО загрузки статьи
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        // Преобразуем в int
        if (!int.TryParse(currentUserIdStr, out int currentUserId))
        {
            TempData["ErrorMessage"] = "Неверный формат идентификатора пользователя";
            return RedirectToAction("Articles");
        }

        // Проверка существования статьи и прав доступа в одном запросе
        var article = await _context.Articles
            .Where(a => a.Id == id)
            .Select(a => new
            {
                Article = a,
                IsOwner = a.AuthorId == currentUserId, // Сравниваем int с int!
                IsAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор")
            })
            .FirstOrDefaultAsync();

        if (article == null)
        {
            TempData["ErrorMessage"] = "Статья не найдена";
            return RedirectToAction("Articles");
        }

        // Проверка прав ДО удаления
        if (!article.IsAdminOrModerator && !article.IsOwner)
        {
            TempData["ErrorMessage"] = "У вас нет прав для удаления этой статьи";
            return RedirectToAction("Details", new { id = article.Article.Id });
        }

        // Удаляем статью
        _context.Articles.Remove(article.Article);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Статья успешно удалена!";
        return RedirectToAction("Articles"); // ← Редирект на список, а не Ok()
    }

    #endregion

    #region Получение списка статей (WEB)

    /// <summary>
    /// GET: /Articles/GetAllArticles — список всех статей (веб-версия)
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllArticles()
    {
        var articles = await _context.Articles
            .Include(a => a.Author)
            .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        // Определяем, можно ли показывать кнопку создания
        ViewBag.CanCreateArticle = User.Identity?.IsAuthenticated == true &&
            (User.IsInRole("Пользователь") || User.IsInRole("Модератор") || User.IsInRole("Администратор"));

        // Передаём список статей в представление
        return View("Articles",articles);
    }

    #endregion

    #region — Статьи конкретного автора (WEB)

    [AllowAnonymous]
    [HttpGet("Author/{authorId}")]
    public async Task<IActionResult> ArticlesByAuthor(int authorId)
    {
        // Проверяем существование автора ДО загрузки статей
        var authorExists = await _context.Users.AnyAsync(u => u.Id == authorId);
        if (!authorExists)
        {
            TempData["ErrorMessage"] = "Автор не найден";
            return RedirectToAction("Articles"); // Редирект на общий список
        }

        // Загружаем статьи автора
        var articles = await _context.Articles
            .Where(a => a.AuthorId == authorId)
            .Include(a => a.Author)
            .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        // Передаём имя автора для заголовка страницы
        var author = await _context.Users.FindAsync(authorId);
        ViewBag.AuthorName = author?.Username ?? "Неизвестный автор";
        ViewBag.AuthorId = authorId;

        return View(articles); // ← View, а не Ok()!
    }

    #endregion
}
