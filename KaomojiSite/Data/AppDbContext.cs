using KaomojiSite.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;

namespace KaomojiSite.Data
{
    public class AppDbContext : DbContext, IDataProtectionKeyContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // Lets a derived context (SqlServerAppDbContext) pass its own options type.
        protected AppDbContext(DbContextOptions options) : base(options) { }

        //row for each category and kaomoji

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Kaomoji> Kaomojis => Set<Kaomoji>();

        // Table that holds ASP.NET's security keys, so they survive restarts.
        public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Category>(e =>
            {
                e.Property(c => c.Name).HasMaxLength(50).IsRequired();
                e.Property(c => c.Slug).HasMaxLength(50).IsRequired();
                e.Property(c => c.Description).HasMaxLength(500);
                e.HasIndex(c => c.Slug).IsUnique();
            });

            modelBuilder.Entity<Kaomoji>(e =>
            {
                e.Property(k => k.Text).HasMaxLength(100).IsRequired();
                e.Property(k => k.Tags).HasMaxLength(200);
                // Store the enum as readable text ("Approved") rather than a number.
                e.Property(k => k.Status).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(k => k.Text).IsUnique();

                // One category has many kaomoji. Deleting a category deletes its faces.
                e.HasOne(k => k.Category)
                 .WithMany(c => c.Kaomojis)
                 .HasForeignKey(k => k.CategoryId)
                 .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
