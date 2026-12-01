using LibraryManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibraryManagement.ViewModels;

// holds filtered book list and current search/filter/sort values
public class BookListViewModel
{
    public List<Book> Books { get; set; } = new();

    public string? SearchString { get; set; }
    public int? GenreId { get; set; }
    public int? AuthorId { get; set; }
    public bool OnlyAvailable { get; set; }
    public string? SortOrder { get; set; }

    public SelectList? Genres { get; set; }
    public SelectList? Authors { get; set; }
}