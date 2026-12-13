using Blog.Services.Validation;
using Blog.ViewModels.Tags;
using System.Collections.Generic;

namespace Blog.Services.Tags;

public class TagEditValidator : IValidator<TagEditViewModel>
{
    public IReadOnlyList<ValidationError> Validate(TagEditViewModel model)
    {
        var errors = new List<ValidationError>();
        if (model is null)
            return new List<ValidationError> { ValidationError.Of("", "Данные не получены") };

        NameRules.Validate(model.Name, 2, 50, "Name", "Название тега", errors);   // тот же текст, без дубля (1 хелпер)

        return errors;
    }
}