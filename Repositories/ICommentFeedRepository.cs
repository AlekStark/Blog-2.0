using Blog.ViewModels.Comments;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Blog.Repositories;

public interface ICommentFeedRepository
{
    Task<List<CommentListViewModel>> GetAllCommentsAsync();
}