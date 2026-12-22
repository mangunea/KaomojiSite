using KaomojiSite.Data;
using KaomojiSite.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KaomojiSite.Tests
{
    public class DbSeederTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly AppDbContext _db;
        private readonly string _seedPath;

        public DbSeederTests()
        {
            // An in-memory database lives only while this connection is open.
            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;
            _db = new AppDbContext(options);
            _db.Database.EnsureCreated();

            // A tiny seed file, including a face with backslashes.
            _seedPath = Path.Combine(Path.GetTempPath(), $"seed-{Guid.NewGuid():N}.json");
            File.WriteAllText(_seedPath, """
        [
          { "name": "Test", "slug": "test", "description": "d",
            "kaomojis": [
              { "text": "\\(^o^)/", "tags": "a,b" },
              { "text": "(^_^)", "tags": "c" } ] },
          { "name": "Other", "slug": "other", "description": "d",
            "kaomojis": [ { "text": "(T_T)", "tags": "d" } ] }
        ]
        """);
        }

        [Fact]
        public async Task Seeding_inserts_categories_and_approved_faces()
        {
            await DbSeeder.SeedAsync(_db, _seedPath);

            Assert.Equal(2, await _db.Categories.CountAsync());

            var faces = await _db.Kaomojis.ToListAsync();
            Assert.Equal(3, faces.Count);
            Assert.All(faces, f => Assert.Equal(KaomojiStatus.Approved, f.Status));
            Assert.Contains(faces, f => f.Text == "\\(^o^)/"); // backslashes preserved
        }

        [Fact]
        public async Task Seeding_twice_does_not_create_duplicates()
        {
            await DbSeeder.SeedAsync(_db, _seedPath);
            await DbSeeder.SeedAsync(_db, _seedPath);

            Assert.Equal(2, await _db.Categories.CountAsync());
            Assert.Equal(3, await _db.Kaomojis.CountAsync());
        }

        [Fact]
        public async Task Sort_order_follows_the_seed_file()
        {
            await DbSeeder.SeedAsync(_db, _seedPath);

            var ordered = await _db.Categories.OrderBy(c => c.SortOrder).Select(c => c.Slug).ToListAsync();
            Assert.Equal(new[] { "test", "other" }, ordered);
        }

        [Fact]
        public async Task Duplicate_category_slug_is_rejected_by_the_database()
        {
            _db.Categories.Add(new Category { Name = "A", Slug = "same" });
            await _db.SaveChangesAsync();

            _db.Categories.Add(new Category { Name = "B", Slug = "same" });
            await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
        }

        public void Dispose()
        {
            _db.Dispose();
            _connection.Dispose();
            File.Delete(_seedPath);
        }
    }
}