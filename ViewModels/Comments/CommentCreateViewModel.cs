using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Blog.ViewModels.Comments;

public class CommentCreateViewModel
{
    [Required(ErrorMessage = "Текст комментария обязателен")]
    [StringLength(1000, MinimumLength = 3)]
    [DataType(DataType.MultilineText)]
    public string Content { get; set; } = "";

    [Required]
    public int ArticleId { get; set; }

    // Для WEB не используется — ID автора берём из токена
    [JsonIgnore]
    public int? UserId { get; set; }
}