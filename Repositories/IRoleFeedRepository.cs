using Blog.ViewModels.Roles;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Blog.Repositories;

public interface IRoleFeedRepository
{
    Task<List<RoleListViewModel>> GetAllRolesAsync();
}