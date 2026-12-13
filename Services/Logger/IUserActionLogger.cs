namespace Blog.Services.Logger;

/// <summary>Логирование действий пользователя (Audit).</summary>
public interface IUserActionLogger
{
    /// <summary>Вход/выход/регистрация, создание/редактирование/удаление статьи/тега/комментария/пользователя/роли.</summary>
    Task LogAsync(string action, string? details = null, string? username = null);
}