using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfBookStore(AppDbContext db) : IBookStore
{
    // Відновлення сутності лише через фабрику: інваріанти перевіряються й для даних з БД.
    private static Book ToDomain(BookRow row) => Book.Create(row.Id, row.Isbn, row.Title, row.Year, row.Author);

    private static BookRow ToRow(Book b) => new()
    {
        Id = b.Id, Isbn = b.Isbn, Title = b.Title, Author = b.Author, Year = b.Year
    };

    public IReadOnlyList<Book> List() =>
        db.Books.AsNoTracking().OrderBy(b => b.Title).ThenBy(b => b.Id)
            .AsEnumerable().Select(ToDomain).ToList();

    public Book? GetById(string id) =>
        db.Books.AsNoTracking().SingleOrDefault(b => b.Id == id) is { } row ? ToDomain(row) : null;

    public void Add(Book item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (db.Books.Any(b => b.Id == item.Id))
            throw new DomainException($"Книга з id={item.Id} уже існує.");
        EnsureIsbnIsFree(item);

        db.Books.Add(ToRow(item));
        Save(item);
    }

    public void Update(Book item)
    {
        ArgumentNullException.ThrowIfNull(item);
        BookRow row = db.Books.SingleOrDefault(b => b.Id == item.Id)
            ?? throw new DomainException($"Книги з id={item.Id} немає.");

        bool isbnChanged = !string.Equals(row.Isbn, item.Isbn, StringComparison.Ordinal);
        if (isbnChanged)
        {
            // ISBN є ключем, на який посилаються примірники: змінювати його не можна, поки вони існують.
            if (db.Copies.Any(c => c.Isbn == row.Isbn))
                throw new DomainException(
                    $"Не можна змінити ISBN книги {item.Id}: для видання {row.Isbn} існують примірники.");

            EnsureIsbnIsFree(item);

            // EF не дозволяє змінити ключ: замінюємо рядок в одній транзакції.
            using var transaction = db.Database.BeginTransaction();
            db.Books.Remove(row);
            db.SaveChanges();
            db.Books.Add(ToRow(item));
            Save(item);
            transaction.Commit();
            return;
        }

        row.Title = item.Title;
        row.Author = item.Author;
        row.Year = item.Year;
        Save(item);
    }

    public bool Remove(string id)
    {
        BookRow? row = db.Books.SingleOrDefault(b => b.Id == id);
        if (row is null)
            return false;

        db.Books.Remove(row); // примірники видалить каскад на рівні БД
        db.SaveChanges();
        return true;
    }

    private void Save(Book item)
    {
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when (DbErrors.IsConstraintViolation(ex))
        {
            db.ChangeTracker.Clear();
            throw new DomainException(
                $"Не вдалося зберегти книгу {item.Id}: id чи ISBN {item.Isbn} уже зайняті, " +
                "або для змінюваного ISBN існують примірники.", ex);
        }
    }

    // ISBN порівнюємо за цифрами (з дефісами й без вони однакові).
    private void EnsureIsbnIsFree(Book item)
    {
        string digits = Digits(item.Isbn);
        bool taken = db.Books.AsNoTracking()
            .Where(b => b.Id != item.Id)
            .Select(b => b.Isbn)
            .AsEnumerable()
            .Any(isbn => Digits(isbn) == digits);

        if (taken)
            throw new DomainException($"Видання з ISBN {item.Isbn} уже існує.");
    }

    private static string Digits(string isbn) => new(isbn.Where(char.IsDigit).ToArray());
}