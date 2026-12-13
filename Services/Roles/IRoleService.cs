using Blog.Models;
using Blog.Services.Validation;
using Blog.ViewModels.Roles;
using System.Threading.Tasks;

namespace Blog.Services.Roles;

public interface IRoleService
{
    // Создание роли
    Task<Result> CreateAsync(RoleCreateViewModel model);

    // Редактирование роли
    Task<Result> EditAsync(int id, RoleCreateViewModel model);

    // Удаление роли
    Task<Result<int>> DeleteAsync(int id);

    // Проверка существования роли по имени (для уникальности)
    Task<bool> ExistsByNameAsync(string name, int? excludeId = null);
}