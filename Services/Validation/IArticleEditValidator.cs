using Blog.ViewModels.Articles;
using System.Collections.Generic;

namespace Blog.Services.Validation;

/// <summary>Только редактирование статьи: ArticleEditViewModel. Отдельный контракт (не общий IValidator<T>) — не обязывает остальные валидаторы.</summary>
public interface IArticleEditValidator
{
    IReadOnlyList<ValidationError> ValidateEdit(ArticleEditViewModel model);
}