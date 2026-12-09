using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Articles;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Services.Articles;

public class ArticleService : IArticleService
{
    private readonly BlogContext _db;
    public ArticleService(BlogContext db) => _db = db;

    // ─── Чтение списка (пока здесь; шаг 2 — репозиторий чтения) ───
    public async Task<List<Article>> GetAllAsync() =>
        await _db.Articles
            .Include(a => a.Author)
            .Include(a => a.ArticleTags).ThenInclude(at => at.Tag)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

    // ─── БИЗНЕС 3.1–3.4: создание статьи ───
    public async Task<Result> CreateAsync(ArticleCreateViewModel model, int currentUserId)
    {
        if (!await ValidateDataAsync(model))
            return Result.Fail("Валидация данных не пройдена");

        var tags = await LoadTagsAsync(model.SelectedTagIds);
        if (tags.Count != model.SelectedTagIds?.Distinct().Count())
            return Result.Fail("Один или несколько выбранных тегов не найдены");

        var article = new Article
        {
            Title = model.Title.Trim(),
            Content = model.Content,
            AuthorId = currentUserId,                 // правило: автор всегда текущий юзер
            CreatedAt = DateTime.UtcNow,              // UTC (шаг 1)
            UpdatedAt = DateTime.UtcNow,
            ArticleTags = tags.Select(t => new ArticleTag { Tag = t }).ToList()
        };

        _db.Articles.Add(article);
        await _db.SaveChangesAsync();
        return Result.Success();
    }

    // ─── БИЗНЕС 6.1–6.3: редактирование статьи ───
    public async Task<Result> EditAsync(int id, ArticleEditViewModel model, int currentUserId, bool isAdminOrModerator)
    {
        if (id != model.Id) return Result.Fail("ID статьи в URL и теле запроса не совпадают");

        var article = await _db.Articles
            .Include(a => a.ArticleTags)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (article is null) return Result.Fail("Статья не найдена");

        if (!await CanEditAsync(id, currentUserId, isAdminOrModerator))
            return Result.Fail("У вас нет прав для редактирования этой статьи");

        article.Title = model.Title.Trim();
        article.Content = model.Content;
        article.UpdatedAt = DateTime.UtcNow;

        if (model.SelectedTagIds is { Count: > 0 })
        {
            _db.ArticleTags.RemoveRange(article.ArticleTags);
            foreach (var tagId in model.SelectedTagIds.Distinct())
            {
                article.ArticleTags.Add(new ArticleTag { TagId = tagId, ArticleId = article.Id });
            }
        }
        else
        {
            _db.ArticleTags.RemoveRange(article.ArticleTags);
        }

        _db.Articles.Update(article);
        await _db.SaveChangesAsync();
        return Result.Success();
    }

    // ─── БИЗНЕС 7.1–7.3: удаление статьи ───
    public async Task<Result<int>> DeleteAsync(int id, int currentUserId, bool isAdminOrModerator)
    {
        var article = await _db.Articles
            .Where(a => a.Id == id)
            .Select(a => new { Article = a, IsOwner = a.AuthorId == currentUserId })
            .FirstOrDefaultAsync();

        if (article is null)
            return Result<int>.Fail("Статья не найдена");

        if (!isAdminOrModerator && !article.IsOwner)
            return Result<int>.Fail("У вас нет прав для удаления этой статьи");

        int articleId = article.Article.Id;   // запомнить ДО удаления (для редиректа)
        _db.ArticleTags.RemoveRange(article.Article.ArticleTags);
        _db.Articles.Remove(article.Article);
        await _db.SaveChangesAsync();

        return Result<int>.Success(articleId);
    }

    // ─── Права на объект (одно место для Details/EditGET/EditPOST/Delete) ───
    public async Task<bool> CanEditAsync(int articleId, int userId, bool isAdminOrModerator)
    {
        var isOwner = await _db.Articles.AnyAsync(a => a.Id == articleId && a.AuthorId == userId);
        return isAdminOrModerator || isOwner;
    }

    // ─── Вспомогательные методы (валидация данных + загрузка тегов) ───
    private async Task<bool> ValidateDataAsync(ArticleCreateViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Title) || model.Title.Trim().Length < 3 || model.Title.Trim().Length > 200)
            return false;
        if (string.IsNullOrWhiteSpace(model.Content) || model.Content.Trim().Length < 50)
            return false;
        return true;
    }

    private async Task<List<Tag>> LoadTagsAsync(List<int>? tagIds)
    {
        if (tagIds is null || !tagIds.Any()) return new List<Tag>();
        return await _db.Tags.Where(t => tagIds.Contains(t.Id)).ToListAsync();
    }
}