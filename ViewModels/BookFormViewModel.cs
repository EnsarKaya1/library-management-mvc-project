using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibraryManagement.ViewModels;

// used for creating and editing books with author and multi-genre selection
public class BookFormViewModel
{
    public int Id {get; set;}

    [Required]
    public string Title {get; set;} = "";

    [Required]
    public string ISBN {get; set;} = "";

    [Display(Name = "Author")]
    [Required(ErrorMessage = "Please select an author!")]
    public int? AuthorId {get; set;}

    [Display(Name = "Genres")]
    public List<int> SelectedGenreIds {get; set;} = new();
    
    [Display(Name = "PublicationYear")]
    [Range(1, 2100, ErrorMessage = "Please enter a valid publication year.")]
    public int PublicationYear {get; set;}

    [Display(Name = "TotalCopies")]
    [Range(1, 1000, ErrorMessage = "Total copies must be at least 1.")]
    public int TotalCopies {get; set;} = 1;

    public SelectList? Authors {get; set;}
    public MultiSelectList? Genres {get; set;}
}