using Blog.Data;
using Blog.Filters;
using Blog.Models;
using Blog.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Blog.Controllers
{
    //[ApiController]
    //[Route("api/[controller]")]
    public class TagController : ControllerBase
    {
        private readonly BlogContext _context;
        public TagController(BlogContext context)
        {
            _context = context;
        }

        /// <summary>
        /// POST: api/Tag — создание тега (только Admin или Moderator)
        /// </summary>
        [Authorize(Roles = "Администратор,Модератор")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] TagCreateViewModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { message = "Некорректные данные" });

            // Проверяем, что тег с таким именем ещё не существует
            var existingTag = await _context.Tags
                .FirstOrDefaultAsync(t => t.Name.ToLower() == model.Name.ToLower());
            if (existingTag != null)
            {
                ModelState.AddModelError("Name", "Тег с таким именем уже существует");
                return BadRequest(ModelState);
            }

            var tag = new Tag
            {
                Name = model.Name,
                CreatedAt = DateTime.UtcNow
            };

            _context.Tags.Add(tag);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Тег успешно создан", tagId = tag.Id });
        }

        /// <summary>
        /// PUT: api/Tag/{id} — редактирование тега (Admin, Moderator или владелец)
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> Edit(int id, [FromBody] TagEditViewModel model)
        {
            if (id != model.Id)
                return BadRequest(new { message = "ID тега в URL и теле запроса не совпадают" });

            if (!ModelState.IsValid)
                return BadRequest(new { message = "Некорректные данные" });

            var tag = await _context.Tags.FindAsync(id);
            if (tag == null)
                return NotFound(new { message = "Тег не найден" });

            // Получаем id текущего пользователя из токена
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new { message = "Требуется аутентификация" });

            bool isAdmin = User.IsInRole("Администратор");
            bool isModerator = User.IsInRole("Модератор");

            // Если у тега есть поле OwnerId, проверяем владельца
            // bool isOwner = tag.OwnerId.HasValue && tag.OwnerId.Value.ToString() == currentUserId;

            // Для обычных тегов без владельца разрешаем только админам/модераторам
            if (!isAdmin && !isModerator /*&& !isOwner*/)
                return Forbid(); // Твой фильтр вернёт { "message": "Доступ запрещён" }, 403

            // Проверяем уникальность имени
            var existingTag = await _context.Tags
                .FirstOrDefaultAsync(t => t.Name.ToLower() == model.Name.ToLower() && t.Id != id);
            if (existingTag != null)
            {
                ModelState.AddModelError("Name", "Тег с таким именем уже существует");
                return BadRequest(ModelState);
            }

            tag.Name = model.Name;
            tag.UpdatedAt = DateTime.UtcNow;

            _context.Tags.Update(tag);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Тег успешно обновлён", tagId = tag.Id });
        }

        /// <summary>
        /// DELETE: api/Tag/{id} — удаление тега (только Admin или Moderator)
        /// </summary>
        [Authorize(Roles = "Администратор,Модератор")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var tag = await _context.Tags.FindAsync(id);
            if (tag == null)
                return NotFound(new { message = "Тег не найден" });

            // Проверяем, что тег не используется в статьях
            var isUsed = await _context.ArticleTags.AnyAsync(at => at.TagId == id);
            if (isUsed)
                return BadRequest(new { message = "Тег используется в статьях и не может быть удалён" });

            _context.Tags.Remove(tag);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Тег успешно удалён", tagId = id });
        }

        /// <summary>
        /// GET: api/Tag — все теги (доступно всем)
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var tags = await _context.Tags
                .Select(t => new
                {
                    t.Id,
                    t.Name,
                    t.CreatedAt,
                    t.UpdatedAt,
                    ArticlesCount = t.ArticleTags.Count
                })
                .ToListAsync();

            return Ok(tags);
        }

        /// <summary>
        /// GET: api/Tag/{id} — один тег по id (доступно всем)
        /// </summary>
        [AllowAnonymous]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var tag = await _context.Tags
                .Where(t => t.Id == id)
                .Select(t => new
                {
                    t.Id,
                    t.Name,
                    t.CreatedAt,
                    t.UpdatedAt,
                    ArticlesCount = t.ArticleTags.Count
                })
                .FirstOrDefaultAsync();

            if (tag == null)
                return NotFound(new { message = "Тег не найден" });

            return Ok(tag);
        }
    }
}