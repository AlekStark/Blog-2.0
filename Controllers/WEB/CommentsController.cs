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
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateComment(CommentCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            return Unauthorized();

        if (!await _context.Articles.AnyAsync(a => a.Id == model.ArticleId))
            return NotFound();

        _context.Comments.Add(new Comment
        {
            Content = model.Content.Trim(),
            ArticleId = model.ArticleId,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Комментарий добавлен!";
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

    #region — Все комментарии (WEB)
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> AllComments()
    {
        var comments = await _context.Comments
            .Include(c => c.Article)
            .Include(c => c.User)            // ← User, не Users
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CommentListViewModel
            {
                Id = c.Id,
                Content = c.Content,
                ArticleId = c.ArticleId,
                UserId = (int)c.UserId,           // ← int
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,     // ← DateTime (не ?)
                ArticleTitle = c.Article != null ? c.Article.Title : null,
                Username = c.User != null ? c.User.Username : null  // ← проверь регистр!
            })
            .ToListAsync();

        return View(comments);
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
    #region — Удаление комментария (WEB)

    /// <summary>
    /// POST: /Comments/DeleteComment/{id} — удаление комментария (веб)
    /// Автор комментария, админ или модератор могут удалить.
    /// </summary>
    [Authorize]
    [HttpPost("DeleteComment/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCommentWeb(int id)
    {
        // 1. Id текущего пользователя ДО загрузки комментария
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        // Преобразуем в int (модель Comment.UserId — int, не string!)
        if (!int.TryParse(currentUserIdStr, out int currentUserId))
        {
            TempData["ErrorMessage"] = "Неверный формат идентификатора пользователя";
            return RedirectToAction("Index", "Home");
        }

        // 2. Роль проверяем ДО загрузки (не тратим запрос зря)
        bool isAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор");

        // 3. Загружаем комментарий с проверкой прав в одном запросе
        var commentData = await _context.Comments
            .Where(c => c.Id == id)
            .Select(c => new
            {
                Comment = c,
                // Сравниваем int с int (оба int — без ToString!)
                IsOwner = c.UserId == currentUserId,
                IsAdminOrModerator = isAdminOrModerator // уже вычислено выше
            })
            .FirstOrDefaultAsync();

        if (commentData == null)
        {
            TempData["ErrorMessage"] = "Комментарий не найден";
            return RedirectToAction("Index", "Home");
        }

        // 4. Проверка прав ДО удаления
        if (!commentData.IsAdminOrModerator && !commentData.IsOwner)
        {
            TempData["ErrorMessage"] = "У вас нет прав для удаления этого комментария";
            return RedirectToAction("Details", "Articles", new { id = commentData.Comment.ArticleId });
        }

        // 5. Удаляем
        _context.Comments.Remove(commentData.Comment);
        await _context.SaveChangesAsync();

        // 6. Сообщение + редирект на статью (НЕ JSON Ok!)
        TempData["SuccessMessage"] = "Комментарий успешно удалён!";
        return RedirectToAction("Details", "Articles", new { id = commentData.Comment.ArticleId });
    }

    #endregion
}