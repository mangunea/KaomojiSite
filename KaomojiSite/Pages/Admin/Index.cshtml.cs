using KaomojiSite.Data;
using KaomojiSite.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace KaomojiSite.Pages.Admin
{
    public class ModerationModel : PageModel
    {
        private readonly AppDbContext _db;
        public ModerationModel(AppDbContext db) => _db = db;

        public List<PendingItem> Pending { get; private set; } = new();

        // A small read-only shape: only the columns this page needs.
        public record PendingItem(int Id, string Text, string Tags, string CategoryName);

        public async Task OnGetAsync()
        {
            Pending = await _db.Kaomojis
                .AsNoTracking()
                .Where(k => k.Status == KaomojiStatus.Pending)
                .OrderBy(k => k.Id)
                .Select(k => new PendingItem(k.Id, k.Text, k.Tags, k.Category!.Name))
                .ToListAsync();
        }

        public Task<IActionResult> OnPostApproveAsync(int id) => SetStatusAsync(id, KaomojiStatus.Approved);
        public Task<IActionResult> OnPostRejectAsync(int id) => SetStatusAsync(id, KaomojiStatus.Rejected);

        public async Task<IActionResult> OnPostLogoutAsync()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Redirect("/");
        }

        private async Task<IActionResult> SetStatusAsync(int id, KaomojiStatus status)
        {
            // One UPDATE statement, no loading the row first. The Status == Pending
            // condition means a double-click or stale page can't change an already-decided face.
            await _db.Kaomojis
                .Where(k => k.Id == id && k.Status == KaomojiStatus.Pending)
                .ExecuteUpdateAsync(s => s.SetProperty(k => k.Status, status));

            return RedirectToPage();
        }
    }
}
