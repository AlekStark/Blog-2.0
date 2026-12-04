using Blog.Data;
using Blog.Filters;
using Blog.Models;
using Blog.ViewModels;
using Blog.ViewModels.Comments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Blog.Controllers
{
    [Route("api/[controller]")]
    public class CommentAPIController : ControllerBase
    {
        private readonly BlogContext _context;
        public CommentAPIController(BlogContext context)
        {
            _context = context;
        }

        /// <summary>
        /// POST: api/Comment — создание комментария (только пользователь, модератор или админ)
        /// </summary>
        [Authorize(Policy = "UserOrМодератор")]
        [HttpPost]
        public async Task<IActionResult> CreateComment(CommentCreateViewModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { message = "Некорректные данные" });

            // Получаем id текущего пользователя ДО обращения к БД
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            // Проверяем существование статьи
            var article = await _context.Articles.FindAsync(model.ArticleId);
            if (article == null)
            {
                ModelState.AddModelError("ArticleId", "Статья не найдена");
                return BadRequest(ModelState);
            }

            // Определяем автора комментария
            int finalAuthorId;
            bool isAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор");

            if (model.UserId.HasValue)
            {
                // Пользователь пытается создать комментарий от имени другого
                if (!isAdminOrModerator)
                    return Forbid(); // Обычный пользователь не может комментировать за другого!

                // Проверяем существование указанного автора
                var user = await _context.Users.FindAsync(model.UserId.Value);
                if (user == null)
                {
                    ModelState.AddModelError("UserId", "Автор не найден");
                    return BadRequest(ModelState);
                }
                finalAuthorId = user.Id;
            }
            else
            {
                // Используем текущего пользователя как автора
                finalAuthorId = int.Parse(currentUserId);
            }

            var comment = new Comment
            {
                Content = model.Content,
                ArticleId = model.ArticleId,
                UserId = finalAuthorId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Comments.Add(comment);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Комментарий успешно создан", commentId = comment.Id });
        }

        /// <summary>
        /// PUT: api/Comment/{id} — редактирование (автор, модератор или админ)
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> EditComment(int id, [FromBody] CommentEditViewModel model)
        {
            if (id != model.Id)
                return BadRequest(new { message = "ID комментария в URL и теле запроса не совпадают" });

            if (!ModelState.IsValid)
                return BadRequest(new { message = "Некорректные данные" });

            // Получаем id текущего пользователя ДО загрузки комментария
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            // Загружаем комментарий с проверкой прав в одном запросе через проекцию
            var commentData = await _context.Comments
                .Where(c => c.Id == id)
                .Select(c => new
                {
                    Comment = c,
                    IsOwner = c.UserId.ToString() == currentUserId,
                    IsAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор")
                })
                .FirstOrDefaultAsync();

            if (commentData == null)
                return NotFound(new { message = "Комментарий не найден" });

            // Проверка прав ДО обновления
            if (!commentData.IsAdminOrModerator && !commentData.IsOwner)
                return Forbid();

            // Проверяем существование новой статьи
            var article = await _context.Articles.FindAsync(model.ArticleId);
            if (article == null)
            {
                ModelState.AddModelError("ArticleId", "Статья не найдена");
                return BadRequest(ModelState);
            }

            // Обновляем поля
            commentData.Comment.Content = model.Content;
            commentData.Comment.ArticleId = model.ArticleId;
            commentData.Comment.UpdatedAt = DateTime.UtcNow;

            _context.Comments.Update(commentData.Comment);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Комментарий успешно обновлён", commentId = commentData.Comment.Id });
        }

        /// <summary>
        /// DELETE: api/Comment/{id} — удаление (автор, модератор или админ)
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteComment(int id)
        {
            // Получаем id текущего пользователя ДО загрузки комментария
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            // Загружаем комментарий с проверкой прав в одном запросе
            var commentData = await _context.Comments
                .Where(c => c.Id == id)
                .Select(c => new
                {
                    Comment = c,
                    IsOwner = c.UserId.ToString() == currentUserId,
                    IsAdminOrModerator = User.IsInRole("Администратор") || User.IsInRole("Модератор")
                })
                .FirstOrDefaultAsync();

            if (commentData == null)
                return NotFound(new { message = "Комментарий не найден" });

            // Проверка прав ДО удаления
            if (!commentData.IsAdminOrModerator && !commentData.IsOwner)
                return Forbid();

            _context.Comments.Remove(commentData.Comment);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Комментарий успешно удалён", commentId = id });
        }

        /// <summary>
        /// GET: api/Comment — все комментарии (доступно всем)
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAllComment()
        {
            var comments = await _context.Comments
                .Include(c => c.Article)
                .Include(c => c.User)
                .Select(c => new
                {
                    c.Id,
                    c.Content,
                    c.ArticleId,
                    c.UserId,
                    c.CreatedAt,
                    c.UpdatedAt,
                    Article = c.Article != null ? new { c.Article.Id, c.Article.Title } : null,
                    User = c.User != null ? new { c.User.Id, c.User.Username } : null
                })
                .ToListAsync();

            return Ok(comments);
        }

        /// <summary>
        /// GET: api/Comment/{id} — один комментарий по id (доступно всем)
        /// </summary>
        [AllowAnonymous]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetCommentById(int id)
        {
            var comment = await _context.Comments
                .Include(c => c.Article)
                .Include(c => c.User)
                .Where(c => c.Id == id)
                .Select(c => new
                {
                    c.Id,
                    c.Content,
                    c.ArticleId,
                    c.UserId,
                    c.CreatedAt,
                    c.UpdatedAt,
                    Article = c.Article != null ? new { c.Article.Id, c.Article.Title } : null,
                    User = c.User != null ? new { c.User.Id, c.User.Username } : null
                })
                .FirstOrDefaultAsync();

            if (comment == null)
                return NotFound(new { message = "Комментарий не найден" });

            return Ok(comment);
        }
    }
}