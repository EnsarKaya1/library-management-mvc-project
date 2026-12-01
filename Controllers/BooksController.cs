using LibraryManagement.Data;
using LibraryManagement.Models;
using LibraryManagement.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Controllers;

public class BooksController : Controller
{
    private readonly LibraryContext _context;

    public BooksController(LibraryContext context)
    {
        _context = context;
    }

    public IActionResult Index(string? searchString, int? genreId, int? authorId, bool onlyAvailable = false, string? sortOrder = null)
    {
        // start query with related data loaded
        IQueryable<Book> query = _context.Books.Include(b => b.Author).Include(b => b.Genres).Include(b => b.Borrowings);

        // filter by title (Like is case-insensitive in SQLite)
        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var term = searchString.Trim();
            query = query.Where(b => EF.Functions.Like(b.Title, $"%{term}%"));
        }

        // filter by genre
        if (genreId.HasValue)
        {
            query = query.Where(b => b.Genres.Any(g => g.Id == genreId.Value));
        }

        // filter by author
        if (authorId.HasValue)
        {
            query = query.Where(b => b.AuthorId == authorId.Value);
        }

        // filter by availability (available copies > 0)
        if (onlyAvailable)
        {
            query = query.Where(b => b.TotalCopies > b.Borrowings.Count(br => br.ReturnDate == null));
        }

        // apply sorting
        query = sortOrder switch
        {
            "year_asc"  => query.OrderBy(b => b.PublicationYear).ThenBy(b => b.Title),
            "year_desc" => query.OrderByDescending(b => b.PublicationYear).ThenBy(b => b.Title),
            _           => query.OrderBy(b => b.Title)
        };

        var viewModel = new BookListViewModel
        {
            Books = query.ToList(),
            SearchString = searchString,
            GenreId = genreId,
            AuthorId = authorId,
            OnlyAvailable = onlyAvailable,
            SortOrder = sortOrder,
            Genres = new SelectList(_context.Genres.OrderBy(g => g.Name).ToList(), "Id", "Name", genreId),
            Authors = new SelectList(_context.Authors.OrderBy(a => a.FullName).ToList(), "Id", "FullName", authorId)
        };

        return View(viewModel);
    }

    public IActionResult Details(int id)
    {
        // load author, genres and borrowing history for the details page
        var book = _context.Books
            .Include(b => b.Author)
            .Include(b => b.Genres)
            .Include(b => b.Borrowings)
            .FirstOrDefault(b => b.Id == id);
        
        if (book == null)
        {
            return NotFound();
        }

        return View(book);
    }

    [HttpGet]
    public IActionResult Create()
    {
        var model = new BookFormViewModel();
        PopulateDropdowns(model);
        return View(model);
    }

    [HttpPost]
    public IActionResult Create(BookFormViewModel model)
    {
        // avoid null values before trimming
        model.Title = model.Title?.Trim() ?? "";
        model.ISBN = model.ISBN?.Trim() ?? "";
        model.SelectedGenreIds ??= new List<int>();

        var distinctGenreIds = model.SelectedGenreIds.Distinct().ToList();

        // book must have at least one genre
        if (!distinctGenreIds.Any())
        {
            ModelState.AddModelError(nameof(model.SelectedGenreIds), "Please select at least one genre.");
        }

        // get selected genres from db and verify all ids are valid
        var selectedGenres = _context.Genres.Where(g => distinctGenreIds.Contains(g.Id)).ToList();

        if (selectedGenres.Count != distinctGenreIds.Count)
        {
            ModelState.AddModelError(nameof(model.SelectedGenreIds), "Please select valid genres.");
        }

        // prevent duplicate ISBN
        if (!string.IsNullOrEmpty(model.ISBN) && _context.Books.Any(b => b.ISBN == model.ISBN))
        {
            ModelState.AddModelError(nameof(model.ISBN), "A book with this ISBN already exists.");
        }

        if (!ModelState.IsValid)
        {
            PopulateDropdowns(model);
            return View(model);
        }

        var book = new Book
        {
            Title = model.Title,
            ISBN = model.ISBN,
            PublicationYear = model.PublicationYear,
            TotalCopies = model.TotalCopies,
            AuthorId = model.AuthorId!.Value,
            Genres = selectedGenres
        };

        _context.Books.Add(book);
        _context.SaveChanges();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        // load genres so current selections show up in the form
        var book = _context.Books.Include(b => b.Genres).FirstOrDefault(b => b.Id == id);

        if (book == null)
        {
            return NotFound();
        }

        var model = new BookFormViewModel
        {
            Id = book.Id,
            Title = book.Title,
            ISBN = book.ISBN,
            AuthorId = book.AuthorId,
            PublicationYear = book.PublicationYear,
            TotalCopies = book.TotalCopies,
            SelectedGenreIds = book.Genres.Select(g => g.Id).ToList()
        };

        PopulateDropdowns(model);
        return View(model);
    }

    [HttpPost]
    public IActionResult Edit(BookFormViewModel model)
    {
        var existingBook = _context.Books
            .Include(b => b.Genres)
            .Include(b => b.Borrowings)
            .FirstOrDefault(b => b.Id == model.Id);

        if (existingBook == null)
        {
            return NotFound();
        }

        model.Title = model.Title?.Trim() ?? "";
        model.ISBN = model.ISBN?.Trim() ?? "";
        model.SelectedGenreIds ??= new List<int>();

        var SelectedGenreIds = model.SelectedGenreIds.Distinct().ToList();

        if (!model.SelectedGenreIds.Any())
        {
            ModelState.AddModelError(nameof(model.SelectedGenreIds), "Please select at least one genre.");
        }

        var selectedGenres = _context.Genres.Where(g => SelectedGenreIds.Contains(g.Id)).ToList();

        if(selectedGenres.Count != SelectedGenreIds.Count)
        {
            ModelState.AddModelError(nameof(model.SelectedGenreIds), "Please select valid genres.");
        }

        // check duplicate ISBN, ignore the current book itself
        if (!string.IsNullOrEmpty(model.ISBN) && _context.Books.Any(b => b.ISBN == model.ISBN && b.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.ISBN), "A book with this ISBN already exists.");
        }

        // total copies cannot go below active borrowings
        int activeBorrowings = existingBook.Borrowings.Count(br => br.ReturnDate == null);
        if (model.TotalCopies < activeBorrowings)
        {
            ModelState.AddModelError(
                nameof(model.TotalCopies),
                $"Total copies can't be less than the number of active borrowings ({activeBorrowings}).");
        }

        if (!ModelState.IsValid)
        {
            PopulateDropdowns(model);
            return View(model);
        }

        // update book fields
        existingBook.Title = model.Title;
        existingBook.ISBN = model.ISBN;
        existingBook.PublicationYear = model.PublicationYear;
        existingBook.TotalCopies = model.TotalCopies;
        existingBook.AuthorId = model.AuthorId!.Value;

        // replace old genres with the newly selected ones
        existingBook.Genres.Clear();
        
        existingBook.Genres.AddRange(selectedGenres);

        _context.SaveChanges();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var book = _context.Books.Find(id);
        if (book == null)
        {
           return NotFound(); 
        }

        // do not delete if the book has any borrowing record
        if (_context.Borrowings.Any(br => br.BookId == id))
        {
            TempData["Error"] = $"Can't delete '{book.Title}' because it has borrowing history.";
            return RedirectToAction(nameof(Index));
        }

        // deleting the book automatically removes its BookGenre links
        _context.Books.Remove(book);
        _context.SaveChanges();

        return RedirectToAction(nameof(Index));
    }

    // fills author and genre lists for Create and Edit forms
    private void PopulateDropdowns(BookFormViewModel model)
    {
        model.Authors = new SelectList(
            _context.Authors.OrderBy(a => a.FullName).ToList(),
            "Id",
            "FullName",
            model.AuthorId);

        model.Genres = new MultiSelectList(
            _context.Genres.OrderBy(g => g.Name).ToList(),
            "Id",
            "Name",
            model.SelectedGenreIds);
    }
}