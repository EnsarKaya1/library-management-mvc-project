using LibraryManagement.Data;
using LibraryManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Controllers;

public class AuthorsController : Controller
{
    private readonly LibraryContext _context;

    public AuthorsController(LibraryContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        // Issue #2
        // include books so we can show each author's book count
        var authors = _context.Authors.Include(a => a.Books).OrderBy(a => a.FullName).ToList();

        return View(authors);
    }

    public IActionResult Create() => View();

    [HttpPost]
    public IActionResult Create(Author author)
    {
        author.FullName = author.FullName?.Trim() ?? "";

        if (!ModelState.IsValid) return View(author);

        _context.Authors.Add(author);
        _context.SaveChanges();
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var author = _context.Authors.Find(id);
        if (author == null) return NotFound();
        return View(author);
    }

    [HttpPost]
    public IActionResult Edit(Author author)
    {
        author.FullName = author.FullName?.Trim() ?? "";

        if (!ModelState.IsValid)
        {
            return View(author);
        }

        // get the tracked author from db and update only the name
        var existingAuthor = _context.Authors.Find(author.Id);
        if(existingAuthor == null)
        {
            return NotFound();
        }

        existingAuthor.FullName = author.FullName;
        _context.SaveChanges();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var author = _context.Authors.Find(id);
        if (author == null)
        {
            return NotFound();
        }

        // Issue #3
        // stop delete if the author still has books (Restrict rule)
        if(_context.Books.Any(b => b.AuthorId == id))
        {
            TempData["Error"] = $"Can't delete '{author.FullName}'. Because this author has books in the library.";
            return RedirectToAction(nameof(Index));
        }

        _context.Authors.Remove(author);
        _context.SaveChanges();
        return RedirectToAction(nameof(Index));
    }
}