using Blog.Services.Validation;
using Blog.ViewModels.Users;
using System.Collections.Generic;

namespace Blog.Services.Users;

public class UserValidator : IValidator<EditUserViewModel>
{
    public IReadOnlyList<ValidationError> Validate(EditUserViewModel model)
    {
        var errors = new List<ValidationError>();
        if (model is null)
            return new List<ValidationError> { ValidationError.Of("", "Данные не получены") };

        var username = (model.Username ?? "").Trim();
        if (string.IsNullOrWhiteSpace(username))
            errors.Add(ValidationError.Of("Username", "Имя пользователя обязательно"));
        else if (username.Length < 3)
            errors.Add(ValidationError.Of("Username", "Имя пользователя — минимум 3 символа"));
        else if (username.Length > 50)
            errors.Add(ValidationError.Of("Username", "Имя пользователя — не длиннее 50 символов"));

        var email = (model.Email ?? "").Trim();
        if (string.IsNullOrWhiteSpace(email))
            errors.Add(ValidationError.Of("Email", "Email обязателен"));
        else if (!email.Contains('@'))
            errors.Add(ValidationError.Of("Email", "Некорректный email"));

        // Пароль — только если передан (при создании «не пуст», при редактировании null = «не меняем» — не ошибка поля)
        if (model.Password is not null && model.Password.Length < 6)
            errors.Add(ValidationError.Of("Password", "Пароль — минимум 6 символов"));

        if (model.Role is not null && model.Role.Trim().Length > 50)
            errors.Add(ValidationError.Of("Role", "Название роли — не длиннее 50 символов"));

        return errors;
    }
}