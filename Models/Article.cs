using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Blog.Models;

public class Article
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Заголовок обязателен")]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Текст статьи обязателен")]
    [MinLength(50, ErrorMessage = "Минимум 50 символов")]
    public string Content { get; set; } = "";

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    // Внешний ключ автора
    public int AuthorId { get; set; }
    public User? Author { get; set; }
    
    // Связь с тегами (многие-ко-многим)
    public List<ArticleTag>? ArticleTags { get; set; }
}