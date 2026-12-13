using Blog.Services.Validation;          // IValidator<RoleCreateViewModel>, ValidationError, NameRules (CS0246 нет)
using Blog.ViewModels.Roles;             // RoleCreateViewModel
using System.Collections.Generic;

namespace Blog.Services.Roles;

public class RoleValidator : IValidator<RoleCreateViewModel>
{
    public IReadOnlyList<ValidationError> Validate(RoleCreateViewModel model)
    {
        var errors = new List<ValidationError>();
        if (model is null)
            return new List<ValidationError> { ValidationError.Of("", "Данные не получены") };

        // Имя 2..50 — одно место текстов/границ (NameRules); дубля в RoleEditValidator нет (оба зовут хелпер)
        // пусто → «Название роли обязательно»; <2 → «... — минимум 2 символа»; >50 → «... — не длиннее 50 символов»
        NameRules.Validate(model.Name, 2, 50, "Name", "Название роли", errors);

        if (model.Description is not null) NameRules.Validate(model.Description, 0, 300, "Description", "Описание роли", errors);
        return errors;
    }
}