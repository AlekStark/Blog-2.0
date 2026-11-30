using Blog.Models;
using Blog.ViewModels;

namespace Blog.UserManager
{
    public interface IUserService
    {
        Task<User> Authenticate(string username, string password);
        Task<User> Register(RegisterViewModel model);
        Task<bool> IsInRole(int userId, string roleName);
    }
}
