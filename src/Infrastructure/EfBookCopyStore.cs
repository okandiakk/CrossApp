using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfBookCopyStore(AppDbContext db) : IBookCopyStore
{
    private static BookCopy ToDomain(CopyRow row) => BookCopy.Create(row.Id, row.Isbn, row.IsIssued);

    private static CopyRow ToRow(BookCopy c) => new() { Id = c.Id, Isbn = c.Isbn, IsIssued = c.IsIssued };

    public IReadOnlyList<BookCopy> List() =>
        db.Copies.AsNoTracking().OrderBy(c => c.Id).AsEnumerable().Select(ToDomain).ToList();

    public BookCopy? GetById(string id) =>
        db.Copies.AsNoTracking().SingleOrDefault(c => c.Id == id) is { } row ? ToDomain(row) : null;

    public void Add(BookCopy item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (db.Copies.Any(c => c.Id == item.Id))
            throw new DomainException($"Примірник з id={item.Id} уже існує.");
        if (!db.Books.Any(b => b.Isbn == item.Isbn))
            throw new DomainException($"Немає видання з ISBN {item.Isbn}: спершу додайте книгу.");

        db.Copies.Add(ToRow(item));
        db.SaveChanges();
    }

    public void Update(BookCopy item)
    {
        ArgumentNullException.ThrowIfNull(item);
        CopyRow row = db.Copies.SingleOrDefault(c => c.Id == item.Id)
                      ?? throw new DomainException($"Примірника з id={item.Id} немає.");
        if (!db.Books.Any(b => b.Isbn == item.Isbn))
            throw new DomainException($"Немає видання з ISBN {item.Isbn}.");

        row.Isbn = item.Isbn;
        row.IsIssued = item.IsIssued;
        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        CopyRow? row = db.Copies.SingleOrDefault(c => c.Id == id);
        if (row is null)
            return false;

        db.Copies.Remove(row);
        db.SaveChanges();
        return true;
    }
}