namespace Blog.ViewModels.Articles;

public class ArticlePreviewDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public UserDto? Author { get; set; }
    public List<TagDto>? ArticleTags { get; set; }
}
