using Core;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

public sealed class EfStoreTests : IDisposable
{
    // БД в пам'яті живе, доки відкрите з'єднання; Foreign Keys=True вмикає каскад і обмеження
    private readonly SqliteConnection _connection = new("Data Source=:memory:;Foreign Keys=True");

    public EfStoreTests()
    {
        _connection.Open();
        using AppDbContext db = NewContext();
        db.Database.Migrate(); // перевіряє і саму міграцію
    }

    public void Dispose() => _connection.Dispose();

    private AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    // Кожна дія отримує власний контекст, як окремий HTTP-запит.
    private void Do(Action<AppDbContext> action)
    {
        using AppDbContext db = NewContext();
        action(db);
    }

    private T Get<T>(Func<AppDbContext, T> func)
    {
        using AppDbContext db = NewContext();
        return func(db);
    }

    private static Book NewBook(string id = "B-1", string isbn = "978-966-03-1234-5") =>
        Book.Create(id, isbn, "Кобзар", 1840, "Тарас Шевченко");

    [Fact]
    public void Add_ThenReadWithNewContext_RestoresBookThroughDomainFactory()
    {
        Do(db => new EfBookStore(db).Add(NewBook()));

        Book? loaded = Get(db => new EfBookStore(db).GetById("b-1")); // інший регістр id

        Assert.NotNull(loaded);
        Assert.Equal("Кобзар", loaded.Title);
    }

    [Fact]
    public void Add_SameIsbnWithoutHyphens_ThrowsDomainException()
    {
        Do(db => new EfBookStore(db).Add(NewBook()));

        Assert.Throws<DomainException>(() =>
            Do(db => new EfBookStore(db).Add(NewBook("B-2", "9789660312345"))));
    }

    [Fact]
    public void Add_SameIdInAnotherCase_ThrowsDomainException()
    {
        Do(db => new EfBookStore(db).Add(NewBook()));

        Assert.Throws<DomainException>(() =>
            Do(db => new EfBookStore(db).Add(NewBook("b-1", "978-617-12-5678-9"))));
    }

    [Fact]
    public void Update_PersistsChangedFields()
    {
        Do(db => new EfBookStore(db).Add(NewBook()));

        Do(db => new EfBookStore(db).Update(
            Book.Create("B-1", "978-966-03-1234-5", "Кобзар (2-ге видання)", 1860, "Тарас Шевченко")));

        Book? loaded = Get(db => new EfBookStore(db).GetById("B-1"));
        Assert.Equal("Кобзар (2-ге видання)", loaded!.Title);
        Assert.Equal(1860, loaded.Year);
    }

    [Fact]
    public void Remove_BookWithCopies_RemovesCopiesByCascade()
    {
        Do(db => new EfBookStore(db).Add(NewBook()));
        Do(db => new EfBookCopyStore(db).Add(BookCopy.Create("C-1", "978-966-03-1234-5")));
        Assert.Single(Get(db => new EfBookCopyStore(db).List()));

        bool removed = Get(db => new EfBookStore(db).Remove("B-1"));

        Assert.True(removed);
        Assert.Empty(Get(db => new EfBookCopyStore(db).List()));
    }

    [Fact]
    public void AddCopy_ForUnknownIsbn_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Do(db => new EfBookCopyStore(db).Add(BookCopy.Create("C-1", "978-966-03-1234-5"))));
    }

    [Fact]
    public void Update_IsbnOfBookThatHasCopies_ThrowsDomainException()
    {
        Do(db => new EfBookStore(db).Add(NewBook()));
        Do(db => new EfBookCopyStore(db).Add(BookCopy.Create("C-1", "978-966-03-1234-5")));

        Assert.Throws<DomainException>(() =>
            Do(db => new EfBookStore(db).Update(NewBook("B-1", "978-617-12-5678-9"))));
    }
}