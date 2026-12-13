using Blog.Services.Validation;
using Blog.ViewModels.Tags;
using System.Threading.Tasks;

namespace Blog.Services.Tags;

public interface ITagService
{
    Task<Result> CreateAsync(TagCreateViewModel model); 
    Task<Result> EditAsync(int id, TagCreateViewModel model); 
    Task<Result<int>> DeleteAsync(int id);
    Task<bool> ExistsByNameAsync(string name, int? excludeId = null);
}