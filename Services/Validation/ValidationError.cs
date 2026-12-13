// Services/Validation/ValidationError.cs
namespace Blog.Services.Validation;

/// <summary>Одна ошибка валидации конкретного поля.</summary>
public class ValidationError
{
    public string Field { get; init; } = "";
    public string Error { get; init; } = "";
    public static ValidationError Of(string field, string error) => new() { Field = field, Error = error };
}

