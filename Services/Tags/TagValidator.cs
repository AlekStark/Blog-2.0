using Blog.Services.Validation;          
using Blog.ViewModels.Tags;              

namespace Blog.Services.Tags;

public class TagValidator : IValidator<TagCreateViewModel>
{
    public IReadOnlyList<ValidationError> Validate(TagCreateViewModel model)
    {
        var errors = new List<ValidationError>();
        if (model is null)
            return new List<ValidationError> { ValidationError.Of("", "Данные не получены") };

        NameRules.Validate(model.Name, 2, 50, "Name", "Название тега", errors);

        return errors;
    }
}