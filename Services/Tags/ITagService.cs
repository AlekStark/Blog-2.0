using Blog.Models;
using Blog.ViewModels.Tags;
using System.Threading.Tasks;

namespace Blog.Services.Tags;

public interface ITagService
{
    // Создание тега
    Task<Result> CreateAsync(TagCreateViewModel model);

    // Редактирование тега
    Task<Result> EditAsync(int id, TagEditViewModel model);

    // Удаление тега (с каскадным удалением связей)
    Task<Result<int>> DeleteAsync(int id); // Result<int> = Id удалённого тега для сообщения

    // Проверка существования тега (для проверки уникальности в сервисе)
    Task<bool> ExistsByNameAsync(string name, int? excludeId = null);
}