using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Tags;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Repositories;

public class TagFeedRepository : ITagFeedRepository
{
    private readonly BlogContext _db;
    public TagFeedRepository(BlogContext db) => _db = db;

    public async Task<List<Tag>> GetAllTagsAsync()
        => await _db.Tags.OrderBy(t => t.Name).ToListAsync();   // List<Tag>, как ждёт форма

    public async Task<List<TagViewModel>> GetAllTagsForListAsync()
        => await _db.Tags.OrderBy(t => t.Name)
            .Select(t => new TagViewModel { Id = t.Id, Name = t.Name, ArticleCount = t.ArticleTags.Count })
            .ToListAsync();

    public async Task<TagViewModel?> GetByIdAsync(int id)
        => await _db.Tags
            .Where(t => t.Id == id)
            .Select(t => new TagViewModel { Id = t.Id, Name = t.Name, ArticleCount = t.ArticleTags.Count })
            .FirstOrDefaultAsync();
}