using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Comments;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Services.Comments;

public class CommentService : ICommentService
{
    private readonly BlogContext _db;
    public CommentService(BlogContext db) => _db = db;

    // Создание комментария
    public async Task<Result> CreateAsync(CommentCreateViewModel model, int currentUserId)
    {
        // Проверка существования статьи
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
        return Result.Success();
    }

    // Редактирование комментария
    public async Task<Result> EditAsync(int id, CommentEditViewModel model, int currentUserId, bool isAdminOrModerator)
    {
        var comment = await _db.Comments.FirstOrDefaultAsync(c => c.Id == id);
        if (comment is null) return Result.Fail("Комментарий не найден");

        if (!await CanEditAsync(id, currentUserId, isAdminOrModerator))
            return Result.Fail("У вас нет прав для редактирования этого комментария");

        comment.Content = model.Content.Trim();
        comment.UpdatedAt = DateTime.UtcNow;

        // Если ArticleId меняется — проверяем существование новой статьи
        if (model.ArticleId != comment.ArticleId)
        {
            if (!await _db.Articles.AnyAsync(a => a.Id == model.ArticleId))
                return Result.Fail("Новая статья не найдена");
            comment.ArticleId = model.ArticleId;
        }

        _db.Comments.Update(comment);
        await _db.SaveChangesAsync();
        return Result.Success();
    }

    // Удаление комментария
    public async Task<Result<int>> DeleteAsync(int id, int currentUserId, bool isAdminOrModerator)
    {
        var comment = await _db.Comments.FirstOrDefaultAsync(c => c.Id == id);
        if (comment is null) return Result<int>.Fail("Комментарий не найден");

        if (!await CanEditAsync(id, currentUserId, isAdminOrModerator))
            return Result<int>.Fail("У вас нет прав для удаления этого комментария");

        int articleId = comment.ArticleId;   // запомнить ДО удаления
        _db.Comments.Remove(comment);
        await _db.SaveChangesAsync();

        return Result<int>.Success(articleId);
    }

    // Права на объект
    public async Task<bool> CanEditAsync(int commentId, int userId, bool isAdminOrModerator)
    {
        var isOwner = await _db.Comments.AnyAsync(c => c.Id == commentId && c.UserId == userId);
        return isAdminOrModerator || isOwner;
    }
}