namespace Blog.ViewModels.Comments;

public class CommentListViewModel
{
    public int Id { get; set; }
    public string Content { get; set; } = "";
    public int ArticleId { get; set; }
    public int UserId { get; set; }          // ← int, не int?
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }  // ← не nullable в модели

    public string? ArticleTitle { get; set; }
    public string? Username { get; set; }    // ← Username (проверь регистр в User.cs!)
}
