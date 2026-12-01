using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibraryManagement.ViewModels;

// used for the new borrowing form
public class BorrowingCreateViewModel
{
    [Display(Name = "Book")]
    [Required(ErrorMessage = "Please select a book.")]
    public int? BookId { get; set; }

    [Display(Name = "Borrower Name")]
    [Required(ErrorMessage = "Borrower name is required.")]
    public string BorrowerName { get; set; } = "";

    public SelectList? Books { get; set; }
}