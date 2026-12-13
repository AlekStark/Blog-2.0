using System.Collections.Generic;

namespace Blog.Services.Validation;

/// <summary>Правило имени (Name/Username/Role): одно место текстов и границ, без дублей по валидаторам.</summary>
public static class NameRules
{
    public static void Validate(string? value, int min, int max, string field, string what, List<ValidationError> errors)
    {
        var v = (value ?? "").Trim();
        if (string.IsNullOrWhiteSpace(v)) { errors.Add(ValidationError.Of(field, $"{what} обязательно")); return; }
        if (v.Length < min) { errors.Add(ValidationError.Of(field, $"{what} — минимум {min} символа(ов)")); return; }
        if (v.Length > max) { errors.Add(ValidationError.Of(field, $"{what} — не длиннее {max} символов")); }
    }
}