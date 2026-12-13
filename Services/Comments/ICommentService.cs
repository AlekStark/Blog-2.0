using Blog.Models;
using Blog.Services.Validation;
using Blog.ViewModels.Comments;
using System.Threading.Tasks;

namespace Blog.Services.Comments;

public interface ICommentService
{
    // Создание комментария
    Task<Result> CreateAsync(CommentCreateViewModel model, int currentUserId);

    // Редактирование комментария
    Task<Result> EditAsync(int id, CommentEditViewModel model, int currentUserId, bool isAdminOrModerator);

    // Удаление комментария
    Task<Result<int>> DeleteAsync(int id, int currentUserId, bool isAdminOrModerator); // Result<int> = ArticleId для редиректа

    // Права на объект (одно место для Details/Edit/Delete)
    Task<bool> CanEditAsync(int commentId, int userId, bool isAdminOrModerator);
}