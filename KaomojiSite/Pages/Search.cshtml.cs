using KaomojiSite.Data;
using KaomojiSite.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace KaomojiSite.Pages;

public class SearchModel : PageModel
{
    // Limits protect the database from huge or abusive queries.
    private const int MaxQueryLength = 50;
    private const int MaxTerms = 5;
    private const int MaxResults = 100;

    private readonly AppDbContext _db;
    public SearchModel(AppDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    public List<Kaomoji> Results { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var query = (Q ?? string.Empty).Trim();
        if (query.Length == 0)
        {
            return; // Nothing typed, nothing to search.
        }

        if (query.Length > MaxQueryLength)
        {
            query = query[..MaxQueryLength];
        }

        var terms = query
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => new string(t.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant())
            .Where(t => t.Length > 0)
            .Distinct()
            .Take(MaxTerms)
            .ToList();

        if (terms.Count == 0)
        {
            return;
        }

        IQueryable<Kaomoji> results = _db.Kaomojis
            .AsNoTracking()
            .Where(k => k.Status == KaomojiStatus.Approved);

        foreach (var term in terms)
        {
            var pattern = $"%{term}%";

            // Every term must match either the tags or the category name,
            results = results.Where(k =>
                EF.Functions.Like(k.Tags, pattern) ||
                EF.Functions.Like(k.Category!.Name, pattern));
        }

        // One SQL query runs here, returning at most 100 rows.
        Results = await results
            .OrderBy(k => k.Id)
            .Take(MaxResults)
            .ToListAsync();
    }
}