using LibraryManagement.Data;
using LibraryManagement.Models;
using LibraryManagement.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Controllers;

public class BorrowingsController : Controller
{
    private readonly LibraryContext _context;

    public BorrowingsController(LibraryContext context)
    {
        _context = context;
    }

    public IActionResult Index(string? borrower, string? status)
    {
        var today = DateTime.Today;

        IQueryable<Borrowing> query = _context.Borrowings.Include(br => br.Book);

        // search by borrower name
        if (!string.IsNullOrWhiteSpace(borrower))
        {
            var term = borrower.Trim();
            query = query.Where(br => EF.Functions.Like(br.BorrowerName, $"%{term}%"));
        }

        // filter by borrowing status
        query = status switch
        {
            "Active"   => query.Where(br => br.ReturnDate == null && br.DueDate >= today),
            "Overdue"  => query.Where(br => br.ReturnDate == null && br.DueDate < today),
            "Returned" => query.Where(br => br.ReturnDate != null),
            _          => query
        };

        // show unreturned items first, newest on top
        var borrowings = query
            .OrderBy(br => br.ReturnDate != null)
            .ThenByDescending(br => br.BorrowDate)
            .ToList();

        var viewModel = new BorrowingListViewModel
        {
            Borrowings = borrowings,
            Borrower = borrower,
            Status = status
        };

        return View(viewModel);
    }

    [HttpGet]
    public IActionResult Create(int? bookId)
    {
        // pre-select the book if user came from Book Details page
        var model = new BorrowingCreateViewModel
        {
            BookId = bookId
        };

        PopulateBooksDropdown(model);
        return View(model);
    }

    [HttpPost]
    public IActionResult Create(BorrowingCreateViewModel model)
    {
        model.BorrowerName = model.BorrowerName?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(model.BorrowerName))
        {
            ModelState.AddModelError(nameof(model.BorrowerName), "Borrower name is required.");
        }

        Book? book = null;
        if (model.BookId.HasValue)
        {
            book = _context.Books
                .Include(b => b.Borrowings)
                .FirstOrDefault(b => b.Id == model.BookId.Value);

            if (book == null)
            {
                ModelState.AddModelError(nameof(model.BookId), "Selected book was not found.");
            }
            else
            {
                // check if there is any available copy left
                int activeBorrowings = book.Borrowings.Count(br => br.ReturnDate == null);
                int availableCopies = book.TotalCopies - activeBorrowings;

                if (availableCopies <= 0)
                {
                    ModelState.AddModelError(nameof(model.BookId), $"No copies of '{book.Title}' are currently available.");
                }

                // same borrower can't borrow the same book twice without returning it
                if (!string.IsNullOrWhiteSpace(model.BorrowerName))
                {
                    bool alreadyHasActiveBorrowing = book.Borrowings.Any(br => br.ReturnDate == null &&
                        string.Equals(br.BorrowerName.Trim(), model.BorrowerName, StringComparison.OrdinalIgnoreCase));

                    if (alreadyHasActiveBorrowing)
                    {
                        ModelState.AddModelError(nameof(model.BorrowerName),
                            $"{model.BorrowerName} has already borrowed '{book.Title}' and has not returned it yet.");
                    }
                }
            }
        }

        if (!ModelState.IsValid)
        {
            PopulateBooksDropdown(model);
            return View(model);
        }

        // set borrow date to today and due date to 14 days later
        var today = DateTime.Today;
        var borrowing = new Borrowing
        {
            BookId = model.BookId!.Value,
            BorrowerName = model.BorrowerName,
            BorrowDate = today,
            DueDate = today.AddDays(14),
            ReturnDate = null
        };

        _context.Borrowings.Add(borrowing);
        _context.SaveChanges();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Return(int id)
    {
        var borrowing = _context.Borrowings.Find(id);
        if (borrowing == null)
        {
            return NotFound();
        }

        // mark as returned instead of deleting the record
        if (borrowing.ReturnDate == null)
        {
            borrowing.ReturnDate = DateTime.Today;
            _context.SaveChanges();
        }

        return RedirectToAction(nameof(Index));
    }

    // builds the book dropdown with available copy counts
    private void PopulateBooksDropdown(BorrowingCreateViewModel model)
    {
        var books = _context.Books
            .Include(b => b.Borrowings)
            .OrderBy(b => b.Title)
            .ToList()
            .Select(b =>
            {
                int available = b.TotalCopies - b.Borrowings.Count(br => br.ReturnDate == null);
                return new
                {
                    b.Id,
                    DisplayText = $"{b.Title} ({available} / {b.TotalCopies} available)"
                };
            })
            .ToList();

        model.Books = new SelectList(books, "Id", "DisplayText", model.BookId);
    }
}