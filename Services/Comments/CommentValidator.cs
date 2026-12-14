using Blog.Services.Validation;
using Blog.ViewModels.Comments;
using System.Collections.Generic;

namespace Blog.Services.Comments;

public class CommentValidator : IValidator<CommentCreateViewModel>
{
    public IReadOnlyList<ValidationError> Validate(CommentCreateViewModel model)
    {
        var errors = new List<ValidationError>();
        if (model is null)
            return new List<ValidationError> { ValidationError.Of("", "Данные не получены") };

        NameRules.Validate(model.Content, 3, 1000, "Content", "Комментарий", errors);

        if (model.ArticleId <= 0)
            errors.Add(ValidationError.Of("ArticleId", "Статья не указана"));

        return errors;
    }
}