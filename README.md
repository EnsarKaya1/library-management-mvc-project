# Library Management System – ASP.NET Core MVC & EF Core

An **ASP.NET Core 10.0 MVC** web application backed by **Entity Framework Core** and **SQLite** for managing books, authors, genres, and library borrowing workflows.

Developed for the **Web Programming** course.

## ✨ Features

- **Dashboard (`/Home/Index`):** Displays library statistics, active overdue borrowings, and the Top 5 Most Borrowed books.
- **Books Management (`/Books`):**
  - Search by title (case-insensitive `EF.Functions.Like`), filter by genre, author, and real-time copy availability, and sort by title or publication year.
  - Full CRUD (`Create`, `Edit`, `Details`, `Delete`) with many-to-many **Genre** selection, unique **ISBN** validation, and borrowing history per book.
- **Authors Management (`/Authors`):** Create, edit, list authors with book counts, and safely guard deletion (`DeleteBehavior.Restrict`) when an author still has books.
- **Borrowings Workflow (`/Borrowings`):**
  - Filter borrowing records by borrower name and status (`Active`, `Overdue`, `Returned`).
  - Borrow available copies (with copy-availability validation) and mark active borrowings as returned.
- **Automatic Database Migration & Seeding:** Applies EF Core migrations and seeds sample authors, genres, books, and borrowings on startup (`SeedData.Initialize`).

## 🗄️ Data Model (Entity Framework Core + SQLite)

```mermaid
erDiagram
    AUTHOR ||--o{ BOOK : writes
    BOOK }o--o{ GENRE : categorized_as
    BOOK ||--o{ BORROWING : borrowed_in

    AUTHOR {
        int Id PK
        string FullName
    }
    BOOK {
        int Id PK
        string Title
        string ISBN UK
        int PublicationYear
        int TotalCopies
        int AuthorId FK
    }
    GENRE {
        int Id PK
        string Name
    }
    BORROWING {
        int Id PK
        int BookId FK
        string BorrowerName
        DateTime BorrowDate
        DateTime DueDate
        DateTime ReturnDate
    }
```

## ▶️ Prerequisites & Run

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download). No external database server is needed—SQLite creates and seeds `library.db` automatically on first launch.

```bash
dotnet restore
dotnet run
```

Then open the local URL shown in the console (e.g., `http://localhost:5123`) in your browser.

---

## 🐛 Bug Reports & Fixes Log

Below is the root-cause analysis and resolution log from diagnosing issues in the initial codebase:

### Issue #1: Application does not start

- **Problem:** The application crashes during startup when running `dotnet run` with a fresh database, and no page opens.
- **Cause:** In `Data/SeedData.cs` (`Initialize` method), the books "1984" and "Semaver" have the same ISBN (`9780000000011`). Since `ISBN` is configured as a unique index in `Data/LibraryContext.cs`, `SaveChanges()` throws a unique constraint violation during the initial seed operation.
- **Fix:** Changed the ISBN of "Semaver" in `Data/SeedData.cs` from `9780000000011` to `9780000000134`.

### Issue #2: Authors seem to have no books

- **Problem:** On the Authors page, every author displays 0 books, even when they have books in the database.
- **Cause:** In `Controllers/AuthorsController.cs` (`Index` method), authors were loaded without including their related `Books` collection. As a result, `a.Books.Count` displayed 0.
- **Fix:** Added `.Include(a => a.Books)` to the authors query in `AuthorsController.Index()`.

### Issue #3: Error page when deleting an author

- **Problem:** Attempting to delete an author who has books displays a technical error page instead of a clear error message.
- **Cause:** In `Data/LibraryContext.cs`, the Author-Book relationship uses `DeleteBehavior.Restrict`. However, `Controllers/AuthorsController.cs` (`Delete` method) did not check whether the author had related books before attempting deletion. Consequently, `SaveChanges()` threw a `DbUpdateException`.
- **Fix:** Added a check using `_context.Books.Any(b => b.AuthorId == id)` in `AuthorsController.Delete()`. If the author has books, an error message is stored in `TempData["Error"]` and the user is redirected back to the Authors page.

### Issue #4: Too many overdue borrowings

- **Problem:** Almost all borrowings appear as overdue on the Dashboard, including books that were returned a long time ago.
- **Cause:** In `Controllers/HomeController.cs` (`Index` method), the overdue query checked only `br.DueDate < today` and did not check whether the borrowing had already been returned.
- **Fix:** Added `br.ReturnDate == null` to the `Where` condition in `HomeController.Index()`, ensuring that only unreturned borrowings past their due date are listed.

### Issue #5: Wrong "most borrowed" list

- **Problem:** The "Top 5 Most Borrowed" list on the Dashboard displays books with no borrowing records instead of the most frequently borrowed books.
- **Cause:** In `Controllers/HomeController.cs` (`Index` method), `ViewBag.TopBooks` used `OrderBy(b => b.Borrowings.Count)`, sorting books in ascending order and placing the least borrowed books first.
- **Fix:** Changed `OrderBy` to `OrderByDescending(b => b.Borrowings.Count)` and added `.ThenBy(b => b.Title)` to display the most borrowed books first and sort ties alphabetically.

### Issue #6: Negative available copies for "1984"

- **Problem:** The book "1984" displays `-1 / 1` available copies on the Books page and Dashboard.
- **Cause:** In `Data/SeedData.cs` (`Initialize` method), "1984" had `TotalCopies = 1`, but it had two active borrowing records belonging to Ayşe and Can (`ReturnDate == null`).
- **Fix:** Changed the `TotalCopies` value of "1984" in `Data/SeedData.cs` from `1` to `3`. This results in one available copy out of three total copies (`1 / 3`).

---

## 👤 Author

**Ensar Kaya** – [@EnsarKaya1](https://github.com/EnsarKaya1)
