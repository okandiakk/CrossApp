namespace Infrastructure.Persistence;

public sealed class CopyRow
{
    public string Id { get; set; } = "";     // інвентарний номер
    public string Isbn { get; set; } = "";   // зовнішній ключ на Books.Isbn
    public bool IsIssued { get; set; }
    public BookRow Book { get; set; } = null!;
}