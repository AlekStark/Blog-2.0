using Blog.Data;
using Blog.ViewModels.Roles;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Repositories;

public class RoleFeedRepository : IRoleFeedRepository
{
    private readonly BlogContext _db;
    public RoleFeedRepository(BlogContext db) => _db = db;

    public async Task<List<RoleListViewModel>> GetAllRolesAsync()
        => await _db.Roles
            .OrderBy(r => r.Name)
            .Select(r => new RoleListViewModel
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                UserCount = r.UserRoles.Count
            })
            .ToListAsync();
}