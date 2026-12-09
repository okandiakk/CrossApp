using System.ComponentModel.DataAnnotations;
namespace Web.Contracts;

public sealed class BookModel
{
    public string Id { get; set; } = "";
    [Required(ErrorMessage = "ISBN обов'язковий")][StringLength(32)]
    public string Isbn { get; set; } = "";
    [Required(ErrorMessage = "Назва обов'язкова")][StringLength(300)]
    public string Title { get; set; } = "";
    [StringLength(200)]
    public string? Author { get; set; }
    [Range(0, 3000, ErrorMessage = "Рік від 0 до 3000")]
    public int Year { get; set; }
    public int Copies { get; set; }   // лише для читання, з Api
}