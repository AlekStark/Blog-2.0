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

    // GET: /Comments/Article/{articleId} - комментарии к статье
    [HttpGet("Article/{articleId}")]
    [AllowAnonymous]
    public async Task<IActionResult> Article(int articleId)
    {
        var comments = await _context.Comments
            .Where(c => c.ArticleId == articleId)
            .Include(c => c.User) // Загружаем автора комментария
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        ViewBag.ArticleId = articleId;
        return View(comments);
    }

    // POST: /Comments/Create - создание комментария
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CommentCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.ArticleId = model.ArticleId;
            return RedirectToAction("Article", new { articleId = model.ArticleId });
        }

        var comment = new Comment
        {
            Content = model.Content,
            ArticleId = model.ArticleId,
            UserId = model.UserId, // Может быть null для анонимных комментариев
            CreatedAt = DateTime.UtcNow
        };

        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Комментарий успешно добавлен!";
        return RedirectToAction("Article", new { articleId = model.ArticleId });
    }
}