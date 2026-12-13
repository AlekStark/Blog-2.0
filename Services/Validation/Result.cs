namespace Blog.Services.Validation;

/// <summary>
/// Результат операции без данных (успех / бизнес-ошибка). Не исключение.
/// Свойство IsSuccess (не Ok) — имя не конфликтует с фабриками Success/Fail (урок CS1913).
/// </summary>
public class Result
{
    public bool IsSuccess { get; init; }
    public string? Error { get; init; }

    public static Result Fail(string error) => new() { IsSuccess = false, Error = error };
    public static Result Success() => new() { IsSuccess = true };
}

/// <summary>
/// Результат с данными. Value есть ТОЛЬКО у Result<T> (урок CS1061: у Result Value нет).
/// </summary>
public class Result<T> : Result
{
    public T Value { get; init; }

    public static Result<T> Success(T value) => new() { IsSuccess = true, Value = value };
    public static new Result<T> Fail(string error) => new() { IsSuccess = false, Error = error };
}