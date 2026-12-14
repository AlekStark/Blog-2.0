namespace Blog.ViewModels.Comments;

public class CommentListViewModel
{
    public int Id { get; set; }
    public string Content { get; set; } = "";
    public int ArticleId { get; set; }
    public int UserId { get; set; }       
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; } 

    public string? ArticleTitle { get; set; }
    public string? Username { get; set; }  
}
