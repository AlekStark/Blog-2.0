using System.ComponentModel.DataAnnotations;

namespace Blog.ViewModels.Comments;

public class CommentEditViewModel
{
    public int Id { get; set; }

    [Required]
    public required string Content { get; set; }

    [Required]
    public int ArticleId { get; set; }

    public int? UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
