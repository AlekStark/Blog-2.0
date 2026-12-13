using Blog.Services.Validation;
using Blog.ViewModels.Articles;

namespace Blog.Services.Articles;

public class ArticleValidator : IValidator<ArticleCreateViewModel>, IArticleEditValidator
{
    // ─── IValidator<ArticleCreateViewModel>.Validate (из интерфейса) — создание статьи ───
    public IReadOnlyList<ValidationError> Validate(ArticleCreateViewModel model)
    {
        var errors = new List<ValidationError>();
        if (model is null)
            return new List<ValidationError> { ValidationError.Of("", "Данные не получены") };

        var title = (model.Title ?? "").Trim();
        if (string.IsNullOrWhiteSpace(title))
            errors.Add(ValidationError.Of("Title", "Заголовок обязателен"));
        else if (title.Length < 3)
            errors.Add(ValidationError.Of("Title", "Заголовок — минимум 3 символа"));
        else if (title.Length > 200)
            errors.Add(ValidationError.Of("Title", "Заголовок — не длиннее 200 символов"));

        var content = (model.Content ?? "").Trim();
        if (string.IsNullOrWhiteSpace(content))
            errors.Add(ValidationError.Of("Content", "Текст статьи обязателен"));
        else if (content.Length < 50)
            errors.Add(ValidationError.Of("Content", "Текст статьи — минимум 50 символов"));

        // Поле «теги»: переданные ID не существуют в AvailableTags (БД-существование — в сервисе; тут только «передано битое»)
        if (model.SelectedTagIds is { Count: > 0 } && model.AvailableTags is { Count: > 0 })
        {
            var unknown = model.SelectedTagIds.Except(model.AvailableTags.Select(t => t.Id)).ToList();
            if (unknown.Count > 0)
                errors.Add(ValidationError.Of("SelectedTagIds", "Один или несколько выбранных тегов не существуют"));
        }

        return errors;
    }

    // ─── IValidator<ArticleCreateViewModel>.ValidateEdit (из интерфейса, добавлен по CS1061) — редактирование статьи ───
    // Сигнатура = интерфейсной дословно: (ArticleEditViewModel) → IReadOnlyList<ValidationError>.
    // Тело переиспользует те же по-полевые правила через временный ArticleCreateViewModel (дубля правил нет).
    public IReadOnlyList<ValidationError> ValidateEdit(ArticleEditViewModel model)
    {
        if (model is null)
            return new List<ValidationError> { ValidationError.Of("", "Данные не получены") };

        // Те же Title/Content/теги — не дублирую правила: прогоняю через Validate() на совместимой модели
        var temp = new ArticleCreateViewModel
        {
            Title = model.Title,
            Content = model.Content,
            SelectedTagIds = model.SelectedTagIds,
            AvailableTags = model.AvailableTags
        };
        return Validate(temp);
    }
}