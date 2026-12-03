using Blog.Models;
using System.ComponentModel.DataAnnotations;

namespace Blog.ViewModels.Articles;

public class ArticleEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Заголовок обязателен")]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Текст статьи обязателен")]
    [MinLength(50)]
    public string Content { get; set; } = "";

    // Теги через запятую (для отображения в форме)
    public string? TagNames { get; set; }

    // Все доступные теги для выпадающего списка
    public List<Tag>? AllTags { get; set; }
}