using KaomojiSite.Data;
using KaomojiSite.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace KaomojiSite.Pages;

public class CategoryModel : PageModel
{
    private readonly AppDbContext _db;

    public CategoryModel(AppDbContext db) => _db = db;

    public Category Category { get; private set; } = null!;
    // Distinct tags used by this category's faces, for the tag links.
    public List<string> Tags { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        var category = await _db.Categories
            .AsNoTracking()                       // Read-only: skip change tracking
            .Include(c => c.Kaomojis              // Load the faces in the same query that are approved
                .Where(k => k.Status == KaomojiStatus.Approved) 
                .OrderBy(k => k.Id))
            .FirstOrDefaultAsync(c => c.Slug == slug); // Uses the unique Slug index

        if (category is null)
        {
            return NotFound();
        }

        Category = category;
        Tags = category.Kaomojis
        .SelectMany(k => k.Tags.Split(',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        .Distinct()
        .OrderBy(t => t)
        .ToList();
        return Page();
    }
}