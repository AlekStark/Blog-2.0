using Blog.Data;
using Blog.Models;
using Blog.Services.Logger;
using Blog.Services.Validation;
using Blog.ViewModels.Articles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Services.Articles;

public class ArticleService : IArticleService
{
    private readonly BlogContext _db;
    private readonly ILogger<ArticleService> _log;
    private readonly IUserActionLogger _audit;
    private readonly IValidator<ArticleCreateViewModel> _validator;      // Create — общий контракт (Validate)
    private readonly IArticleEditValidator _editValidator;                // ← ДОБАВЛЕНО поле: Edit — узкий контракт (ValidateEdit)

    public ArticleService(BlogContext db, ILogger<ArticleService> log, IUserActionLogger audit,
                          IValidator<ArticleCreateViewModel> validator, IArticleEditValidator editValidator)  // ← + параметр
    {
        _db = db;
        _log = log;
        _audit = audit;
        _validator = validator;
        _editValidator = editValidator;                                    // ← ДОБАВЛЕНО присвоение
    }

    // ─── Чтение списка (пока здесь; шаг 2 — репозиторий чтения) ───
    public async Task<List<Article>> GetAllAsync() =>
        await _db.Articles
            .Include(a => a.Author)
            .Include(a => a.ArticleTags).ThenInclude(at => at.Tag)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

    // ─── БИЗНЕС 3.1–3.4: создание (валидация по полям — общий валидатор) ───
    public async Task<Result> CreateAsync(ArticleCreateViewModel model, int currentUserId)
    {
        var errors = _validator.Validate(model);              // общий контракт: Validate(ArticleCreateViewModel) — есть
        if (errors.Count > 0)
            return Result.Fail(errors[0].Error);              // индивидуальный текст поля

        var tags = await LoadTagsAsync(model.SelectedTagIds);
        if (tags.Count != model.SelectedTagIds?.Distinct().Count())
            return Result.Fail("Один или несколько выбранных тегов не найдены");   // БД-правило — сервис

        var article = new Article
        {
            Title = model.Title.Trim(),
            Content = model.Content,
            AuthorId = currentUserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ArticleTags = tags.Select(t => new ArticleTag { Tag = t }).ToList()
        };

        _db.Articles.Add(article);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("СОЗДАНИЕ_СТАТЬИ", $"Статья id={article.Id} «{article.Title}»");
        return Result.Success();
    }

    // ─── БИЗНЕС 6.1–6.3: редактирование (валидация — УЗКИЙ _editValidator, не общий; право — CanEditAsync) ───
    public async Task<Result> EditAsync(int id, ArticleEditViewModel model, int currentUserId, bool isAdminOrModerator)
    {
        if (id != model.Id) return Result.Fail("ID статьи в URL и теле запроса не совпадают");

        var errors = _editValidator.ValidateEdit(model);      // ← ИСПРАВЛЕНО (CS1061:71): было _validator.ValidateEdit — нет в общем IValidator<T>; теперь IArticleEditValidator.ValidateEdit — есть в узком интерфейсе
        if (errors.Count > 0)
            return Result.Fail(errors[0].Error);              // индивидуальный текст поля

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
        await _audit.LogAsync("РЕДАКТИРОВАНИЕ_СТАТЬИ", $"Статья id={article.Id}");
        return Result.Success();
    }

    // ─── БИЗНЕС 7.1–7.3: удаление (полей валидировать нет; право/каскад/Save — сервис) ───
    public async Task<Result<int>> DeleteAsync(int id, int currentUserId, bool isAdminOrModerator)
    {
        var article = await _db.Articles
            .Include(a => a.ArticleTags)
            .Where(a => a.Id == id)
            .Select(a => new { Article = a, IsOwner = a.AuthorId == currentUserId })
            .FirstOrDefaultAsync();

        if (article is null)
            return Result<int>.Fail("Статья не найдена");

        if (!isAdminOrModerator && !article.IsOwner)
            return Result<int>.Fail("У вас нет прав для удаления этой статьи");

        int articleId = article.Article.Id;
        _db.ArticleTags.RemoveRange(article.Article.ArticleTags);
        _db.Articles.Remove(article.Article);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("УДАЛЕНИЕ_СТАТЬИ", $"Статья id={id}");

        return Result<int>.Success(articleId);
    }

    // ─── Права на объект (одно место; не трогаю) ───
    public async Task<bool> CanEditAsync(int articleId, int userId, bool isAdminOrModerator)
    {
        var isOwner = await _db.Articles.AnyAsync(a => a.Id == articleId && a.AuthorId == userId);
        return isAdminOrModerator || isOwner;
    }

    // ─── Вспомогательные (загрузка тегов — осталась; ValidateDataAsync УДАЛЁН — валидатор) ───
    private async Task<List<Tag>> LoadTagsAsync(List<int>? tagIds)
    {
        if (tagIds is null || !tagIds.Any()) return new List<Tag>();
        return await _db.Tags.Where(t => tagIds.Contains(t.Id)).ToListAsync();
    }
}