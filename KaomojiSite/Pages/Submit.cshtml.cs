using System.ComponentModel.DataAnnotations;
using KaomojiSite.Data;
using KaomojiSite.Models;
using KaomojiSite.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace KaomojiSite.Pages
{
    // Applies the "submit" rate-limit policy (defined in Program.cs) to this page.
    [EnableRateLimiting("submit")]
    public class SubmitModel : PageModel
    {
        private readonly AppDbContext _db;
        public SubmitModel(AppDbContext db) => _db = db;

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public List<SelectListItem> Categories { get; private set; } = new();
        public bool Submitted { get; private set; }

        // Only these fields are accepted from the form. This stops "overposting"
        public class InputModel
        {
            [Required(ErrorMessage = "Please enter a kaomoji.")]
            [StringLength(200, ErrorMessage = "That's too long.")]
            [Display(Name = "Kaomoji")]
            public string Text { get; set; } = string.Empty;

            [Required(ErrorMessage = "Please choose a category.")]
            [Display(Name = "Category")]
            public int? CategoryId { get; set; }

            [StringLength(200, ErrorMessage = "That's too long.")]
            [Display(Name = "Tags (optional)")]
            public string? Tags { get; set; }

            public string? Website { get; set; }
        }

        public async Task OnGetAsync()
        {
            Submitted = TempData["Submitted"] is true;
            await LoadCategoriesAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // Bot filled the hidden field: pretend it worked and store nothing.
            if (!string.IsNullOrEmpty(Input.Website))
            {
                TempData["Submitted"] = true;
                return RedirectToPage();
            }

            var text = SubmissionRules.NormalizeText(Input.Text);

            var textError = SubmissionRules.ValidateText(text);
            if (textError is not null)
            {
                ModelState.AddModelError("Input.Text", textError);
            }

            // Never trust the dropdown value: confirm the category really exists.
            var categoryExists = Input.CategoryId is int id
                && await _db.Categories.AnyAsync(c => c.Id == id);
            if (!categoryExists)
            {
                ModelState.AddModelError("Input.CategoryId", "Please choose a category.");
            }

            // Uses the unique index on Text, so this check is fast.
            if (ModelState.IsValid && await _db.Kaomojis.AnyAsync(k => k.Text == text))
            {
                ModelState.AddModelError("Input.Text",
                    "That one is already in the library or waiting for review.");
            }

            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync();
                return Page();
            }

            _db.Kaomojis.Add(new Kaomoji
            {
                Text = text,
                Tags = SubmissionRules.NormalizeTags(Input.Tags),
                CategoryId = Input.CategoryId!.Value,
                Status = KaomojiStatus.Pending // always Pending, never taken from the form
            });

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
 
                ModelState.AddModelError("Input.Text",
                    "That one is already in the library or waiting for review.");
                await LoadCategoriesAsync();
                return Page();
            }

            // Post/Redirect/Get: redirecting means a browser refresh can't resubmit the form.
            TempData["Submitted"] = true;
            return RedirectToPage();
        }

        private async Task LoadCategoriesAsync()
        {
            Categories = await _db.Categories
                .AsNoTracking()
                .OrderBy(c => c.SortOrder)
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
                .ToListAsync();
        }
    }
}
