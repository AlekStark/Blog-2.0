using System.Collections.Generic;

namespace Blog.Services.Validation;

/// <summary>Общий контракт по-полевой валидации: 1 метод Validate(T). Не содержит ValidateEdit (см. IArticleEditValidator — статья-специфика).</summary>
public interface IValidator<T>
{
    /// <returns>пусто = валидно; непусто — индивидуальные тексты полей (errors[0].Error — сервису/форме).</returns>
    IReadOnlyList<ValidationError> Validate(T model);
}