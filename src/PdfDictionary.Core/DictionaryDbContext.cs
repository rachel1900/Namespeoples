using Microsoft.EntityFrameworkCore;

namespace PdfDictionary.Core;

/// <summary>
/// EF Core DbContext for the dictionary SQLite database.
/// Default path: ./data/dict.db relative to the application base directory.
/// </summary>
public class DictionaryDbContext : DbContext
{
    public DbSet<DictionaryEntry> Entries { get; set; }

    public string DbPath { get; }

    public DictionaryDbContext(string? dbPath = null)
    {
        if (string.IsNullOrWhiteSpace(dbPath))
        {
            var folder = Path.Combine(AppContext.BaseDirectory, "data");
            Directory.CreateDirectory(folder);
            DbPath = Path.Combine(folder, "dict.db");
        }
        else
        {
            DbPath = dbPath;
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite($"Data Source={DbPath}");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DictionaryEntry>()
            .HasIndex(e => e.HeadwordNormalized);

        modelBuilder.Entity<DictionaryEntry>()
            .HasIndex(e => e.ChineseNormalized);
    }
}
