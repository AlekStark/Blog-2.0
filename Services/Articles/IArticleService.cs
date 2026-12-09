using Blog.Models;
using Blog.ViewModels.Articles;

namespace Blog.Services.Articles;

public interface IArticleService
{
    // Чтение списка — НЕ бизнес-правило; шаг 2 (репозиторий чтения), не выносим сейчас
    Task<List<Article>> GetAllAsync();

    // Создание статьи — бизнес-правила (валидация данных, автор=текущий юзер, теги существуют, сборка связей, UTC, Save)
    Task<Result> CreateAsync(ArticleCreateViewModel model, int currentUserId);

    // Редактирование — бизнес-правила (права, Trim/UpdatedAt=UtcNow, теги RemoveRange+Add Distinct, Update+Save)
    Task<Result> EditAsync(int id, ArticleEditViewModel model, int currentUserId, bool isAdminOrModerator);

    // Удаление — бизнес-правила (права, каскад связей, Save)
    Task<Result<int>> DeleteAsync(int id, int currentUserId, bool isAdminOrModerator); // Result<int> = ArticleId для редиректа

    // Права на объект — одно место для Details/EditGET/EditPOST/Delete (4 копии в контроллере → сюда)
    Task<bool> CanEditAsync(int articleId, int userId, bool isAdminOrModerator);
}