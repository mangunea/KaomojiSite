using System.Net;
using KaomojiSite.Data;
using KaomojiSite.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KaomojiSite.Tests
{
    [Collection("app")]
    public class PageTests
    {
        private readonly TestApp _app;
        public PageTests(TestApp app) => _app = app;

        // Fetches a page and decodes HTML entities. ASP.NET Core writes characters
        // like ▽ as &#x25BD; in the HTML (browsers show them correctly),
        // so we decode before checking for the face text.
        private async Task<string> GetHtmlAsync(string url)
        {
            var response = await _app.CreateClient().GetAsync(url);
            response.EnsureSuccessStatusCode();
            return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task Home_lists_seeded_categories()
        {
            var html = await GetHtmlAsync("/");
            Assert.Contains("Happy", html);
            Assert.Contains("Cute", html);
            Assert.Contains("Sad", html);
        }

        [Fact]
        public async Task Category_page_shows_faces_including_special_characters()
        {
            var html = await GetHtmlAsync("/kaomoji/happy");
            Assert.Contains("(^▽^)", html);
            Assert.Contains("\\(^o^)/", html); // face with backslashes survives JSON, DB, and HTML
        }

        [Fact]
        public async Task Unknown_category_returns_404()
        {
            var response = await _app.CreateClient().GetAsync("/kaomoji/does-not-exist");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task Search_finds_faces_by_tag()
        {
            var html = await GetHtmlAsync("/search?q=cry");
            Assert.Contains("(;_;)", html);          // a Sad face tagged "cry"
            Assert.DoesNotContain("(^▽^)", html);    // a Happy face must not appear
        }

        [Fact]
        public async Task Search_with_no_matches_shows_message()
        {
            var html = await GetHtmlAsync("/search?q=zzzzzz");
            Assert.Contains("No faces found", html);
        }

        [Fact]
        public async Task Search_does_not_echo_unencoded_html()
        {
            // Check the RAW response here, not the decoded one.
            var response = await _app.CreateClient().GetAsync("/search?q=%3Cimg%20src%3Dx%3E");
            var raw = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.DoesNotContain("<img src=x>", raw);
        }

        [Fact]
        public async Task Pending_submissions_are_not_shown_anywhere()
        {
            // Insert a Pending face directly into the test database.
            using (var scope = _app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var happy = await db.Categories.SingleAsync(c => c.Slug == "happy");
                db.Kaomojis.Add(new Kaomoji
                {
                    Text = "(PENDING-TEST)",
                    Tags = "test",
                    Status = KaomojiStatus.Pending,
                    CategoryId = happy.Id
                });
                await db.SaveChangesAsync();
            }

            Assert.DoesNotContain("PENDING-TEST", await GetHtmlAsync("/kaomoji/happy"));
            Assert.DoesNotContain("PENDING-TEST", await GetHtmlAsync("/search?q=test"));
        }
        [Fact]
        public async Task Health_endpoint_reports_healthy()
        {
            var response = await _app.CreateClient().GetAsync("/healthz");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Forms_store_their_security_keys_in_the_database()
        {
            // Loading the form creates a hidden security token, which needs a key.
            var html = await GetHtmlAsync("/submit");
            Assert.Contains("__RequestVerificationToken", html);

            using var scope = _app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.DataProtectionKeys.AnyAsync());
        }
    }
}
