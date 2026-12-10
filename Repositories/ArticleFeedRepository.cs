using Blog.Data;
using Blog.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Repositories;

public class ArticleFeedRepository : IArticleFeedRepository
{
    private readonly BlogContext _db;
    public ArticleFeedRepository(BlogContext db) => _db = db;

    public async Task<List<Article>> GetAllArticlesAsync() =>
             await _db.Articles
            .Include(a => a.Author)
            .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
}