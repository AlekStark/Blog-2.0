using Blog.ViewModels.Users;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Blog.Repositories;

public interface IUserFeedRepository
{
    Task<List<UserListViewModel>> GetAllUsersAsync();
}