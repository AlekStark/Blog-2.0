using System.ComponentModel.DataAnnotations;

namespace Blog.Models;

public class Tag
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Название обязательно")]
    [StringLength(50, MinimumLength = 2)]
    public required string Name { get; set; }
    public ICollection<ArticleTag> ArticleTags { get; set; } = [];
    public DateTime CreatedAt { get; internal set; }
    public DateTime UpdatedAt { get; internal set; }
}
