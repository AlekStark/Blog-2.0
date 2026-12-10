// Repositories/IArticleFeedRepository.cs
using Blog.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Blog.Repositories;

public interface IArticleFeedRepository
{
    Task<List<Article>> GetAllArticlesAsync();
}