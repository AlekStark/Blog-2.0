using Blog.Data;
using Blog.ViewModels.Comments;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Repositories;

public class CommentFeedRepository : ICommentFeedRepository
{
    private readonly BlogContext _db;
    public CommentFeedRepository(BlogContext db) => _db = db;

    public async Task<List<CommentListViewModel>> GetAllCommentsAsync()
        => await _db.Comments
            .Include(c => c.Article)
            .Include(c => c.User)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CommentListViewModel
            {
                Id = c.Id,
                Content = c.Content,
                ArticleId = c.ArticleId,
                UserId = (int)c.UserId,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                ArticleTitle = c.Article != null ? c.Article.Title : null,
                Username = c.User != null ? c.User.Username : null
            })
            .ToListAsync();
}