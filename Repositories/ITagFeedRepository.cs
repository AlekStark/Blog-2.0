using Blog.Models;
using Blog.ViewModels.Tags;

namespace Blog.Repositories;

public interface ITagFeedRepository
{
    Task<List<Tag>> GetAllTagsAsync();    // AllTags (GET) — список
    Task<List<TagViewModel>> GetAllTagsForListAsync();
    Task<TagViewModel?> GetByIdAsync(int id);        // если понадобится — по id (для карточки)
}