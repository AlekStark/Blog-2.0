using Blog.Data;
using Blog.Models;
using Blog.Services.Logger;       // ← ДОБАВИТЬ (IUserActionLogger — CS0246 нет; без Microsoft.IdentityModel.Tokens → CS0104 нет)
using Blog.Services.Validation;  // ← остаётся (IValidator<TagCreateViewModel> — валидация тегов внесена; не откатываю; не причина аудита)
using Blog.ViewModels.Tags;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Blog.Services.Tags;

public class TagService : ITagService
{
    private readonly BlogContext _db;
    private readonly IValidator<TagCreateViewModel> _validator;   // ← остаётся (валидация тегов — внесено)
    private readonly IUserActionLogger _audit;                   // ← ДОБАВИТЬ поле (аудит)

    public TagService(BlogContext db,
                      IValidator<TagCreateViewModel> validator,
                      IUserActionLogger audit)                    // ← ДОБАВИТЬ параметр
    {
        _db = db;
        _validator = validator;
        _audit = audit;                                          // ← ДОБАВИТЬ присвоение
    }

    public async Task<Result> CreateAsync(TagCreateViewModel model)
    {
        var errors = _validator.Validate(model);
        if (errors.Count > 0)
            return Result.Fail(errors[0].Error);                    // fail — не аудит

        var cleanName = (model.Name ?? "").Trim();

        var allTagNamesLower = await _db.Tags
            .Select(t => t.Name.ToLowerInvariant())
            .ToListAsync();

        var lowerName = cleanName.ToLowerInvariant();
        if (allTagNamesLower.Contains(lowerName))
            return Result.Fail($"Тег «{cleanName}» уже существует");   // fail — не аудит

        var tag = new Tag { Name = cleanName };
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("СОЗДАНИЕ_ТЕГА", $"Тег «{cleanName}» (id={tag.Id})");   // ← ДОБАВИТЬ (до return)
        return Result.Success();
    }

    public async Task<Result> EditAsync(int id, TagCreateViewModel model)
    {
        if (id != model.Id)
            return Result.Fail("ID тега в URL и теле запроса не совпадают");   // fail

        var errors = _validator.Validate(model);
        if (errors.Count > 0)
            return Result.Fail(errors[0].Error);                  // fail

        var cleanName = (model.Name ?? "").Trim();

        var allTagNamesLower = await _db.Tags
            .Where(t => t.Id != id)
            .Select(t => t.Name.ToLowerInvariant())
            .ToListAsync();

        var lowerName = cleanName.ToLowerInvariant();
        if (allTagNamesLower.Contains(lowerName))
            return Result.Fail($"Тег «{cleanName}» уже существует");   // fail

        var tag = await _db.Tags.FindAsync(id);
        if (tag is null)
            return Result.Fail("Тег не найден");                        // fail

        tag.Name = cleanName;
        _db.Tags.Update(tag);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("РЕДАКТИРОВАНИЕ_ТЕГА", $"Тег id={id} «{cleanName}»"); // ← ДОБАВИТЬ
        return Result.Success();
    }

    public async Task<Result<int>> DeleteAsync(int id)
    {
        var tag = await _db.Tags.Include(t => t.ArticleTags).FirstOrDefaultAsync(t => t.Id == id);
        if (tag is null)
            return Result<int>.Fail("Тег не найден");                    // fail

        if (tag.ArticleTags?.Count > 0)
            _db.ArticleTags.RemoveRange(tag.ArticleTags);

        _db.Tags.Remove(tag);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("УДАЛЕНИЕ_ТЕГА", $"Тег id={id}");          // ← ДОБАВИТЬ (после каскада+Save, до return Success)
        return Result<int>.Success(tag.Id);
    }

    // ExistsByNameAsync (БД-правило уникальности — не успешное действие пользователя, не валидация; аудит НЕ добавляю — правильно)
    public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
    {
        var upper = name?.ToUpperInvariant();
        if (string.IsNullOrEmpty(upper))
            return false;

        var query = _db.Tags.Where(t => t.Name.ToUpperInvariant() == upper);
        if (excludeId.HasValue)
            query = query.Where(t => t.Id != excludeId.Value);
        return await query.AnyAsync();
    }
}