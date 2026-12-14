using System.Collections.Generic;

namespace Blog.Services.Validation;

public interface IValidator<T>
{
    IReadOnlyList<ValidationError> Validate(T model);
}