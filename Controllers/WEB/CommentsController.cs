using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Comments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Blog.Controllers.WEB;

[Route("[controller]/[action]")]
public class CommentsController : Controller
{
    private readonly BlogContext _context;

    public CommentsController(BlogContext context)
    {
        _context = context;
    }

    #region — Создание комментария (WEB)

    [Authorize(Policy = "UserOrModerator")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateComment(CommentCreateViewModel model)
    {
        // Если данные невалидны — возвращаем ту же страницу с ошибками
        if (!ModelState.IsValid)
        {
            // Загружаем статью для отображения формы с контекстом
            var articleForView = await _context.Articles
                .Include(a => a.Author)
                .FirstOrDefaultAsync(a => a.Id == model.ArticleId);

            if (articleForView != null)
                ViewBag.ArticleTitle = articleForView.Title;

            return View(model); // ← Возвращаем View с ошибками валидации
        }

        // Получаем id текущего пользователя ДО обращения к БД
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        // Преобразуем строку в int
        if (!int.TryParse(currentUserIdStr, out int currentUserId))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            return View(model);
        }

        // Проверяем существование статьи
        var article = await _context.Articles.FindAsync(model.ArticleId);
        if (article == null)
        {
            ModelState.AddModelError("ArticleId", "Статья не найдена");
            return View(model);
        }

        // Определяем автора комментария
        int finalAuthorId;
        bool isAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор");

        if (model.UserId.HasValue)
        {
            // Пользователь пытается создать комментарий от имени другого
            if (!isAdminOrModerator)
                return Forbid(); // Обычный пользователь не может комментировать за другого!

            // Проверяем существование указанного автора
            var user = await _context.Users.FindAsync(model.UserId.Value);
            if (user == null)
            {
                ModelState.AddModelError("UserId", "Автор не найден");
                return View(model);
            }
            finalAuthorId = user.Id;
        }
        else
        {
            // Используем текущего пользователя как автора
            finalAuthorId = currentUserId; // Уже int — не нужно Parse!
        }

        // Создаём комментарий
        var comment = new Comment
        {
            Content = model.Content.Trim(),
            ArticleId = model.ArticleId,
            UserId = finalAuthorId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        // Веб-сообщение об успехе через TempData
        TempData["SuccessMessage"] = "Комментарий успешно добавлен!";

        // Редирект на страницу статьи (а не JSON Ok!)
        return RedirectToAction("Details", "Articles", new { id = model.ArticleId });
    }

    #endregion

    #region — Редактирование комментария (WEB)

    /// <summary>
    /// GET: /Comments/EditComment/{id} — форма редактирования комментария
    /// </summary>
    [Authorize]
    [HttpGet("EditComment/{id}")]
    public async Task<IActionResult> EditCommentWeb(int id)
    {
        // Получаем id текущего пользователя ДО загрузки комментария
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        // Преобразуем в int
        if (!int.TryParse(currentUserIdStr, out int currentUserId))
        {
            TempData["ErrorMessage"] = "Неверный формат идентификатора пользователя";
            return RedirectToAction("Index", "Home");
        }

        // Загружаем комментарий с проверкой прав в одном запросе
        var comment = await _context.Comments
            .Include(c => c.Article)
            .Where(c => c.Id == id)
            .Select(c => new
            {
                Comment = c,
                IsOwner = c.UserId == currentUserId, // Сравниваем int с int!
                IsAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор")
            })
            .FirstOrDefaultAsync();

        if (comment == null)
        {
            TempData["ErrorMessage"] = "Комментарий не найден";
            return RedirectToAction("Index", "Home");
        }

        // Проверка прав ДО показа формы
        if (!comment.IsAdminOrModerator && !comment.IsOwner)
        {
            TempData["ErrorMessage"] = "У вас нет прав для редактирования этого комментария";
            return RedirectToAction("Details", "Articles", new { id = comment.Comment.ArticleId });
        }

        // Формируем ViewModel для формы
        var viewModel = new CommentEditViewModel
        {
            Id = comment.Comment.Id,
            Content = comment.Comment.Content,
            ArticleId = comment.Comment.ArticleId
        };

        // Передаём название статьи для отображения в форме
        ViewBag.ArticleTitle = comment.Comment.Article?.Title ?? "Статья";

        return View(viewModel); // ← Возвращаем View, а не JSON!
    }

    [Authorize]
    [HttpPost("EditComment/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCommentWeb(int id, CommentEditViewModel model)
    {
        if (id != model.Id)
        {
            ModelState.AddModelError("", "ID комментария в URL и теле запроса не совпадают");
            return View(model);
        }

        if (!ModelState.IsValid)
            return View(model);

        // Получаем id текущего пользователя
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        if (!int.TryParse(currentUserIdStr, out int currentUserId))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            return View(model);
        }

        // Загружаем комментарий с проверкой прав
        var comment = await _context.Comments
            .Where(c => c.Id == id)
            .Select(c => new
            {
                Comment = c,
                IsOwner = c.UserId == currentUserId,
                IsAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор")
            })
            .FirstOrDefaultAsync();

        if (comment == null)
        {
            TempData["ErrorMessage"] = "Комментарий не найден";
            return RedirectToAction("Index", "Home");
        }

        // Проверка прав ДО обновления
        if (!comment.IsAdminOrModerator && !comment.IsOwner)
        {
            TempData["ErrorMessage"] = "У вас нет прав для редактирования этого комментария";
            return RedirectToAction("Details", "Articles", new { id = comment.Comment.ArticleId });
        }

        // Проверяем существование новой статьи (если ArticleId меняется)
        var article = await _context.Articles.FindAsync(model.ArticleId);
        if (article == null)
        {
            ModelState.AddModelError("ArticleId", "Статья не найдена");
            return View(model);
        }

        // Обновляем поля
        comment.Comment.Content = model.Content.Trim();
        comment.Comment.ArticleId = model.ArticleId;
        comment.Comment.UpdatedAt = DateTime.UtcNow;

        _context.Comments.Update(comment.Comment);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Комментарий успешно обновлён!";
        return RedirectToAction("Details", "Articles", new { id = model.ArticleId }); // ← Редирект, а не Ok()
    }
    #endregion

    #region -Удаление комментариев
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteComment(int id)
    {
        // Получаем id текущего пользователя ДО загрузки комментария
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId))
            return Unauthorized(new { message = "Требуется аутентификация" });

        // Загружаем комментарий с проверкой прав в одном запросе
        var commentData = await _context.Comments
            .Where(c => c.Id == id)
            .Select(c => new
            {
                Comment = c,
                IsOwner = c.UserId.ToString() == currentUserId,
                IsAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор")
            })
            .FirstOrDefaultAsync();

        if (commentData == null)
            return NotFound(new { message = "Комментарий не найден" });

        // Проверка прав ДО удаления
        if (!commentData.IsAdminOrModerator && !commentData.IsOwner)
            return Forbid();

        _context.Comments.Remove(commentData.Comment);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Комментарий успешно удалён", commentId = id });
    }

    #endregion

    #region - Все комментарии
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllComment()
    {
        var comments = await _context.Comments
            .Include(c => c.Article)
            .Include(c => c.User)
            .Select(c => new
            {
                c.Id,
                c.Content,
                c.ArticleId,
                c.UserId,
                c.CreatedAt,
                c.UpdatedAt,
                Article = c.Article != null ? new { c.Article.Id, c.Article.Title } : null,
                User = c.User != null ? new { c.User.Id, c.User.Username } : null
            })
            .ToListAsync();

        return Ok(comments);
    }

    #endregion

    #region -Комментарий по Id
    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetCommentById(int id)
    {
        var comment = await _context.Comments
            .Include(c => c.Article)
            .Include(c => c.User)
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.Content,
                c.ArticleId,
                c.UserId,
                c.CreatedAt,
                c.UpdatedAt,
                Article = c.Article != null ? new { c.Article.Id, c.Article.Title } : null,
                User = c.User != null ? new { c.User.Id, c.User.Username } : null
            })
            .FirstOrDefaultAsync();

        if (comment == null)
            return NotFound(new { message = "Комментарий не найден" });

        return Ok(comment);
    }
    #endregion

}