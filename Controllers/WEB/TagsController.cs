using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Tags;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;


namespace Blog.Controllers.WEB.Tags;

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
        return RedirectToAction("Index"); // Перенаправление на список тегов
    }

    // GET: /Tags - список всех тегов (глобальный список)
    [AllowAnonymous] // Доступно всем, даже неавторизованным пользователям
    public async Task<IActionResult> Index()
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
}