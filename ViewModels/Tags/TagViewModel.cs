namespace Blog.ViewModels.Tags
{
    public class TagViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int ArticleCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
