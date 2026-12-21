using System.Text.Json;
using KaomojiSite.Models;
using Microsoft.EntityFrameworkCore;

namespace KaomojiSite.Data
{
    public class DbSeeder
    {
        private class SeedCategory
        {
            public string Name { get; set; } = string.Empty;
            public string Slug { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public List<SeedKaomoji> Kaomojis { get; set; } = new();
        }

        private class SeedKaomoji
        {
            public string Text { get; set; } = string.Empty;
            public string Tags { get; set; } = string.Empty;
        }

        public static async Task SeedAsync(AppDbContext db, string seedPath)
            //if row exists do nothing
        {
            if (await db.Categories.AnyAsync())
            {
                return;
            }

            //read whole file and turjn the JSON into C#
            //case sensitive!
            var json = await File.ReadAllTextAsync(seedPath);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var seed = JsonSerializer.Deserialize<List<SeedCategory>>(json, options) ?? new();

            var order = 0;
            foreach (var c in seed)
            {
                //adding a category with its faces attatched lets EF fill in the forien keys automatically
                db.Categories.Add(new Category
                {
                    Name = c.Name,
                    Slug = c.Slug,
                    Description = c.Description,
                    SortOrder = order++,
                    Kaomojis = c.Kaomojis.Select(k => new Kaomoji
                    {
                        Text = k.Text,
                        Tags = k.Tags,
                        Status = KaomojiStatus.Approved //seed data is trusted
                    }).ToList()
                });
            }
            
            await db.SaveChangesAsync();
        }
    }
}
