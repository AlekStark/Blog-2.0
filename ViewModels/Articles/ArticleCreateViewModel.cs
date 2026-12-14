using Blog.Models;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Blog.ViewModels.Articles;

public class ArticleCreateViewModel
{
    [Required(ErrorMessage = "Заголовок обязателен")]
    //[StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Текст статьи обязателен")]
    //[MinLength(5)]
    public string Content { get; set; } = "";

    [Required(ErrorMessage = "Id автора обязателен")]
    [Display(Name = "Id автора")]
    public int AuthorId { get; set; }

    public List<int>? SelectedTagIds { get; set; } = new();

    [JsonIgnore]
    public List<Tag>? AvailableTags { get; set; }
}