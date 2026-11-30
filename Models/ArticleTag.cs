using System.ComponentModel.DataAnnotations.Schema;

namespace Blog.Models;

public class ArticleTag
{
    public int ArticleId { get; set; }
    public Article? Article { get; set; }

    public int TagId { get; set; }
    public Tag? Tag { get; set; }
}