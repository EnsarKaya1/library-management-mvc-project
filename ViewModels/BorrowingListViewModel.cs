using LibraryManagement.Models;

namespace LibraryManagement.ViewModels;

// holds borrowing list and current filter values
public class BorrowingListViewModel
{
    public List<Borrowing> Borrowings { get; set; } = new();

    public string? Borrower { get; set; }
    public string? Status { get; set; }
}