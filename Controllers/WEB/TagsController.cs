using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Tags;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;


namespace Blog.Controllers.WEB;

[Route("[controller]/[action]")]
public class TagsController : Controller
{
    private readonly BlogContext _context;

    public TagsController(BlogContext context)
    {
        _context = context;
    }

    // GET: /Tags/Create - форма создания тега
    [Authorize]
    [HttpGet]
    public IActionResult CreateTags()
    {
        return View();
    }

    // POST: /Tags/Create - создание тега
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTags(TagCreateViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // Проверка уникальности названия
        if (await _context.Tags.AnyAsync(t => t.Name.ToLower() == model.Name.Trim().ToLower()))
        {
            ModelState.AddModelError("Name", "Тег с таким названием уже существует");
            return View(model);
        }

        var tag = new Tag
        {
            Name = model.Name.Trim()
        };

        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Тег '{tag.Name}' успешно создан!";
        return RedirectToAction("AllTags"); // Перенаправление на список тегов
    }

    // GET: /Tags - список всех тегов (глобальный список)
    [AllowAnonymous] // Доступно всем, даже неавторизованным пользователям
    public async Task<IActionResult> AllTags()
    {
        // Получаем ВСЕ теги из базы данных
        var allTags = await _context.Tags
            .OrderBy(t => t.Name) // Сортируем по алфавиту
            .Select(t => new TagViewModel
            {
                Id = t.Id,
                Name = t.Name,
                ArticleCount = t.ArticleTags.Count // Считаем все статьи с этим тегом
            })
            .ToListAsync();

        return View(allTags);
    }

    // GET: /Tags/Edit/{id} — форма редактирования
    [Authorize(Roles = "Администратор, Модератор")]
    [HttpGet("{id}")]
    public async Task<IActionResult> EditTag(int id)
    {
        var tag = await _context.Tags.FindAsync(id);
        if (tag == null)
            return NotFound();

        var viewModel = new TagEditViewModel
        {
            Id = tag.Id,
            Name = tag.Name
        };

        return View(viewModel);
    }

    // POST: /Tags/Edit/{id} — сохранение
    [Authorize(Roles = "Администратор, Модератор")]
    [HttpPost("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTag(int id, TagEditViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var tag = await _context.Tags.FindAsync(id);
        if (tag == null)
            return NotFound();

        // Проверка уникальности (кроме себя)
        if (await _context.Tags.AnyAsync(t => t.Name.ToLower() == model.Name.Trim().ToLower() && t.Id != id))
        {
            ModelState.AddModelError("Name", "Тег с таким названием уже существует");
            return View(model);
        }

        tag.Name = model.Name.Trim();
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Тег '{tag.Name}' успешно обновлён!";
        return RedirectToAction("AllTags");
    }

    #region — Удаление тега (WEB)

    /// <summary>
    /// POST: /Tags/Delete/{id} — удаление тега (веб)
    /// Админ/модератор могут удалить даже используемый тег (связи со статьями удалятся).
    /// </summary>
    [Authorize(Roles = "Администратор, Модератор")]
    [HttpPost("{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTag(int id)
    {
        // 1. Id текущего пользователя — ДО загрузки тега
        var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserIdStr))
            return Unauthorized();

        // 2. Проверка роли — ДО загрузки тега (не тратим запрос к БД зря)
        bool isAdmin = User.IsInRole("Администратор");
        bool isModerator = User.IsInRole("Модератор");

        if (!isAdmin && !isModerator)
            return Forbid();

        // 3. Ищем тег
        var tag = await _context.Tags.FindAsync(id);
        if (tag == null)
        {
            TempData["ErrorMessage"] = "Тег не найден";
            return RedirectToAction("AllTags");
        }

        // 4. Проверяем использование в статьях
        var isUsed = await _context.ArticleTags.AnyAsync(at => at.TagId == id);

        if (isUsed)
        {
            // Тег используется — удаляем связи и сам тег (админ/модератор имеет право)
            var links = _context.ArticleTags.Where(at => at.TagId == id);
            _context.ArticleTags.RemoveRange(links);
        }

        // 5. Удаляем тег
        _context.Tags.Remove(tag);
        await _context.SaveChangesAsync();

        // 6. Сообщение + редирект на список (НЕ JSON Ok!)
        TempData["SuccessMessage"] = isUsed
            ? $"Тег '{tag.Name}' удалён (вместе со связями к статьям)!"
            : $"Тег '{tag.Name}' успешно удалён!";

        return RedirectToAction("AllTags");
    }

    #endregion
}