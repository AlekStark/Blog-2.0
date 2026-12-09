using Blog.Data;
using Blog.Services.Comments;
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
    private readonly ICommentService _service;

    public CommentsController(BlogContext context, ICommentService service)
    {
        _context = context;
        _service = service;
    }

    #region — Создание комментария (WEB)

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateComment(CommentCreateViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            return View(model);
        }

        var result = await _service.CreateAsync(model, uid);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError("", result.Error!);
            return View(model);
        }

        TempData["SuccessMessage"] = "Комментарий добавлен!";
        return RedirectToAction("Details", "Articles", new { id = model.ArticleId });
    }

    #endregion

    #region — WEB редактирование комментария

    [Authorize]
    [HttpGet("EditComment/{id}")]
    public async Task<IActionResult> EditCommentWeb(int id)
    {
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid))
        {
            TempData["ErrorMessage"] = "Неверный формат идентификатора пользователя";
            return RedirectToAction("Index", "Home");
        }
        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");

        var comment = await _context.Comments
            .Include(c => c.Article)
            .Where(c => c.Id == id)
            .Select(c => new { Comment = c, IsOwner = c.UserId == uid })
            .FirstOrDefaultAsync();

        if (comment is null)
        {
            TempData["ErrorMessage"] = "Комментарий не найден";
            return RedirectToAction("Index", "Home");
        }

        if (!isAdminOrMod && !comment.IsOwner)
        {
            TempData["ErrorMessage"] = "У вас нет прав для редактирования этого комментария";
            return RedirectToAction("Details", "Articles", new { id = comment.Comment.ArticleId });
        }

        var vm = new CommentEditViewModel
        {
            Id = comment.Comment.Id,
            Content = comment.Comment.Content,
            ArticleId = comment.Comment.ArticleId
        };
        ViewBag.ArticleTitle = comment.Comment.Article?.Title ?? "Статья";
        return View("EditComment", vm);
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

        if (!ModelState.IsValid) return View(model);

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid))
        {
            ModelState.AddModelError("", "Неверный формат идентификатора пользователя");
            return View(model);
        }
        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");

        var result = await _service.EditAsync(id, model, uid, isAdminOrMod);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError("", result.Error!);
            return View(model);
        }

        TempData["SuccessMessage"] = "Комментарий успешно обновлён!";
        return RedirectToAction("Details", "Articles", new { id = model.ArticleId });
    }

    #endregion

    #region — Удаление комментария (WEB)

    [Authorize]
    [HttpPost("DeleteComment/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCommentWeb(int id)
    {
        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uidStr)) return Unauthorized();
        if (!int.TryParse(uidStr, out int uid))
        {
            TempData["ErrorMessage"] = "Неверный формат идентификатора пользователя";
            return RedirectToAction("Index", "Home");
        }
        bool isAdminOrMod = User.IsInRole("Администратор") || User.IsInRole("Модератор");

        var result = await _service.DeleteAsync(id, uid, isAdminOrMod);
        if (!result.IsSuccess)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction("Details", "Articles", new { id = 0 }); // fallback
        }

        TempData["SuccessMessage"] = "Комментарий успешно удалён!";
        return RedirectToAction("Details", "Articles", new { id = result.Value });
    }

    #endregion

    #region — Все комментарии (WEB)

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> AllComments()
    {
        var comments = await _context.Comments
            .Include(c => c.Article)
            .Include(c => c.User)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CommentListViewModel
            {
                Id = c.Id,
                Content = c.Content,
                ArticleId = c.ArticleId,
                UserId = (int)c.UserId,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                ArticleTitle = c.Article != null ? c.Article.Title : null,
                Username = c.User != null ? c.User.Username : null
            })
            .ToListAsync();

        return View(comments);
    }

    #endregion

    #region — Комментарий по Id (API)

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

        if (comment is null)
            return NotFound(new { message = "Комментарий не найден" });

        return Ok(comment);
    }

    #endregion

    #region — Удаление комментария (API)

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteComment(int id)
    {
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized(new { message = "Требуется аутентификация" });

        var commentData = await _context.Comments
            .Where(c => c.Id == id)
            .Select(c => new
            {
                Comment = c,
                IsOwner = c.UserId.ToString() == currentUserIdStr,
                IsAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор")
            })
            .FirstOrDefaultAsync();

        if (commentData is null)
            return NotFound(new { message = "Комментарий не найден" });

        if (!commentData.IsAdminOrModerator && !commentData.IsOwner)
            return Forbid();

        _context.Comments.Remove(commentData.Comment);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Комментарий успешно удалён", commentId = id });
    }

    #endregion
}