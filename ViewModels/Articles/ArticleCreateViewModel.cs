using Blog.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Blog.ViewModels.Articles;

public class ArticleCreateViewModel
{
    [Required(ErrorMessage = "Заголовок обязателен")]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Текст статьи обязателен")]
    [MinLength(50)]
    public string Content { get; set; } = "";

    // === ДЛЯ API: обязателен из тела запроса ===
    [Required(ErrorMessage = "Id автора обязателен")]
    [Display(Name = "Id автора")]
    public int AuthorId { get; set; }

    // === ДЛЯ WEB: выбранные ID тегов (чекбоксы) ===
    public List<int>? SelectedTagIds { get; set; } = new();

    // === ДЛЯ WEB: все доступные теги (заполняется контроллером, НЕ из формы) ===
    [JsonIgnore]
    public List<Tag>? AvailableTags { get; set; }
}