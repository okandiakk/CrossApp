using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<BookRow> Books => Set<BookRow>();
    public DbSet<CopyRow> Copies => Set<CopyRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var book = modelBuilder.Entity<BookRow>();
        book.HasKey(b => b.Id);
        // NOCASE: id порівнюються без урахування регістру, як у сховищі в пам'яті
        book.Property(b => b.Id).HasMaxLength(32).UseCollation("NOCASE");
        book.Property(b => b.Isbn).IsRequired().HasMaxLength(20);
        book.Property(b => b.Title).IsRequired().HasMaxLength(200);
        book.Property(b => b.Author).HasMaxLength(100);
        book.Property(b => b.Year).IsRequired();
        book.HasAlternateKey(b => b.Isbn);   // унікальний ISBN, на який посилаються примірники

        var copy = modelBuilder.Entity<CopyRow>();
        copy.HasKey(c => c.Id);
        copy.Property(c => c.Id).HasMaxLength(32).UseCollation("NOCASE");
        copy.Property(c => c.Isbn).IsRequired().HasMaxLength(20);
        copy.Property(c => c.IsIssued).IsRequired();

        // 1:N: одне видання, багато примірників; FK за ISBN; видалення видання видаляє примірники
        book.HasMany(b => b.Copies).WithOne(c => c.Book)
            .HasForeignKey(c => c.Isbn).HasPrincipalKey(b => b.Isbn)
            .OnDelete(DeleteBehavior.Cascade);
    }
}