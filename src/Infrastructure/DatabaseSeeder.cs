using Core;
using Infrastructure.Persistence;

namespace Infrastructure;

public static class DatabaseSeeder
{
    public static void Seed(AppDbContext db)
    {
        if (db.Books.Any())
            return;

        db.Books.AddRange(SampleData.Books().Select(b => new BookRow
        {
            Id = b.Id, Isbn = b.Isbn, Title = b.Title, Author = b.Author, Year = b.Year
        }));
        db.Copies.AddRange(SampleData.ReportCopies().Select(c => new CopyRow
        {
            Id = c.Id, Isbn = c.Isbn, IsIssued = c.IsIssued
        }));
        db.SaveChanges();
    }
}