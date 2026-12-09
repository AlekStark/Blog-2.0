using Blog.Data;
using Blog.Models;
using Blog.ViewModels.Tags;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Services.Tags;

public class TagService : ITagService
{
    private readonly BlogContext _db;
    public TagService(BlogContext db) => _db = db;

    // Создание тега
    public async Task<Result> CreateAsync(TagCreateViewModel model)
    {
        var cleanName = (model.Name ?? "").Trim();
        if (cleanName.Length is < 2 or > 50)
            return Result.Fail("Название тега от 2 до 50 символов");

        // Вариант 3: загрузить ВСЕ имена тегов в память и проверить на клиенте
        var allTagNamesLower = await _db.Tags
            .Select(t => t.Name.ToLowerInvariant())   // приводим к нижнему регистру сразу при загрузке
            .ToListAsync();                           // материализуем в List<string>

        var lowerName = cleanName.ToLowerInvariant();

        if (allTagNamesLower.Contains(lowerName))
            return Result.Fail($"Тег «{cleanName}» уже существует");

        var tag = new Tag { Name = cleanName };
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync();
        return Result.Success();
    }

    // Редактирование тега
    public async Task<Result> EditAsync(int id, TagEditViewModel model)
    {
        if (id != model.Id) return Result.Fail("ID тега в URL и теле запроса не совпадают");

        var cleanName = (model.Name ?? "").Trim();
        if (cleanName.Length is < 2 or > 50)
            return Result.Fail("Название тега от 2 до 50 символов");

        // Вариант 3: загрузить ВСЕ имена тегов (кроме текущего) в память и проверить на клиенте
        var allTagNamesLower = await _db.Tags
            .Where(t => t.Id != id)                     // исключаем текущий тег
            .Select(t => t.Name.ToLowerInvariant())     // приводим к нижнему регистру сразу
            .ToListAsync();                             // материализуем в List<string>

        var lowerName = cleanName.ToLowerInvariant();

        if (allTagNamesLower.Contains(lowerName))
            return Result.Fail($"Тег «{cleanName}» уже существует");

        var tag = await _db.Tags.FindAsync(id);
        if (tag is null) return Result.Fail("Тег не найден");

        tag.Name = cleanName;
        _db.Tags.Update(tag);
        await _db.SaveChangesAsync();
        return Result.Success();
    }

    // Удаление тега (с каскадным удалением связей)
    public async Task<Result<int>> DeleteAsync(int id)
    {
        var tag = await _db.Tags.Include(t => t.ArticleTags).FirstOrDefaultAsync(t => t.Id == id);
        if (tag is null) return Result<int>.Fail("Тег не найден");

        // Каскадное удаление связей со статьями
        if (tag.ArticleTags?.Count > 0)
            _db.ArticleTags.RemoveRange(tag.ArticleTags);

        _db.Tags.Remove(tag);
        await _db.SaveChangesAsync();
        return Result<int>.Success(tag.Id);
    }

    // Проверка существования по имени (для уникальности)
    public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
    {
        var upper = name?.ToUpperInvariant();
        if (string.IsNullOrEmpty(upper)) return false;

        var query = _db.Tags.Where(t => t.Name.ToUpperInvariant() == upper);
        if (excludeId.HasValue) query = query.Where(t => t.Id != excludeId.Value);
        return await query.AnyAsync();
    }
}