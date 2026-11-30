using Blog.Data;
using Blog.Filters;
using Blog.Models;
using Blog.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Blog.Controllers
{
    //[ApiController]
    //[Route("api/[controller]")]
    public class CommentController : ControllerBase
    {
        private readonly BlogContext _context;
        public CommentController(BlogContext context)
        {
            _context = context;
        }

        /// <summary>
        /// POST: api/Comment — создание комментария (только пользователь, модератор или админ)
        /// </summary>
        [Authorize(Policy = "UserOrМодератор")] // любой вошедший пользователь или модератор
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CommentCreateViewModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { message = "Некорректные данные" });

            // Проверяем существование статьи
            var article = await _context.Articles.FindAsync(model.ArticleId);
            if (article == null)
            {
                ModelState.AddModelError("ArticleId", "Статья не найдена");
                return BadRequest(ModelState);
            }

            // Получаем id текущего пользователя из токена
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            // Проверяем существование автора (если userId указан)
            if (model.UserId.HasValue)
            {
                var user = await _context.Users.FindAsync(model.UserId.Value);
                if (user == null)
                {
                    ModelState.AddModelError("UserId", "Автор не найден");
                    return BadRequest(ModelState);
                }

                // Проверка прав: обычный пользователь может комментировать ТОЛЬКО от своего имени
                // Модератор/админ могут комментировать от любого пользователя
                bool isАдминистраторOrМодератор = User.IsInRole("Администратор") || User.IsInRole("Модератор");
                bool isOwner = user.Id.ToString() == currentUserId;

                if (!isАдминистраторOrМодератор && !isOwner)
                {
                    return Forbid(); // Твой фильтр вернёт { "message": "Доступ запрещён" }, 403
                }
            }
            else
            {
                // Если userId не указан — используем текущего пользователя
                model.UserId = int.Parse(currentUserId);
            }

            var comment = new Comment
            {
                Content = model.Content,
                ArticleId = model.ArticleId,
                UserId = model.UserId.Value,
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
        public async Task<IActionResult> Edit(int id, [FromBody] CommentEditViewModel model)
        {
            if (id != model.Id)
                return BadRequest(new { message = "ID комментария в URL и теле запроса не совпадают" });

            if (!ModelState.IsValid)
                return BadRequest(new { message = "Некорректные данные" });

            var comment = await _context.Comments.FindAsync(id);
            if (comment == null)
                return NotFound(new { message = "Комментарий не найден" });

            // Проверяем существование статьи
            var article = await _context.Articles.FindAsync(model.ArticleId);
            if (article == null)
            {
                ModelState.AddModelError("ArticleId", "Статья не найдена");
                return BadRequest(ModelState);
            }

            // Получаем id текущего пользователя из токена
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            // Проверка прав: владелец ИЛИ модератор/админ
            bool isOwner = comment.UserId.ToString() == currentUserId;
            bool isМодераторOrАдминистратор = User.IsInRole("Модератор") || User.IsInRole("Администратор");

            if (!isOwner && !isМодераторOrАдминистратор)
                return Forbid(); // Твой фильтр вернёт { "message": "Доступ запрещён" }, 403

            // Обновляем поля
            comment.Content = model.Content;
            comment.ArticleId = model.ArticleId;
            comment.UserId = (int)model.UserId; // можно разрешить менять автора только админу/модератору
            comment.UpdatedAt = DateTime.UtcNow;

            _context.Comments.Update(comment);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Комментарий успешно обновлён", commentId = comment.Id });
        }

        /// <summary>
        /// DELETE: api/Comment/{id} — удаление (автор, модератор или админ)
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var comment = await _context.Comments.FindAsync(id);
            if (comment == null)
                return NotFound(new { message = "Комментарий не найден" });

            // Получаем id текущего пользователя из токена
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            // Проверка прав: владелец ИЛИ модератор/админ
            bool isOwner = comment.UserId.ToString() == currentUserId;
            bool isМодераторOrАдминистратор = User.IsInRole("Модератор") || User.IsInRole("Администратор");

            if (!isOwner && !isМодераторOrАдминистратор)
                return Forbid(); // Твой фильтр вернёт { "message": "Доступ запрещён" }, 403

            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Комментарий успешно удалён", commentId = id });
        }

        /// <summary>
        /// GET: api/Comment — все комментарии (доступно всем)
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAll()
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
        public async Task<IActionResult> GetById(int id)
        {
            var comment = await _context.Comments
                .Include(c => c.Article)
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (comment == null)
                return NotFound(new { message = "Комментарий не найден" });

            return Ok(new
            {
                comment.Id,
                comment.Content,
                comment.ArticleId,
                comment.UserId,
                comment.CreatedAt,
                comment.UpdatedAt,
                Article = comment.Article != null ? new { comment.Article.Id, comment.Article.Title } : null,
                User = comment.User != null ? new { comment.User.Id, comment.User.Username } : null
            });
        }
    }
}