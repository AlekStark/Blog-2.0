using Blog.Data;
using Blog.Models;
using Blog.Services.Logger;
using Blog.Services.Validation;
using Blog.ViewModels.Comments;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Services.Comments;

public class CommentService : ICommentService
{
    private readonly BlogContext _db;
    private readonly IUserActionLogger _audit;

    public CommentService(BlogContext db, IUserActionLogger audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<Result> CreateAsync(CommentCreateViewModel model, int currentUserId)
    {
        if (!await _db.Articles.AnyAsync(a => a.Id == model.ArticleId))
            return Result.Fail("Статья не найдена");

        var comment = new Comment
        {
            Content = model.Content.Trim(),
            ArticleId = model.ArticleId,
            UserId = currentUserId,
            CreatedAt = DateTime.UtcNow
        };

        _db.Comments.Add(comment);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("СОЗДАНИЕ_КОММЕНТАРИЯ", $"Комментарий id={comment.Id} к статье {model.ArticleId}");
        return Result.Success();
    }

    public async Task<Result> EditAsync(int id, CommentEditViewModel model, int currentUserId, bool isAdminOrModerator)
    {
        var comment = await _db.Comments.FirstOrDefaultAsync(c => c.Id == id);
        if (comment is null)
            return Result.Fail("Комментарий не найден");

        if (!await CanEditAsync(id, currentUserId, isAdminOrModerator))
            return Result.Fail("У вас нет прав для редактирования этого комментария");

        comment.Content = model.Content.Trim();
        comment.UpdatedAt = DateTime.UtcNow;

        if (model.ArticleId != comment.ArticleId)
        {
            if (!await _db.Articles.AnyAsync(a => a.Id == model.ArticleId))
                return Result.Fail("Новая статья не найдена");
            comment.ArticleId = model.ArticleId;
        }

        _db.Comments.Update(comment);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("РЕДАКТИРОВАНИЕ_КОММЕНТАРИЯ", $"Комментарий id={id} → статья {comment.ArticleId}");
        return Result.Success();
    }

    public async Task<Result<int>> DeleteAsync(int id, int currentUserId, bool isAdminOrModerator)
    {
        var comment = await _db.Comments.FirstOrDefaultAsync(c => c.Id == id);
        if (comment is null)
            return Result<int>.Fail("Комментарий не найден");

        if (!await CanEditAsync(id, currentUserId, isAdminOrModerator))
            return Result<int>.Fail("У вас нет прав для удаления этого комментария");

        int articleId = comment.ArticleId;
        _db.Comments.Remove(comment);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("УДАЛЕНИЕ_КОММЕНТАРИЯ", $"Комментарий id={id} (статья {articleId})");
        return Result<int>.Success(articleId);
    }

    public async Task<bool> CanEditAsync(int commentId, int userId, bool isAdminOrModerator)
    {
        var isOwner = await _db.Comments.AnyAsync(c => c.Id == commentId && c.UserId == userId);
        return isAdminOrModerator || isOwner;
    }
}