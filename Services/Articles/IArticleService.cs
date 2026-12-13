using Blog.Models;
using Blog.Services.Validation;
using Blog.ViewModels.Articles;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Blog.Services.Articles;

public interface IArticleService
{
    Task<List<Article>> GetAllAsync();                                        // чтение (шаг 2 — репозиторий отдельно)

    Task<Result> CreateAsync(ArticleCreateViewModel model, int currentUserId); // валидация по полям — _validator (общий IValidator<ArticleCreateViewModel>)

    Task<Result> EditAsync(int id, ArticleEditViewModel model, int currentUserId, bool isAdminOrModerator); // валидация через _editValidator (IArticleEditValidator), право — CanEditAsync

    Task<Result<int>> DeleteAsync(int id, int currentUserId, bool isAdminOrModerator); // полей валидировать нечего (id+права)

    Task<bool> CanEditAsync(int articleId, int userId, bool isAdminOrModerator); // право — одно место (контроллер Details/Edit GET вызывают)
}