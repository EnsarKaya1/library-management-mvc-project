using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using LibraryManagement.Data;

namespace LibraryManagement.Controllers;

public class HomeController : Controller
{
    private readonly LibraryContext _context;

    public HomeController(LibraryContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        var today = DateTime.Today;

        // dashboard summary counts
        ViewBag.BookCount = _context.Books.Count();
        ViewBag.AuthorCount = _context.Authors.Count();
        ViewBag.ActiveCount = _context.Borrowings.Count(br => br.ReturnDate == null);

        // Issue #4
        // only books that are not returned yet and past their due date
        var overdue = _context.Borrowings
            .Include(br => br.Book)
            .Where(br => br.ReturnDate == null && br.DueDate < today)
            .OrderBy(br => br.DueDate)
            .ToList();
        ViewBag.Overdue = overdue;

        // Issue #5
        // sort descending so the most borrowed books come first
        ViewBag.TopBooks = _context.Books
            .Include(b => b.Borrowings)
            .OrderByDescending(b => b.Borrowings.Count)
            .ThenBy(b => b.Title)
            .Take(5)
            .ToList();

        return View();
    }
}