using Blog.Models;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Blog.ViewModels.Articles;

public class ArticleEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Заголовок обязателен")]
    //[StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Текст статьи обязателен")]
    //[MinLength(5)]
    public string Content { get; set; } = "";

    // === ДЛЯ WEB: выбранные ID тегов из чекбоксов формы ===
    // Имя "SelectedTagIds" = name атрибутов чекбоксов в HTML
    public List<int>? SelectedTagIds { get; set; } = new();

    // === ДЛЯ WEB: все доступные теги (заполняется контроллером, НЕ из формы) ===
    [JsonIgnore] // Не сериализуем в JSON для API
    public List<Tag>? AvailableTags { get; set; }

    // === ДЛЯ API: ID тегов через запятую (опционально, если API шлёт строкой) ===
    [JsonIgnore] // Не используется при десериализации JSON
    public string? TagNames { get; set; }
}