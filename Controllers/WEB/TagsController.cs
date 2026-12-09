using Blog.Data;
using Blog.ViewModels.Tags;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Blog.Services.Tags;

namespace Blog.Controllers.WEB;

[Route("[controller]/[action]")]
public class TagsController : Controller
{
    private readonly BlogContext _context;
    private readonly ITagService _service;

    public TagsController(BlogContext context, ITagService service)
    {
        _context = context;
        _service = service;
    }

    // GET: /Tags/Create — форма создания тега
    [Authorize]
    [HttpGet]
    public IActionResult CreateTags()
    {
        return View();
    }

    // POST: /Tags/Create — создание тега
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTags(TagCreateViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _service.CreateAsync(model);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError("Name", result.Error!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Тег '{model.Name.Trim()}' успешно создан!";
        return RedirectToAction("AllTags");
    }

    // GET: /Tags — список всех тегов (глобальный список)
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> AllTags()
    {
        var allTags = await _context.Tags
            .OrderBy(t => t.Name)
            .Select(t => new TagViewModel
            {
                Id = t.Id,
                Name = t.Name,
                ArticleCount = t.ArticleTags.Count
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
        if (tag is null) return NotFound();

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
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var result = await _service.EditAsync(id, model);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError("Name", result.Error!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Тег '{model.Name.Trim()}' успешно обновлён!";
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
        // Права проверяются атрибутом [Authorize], но сервис может вернуть ошибку если права не прошли
        // (оставляем проверку прав в сервисе на случай вызова из API/сервиса напрямую)
        var result = await _service.DeleteAsync(id);
        if (!result.IsSuccess)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction("AllTags");
        }

        TempData["SuccessMessage"] = result.Value > 0
            ? $"Тег с Id={result.Value} удалён (вместе со связями к статьям)!"
            : $"Тег успешно удалён!";

        return RedirectToAction("AllTags");
    }

    #endregion
}