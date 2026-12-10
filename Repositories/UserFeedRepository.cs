using Blog.Data;
using Blog.ViewModels.Users;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Repositories;

public class UserFeedRepository : IUserFeedRepository
{
    private readonly BlogContext _db;
    public UserFeedRepository(BlogContext db) => _db = db;

    public async Task<List<UserListViewModel>> GetAllUsersAsync()
        => await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .OrderBy(u => u.Username)
            .Select(u => new UserListViewModel
            {
                Id = u.Id,
                Username = u.Username,
                Email = u.Email,
                CreatedAt = u.CreatedAt,
                UpdatedAt = u.UpdatedAt,
                Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
            })
            .ToListAsync();
}