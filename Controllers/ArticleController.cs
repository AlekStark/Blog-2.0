using Blog.Data;
using Blog.Filters;
using Blog.Models;
using Blog.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;

namespace Blog.Controllers
{
    //[Route("api/[controller]")]
    public class ArticlesController : ControllerBase
    {
        private readonly BlogContext _context;
        public ArticlesController(BlogContext context)
        {
            _context = context;
        }

        /// <summary>
        /// POST: api/Article — создание статьи
        /// </summary>
        [Authorize(Policy = "UserOrModerator")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ArticleCreateViewModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { message = "Некорректные данные" });

            // Получаем id текущего пользователя из токена ДО обращения к БД
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            // Проверяем существование указанного автора
            var author = await _context.Users.FindAsync(model.AuthorId);
            if (author == null)
            {
                ModelState.AddModelError("AuthorId", "Автор не найден");
                return BadRequest(ModelState);
            }

            // Проверка прав ДО выполнения остальных операций
            bool isAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор");
            bool isOwner = author.Id.ToString() == currentUserId;

            if (!isAdminOrModerator && !isOwner)
                return Forbid(); // Доступ запрещён - запрос к тегам не выполняется!

            // Обработка тегов только если права есть
            List<Tag> tags = new List<Tag>();
            if (model.TagIds != null && model.TagIds.Any())
            {
                tags = await _context.Tags
                    .Where(t => model.TagIds.Contains(t.Id))
                    .ToListAsync();

                if (tags.Count != model.TagIds.Distinct().Count())
                {
                    ModelState.AddModelError("TagIds", "Один или несколько тегов не найдены");
                    return BadRequest(ModelState);
                }
            }

            var article = new Article
            {
                Title = model.Title,
                Content = model.Content,
                AuthorId = model.AuthorId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                ArticleTags = tags.Select(t => new ArticleTag { Tag = t }).ToList()
            };

            _context.Articles.Add(article);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Статья успешно создана", articleId = article.Id });
        }

        /// <summary>
        /// PUT: api/Article/{id} — редактирование статьи
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> Edit(int id, [FromBody] ArticleEditViewModel model)
        {
            if (id != model.Id)
                return BadRequest(new { message = "ID статьи в URL и теле запроса не совпадают" });

            if (!ModelState.IsValid)
                return BadRequest(new { message = "Некорректные данные" });

            // Получаем id текущего пользователя ДО загрузки статьи
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            // Проверка существования статьи и прав доступа в одном запросе
            var article = await _context.Articles
                .Where(a => a.Id == id)
                .Select(a => new
                {
                    Article = a,
                    IsOwner = a.AuthorId.ToString() == currentUserId,
                    IsAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор")
                })
                .FirstOrDefaultAsync();

            if (article == null)
                return NotFound(new { message = "Статья не найдена" });

            // Проверка прав ДО обновления
            if (!article.IsAdminOrModerator && !article.IsOwner)
                return Forbid();

            // Теперь безопасно обновляем
            article.Article.Title = model.Title;
            article.Article.Content = model.Content;
            article.Article.UpdatedAt = DateTime.UtcNow;

            _context.Articles.Update(article.Article);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Статья успешно обновлена", articleId = article.Article.Id });
        }

        /// <summary>
        /// DELETE: api/Article/{id} — удаление статьи
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            // Получаем id текущего пользователя ДО загрузки статьи
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            // Проверка существования статьи и прав доступа в одном запросе
            var article = await _context.Articles
                .Where(a => a.Id == id)
                .Select(a => new
                {
                    Article = a,
                    IsOwner = a.AuthorId.ToString() == currentUserId,
                    IsAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор")
                })
                .FirstOrDefaultAsync();

            if (article == null)
                return NotFound(new { message = "Статья не найдена" });

            if (!article.IsAdminOrModerator && !article.IsOwner)
                return Forbid();

            _context.Articles.Remove(article.Article);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Статья успешно удалена", articleId = id });
        }

        /// <summary>
        /// GET: api/Article — все статьи (доступно всем)
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var articles = await _context.Articles
                .Include(a => a.Author)
                .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
                .Select(a => new
                {
                    a.Id,
                    a.Title,
                    a.Content,
                    Author = a.Author != null ? new
                    {
                        Id = a.Author.Id,
                        Username = a.Author.Username,
                        Email = a.Author.Email
                    } : null,
                    Tags = a.ArticleTags.Select(at => new
                    {
                        at.Tag.Id,
                        at.Tag.Name
                    }).ToList(),
                    a.CreatedAt,
                    a.UpdatedAt
                })
                .ToListAsync();

            return Ok(articles);
        }

        /// <summary>
        /// GET: api/Article/author/{authorId} — статьи конкретного автора
        /// Доступно всем (публичный просмотр)
        /// </summary>
        [HttpGet("author/{authorId}")]
        public async Task<IActionResult> GetByAuthor(int authorId)
        {
            // Проверяем существование автора ДО загрузки статей
            var authorExists = await _context.Users.AnyAsync(u => u.Id == authorId);
            if (!authorExists)
                return NotFound(new { message = "Автор не найден" });

            var articles = await _context.Articles
                .Where(a => a.AuthorId == authorId)
                .Include(a => a.Author)
                .Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
                .Select(a => new
                {
                    a.Id,
                    a.Title,
                    a.Content,
                    Author = a.Author != null ? new
                    {
                        a.Author.Id,
                        a.Author.Username,
                        a.Author.Email
                    } : null,
                    Tags = a.ArticleTags.Select(at => new
                    {
                        at.Tag.Id,
                        at.Tag.Name
                    }).ToList(),
                    a.CreatedAt,
                    a.UpdatedAt
                })
                .ToListAsync();

            return Ok(articles);
        }
    }
}