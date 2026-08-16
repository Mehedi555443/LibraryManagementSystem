using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using LibraryManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibraryManagementSystem.Controllers
{
    [Authorize]
    public class BookController : Controller
    {
        private readonly BookService _bookService;
        private readonly AuthorService _authorService;
        private readonly CategoryService _categoryService;

        public BookController(
            BookService bookService,
            AuthorService authorService,
            CategoryService categoryService)
        {
            _bookService = bookService;
            _authorService = authorService;
            _categoryService = categoryService;
        }

        // GET: /Book
        public async Task<IActionResult> Index(string? search = null)
        {
            var books = await _bookService.GetAllBooksAsync();
            if (!string.IsNullOrWhiteSpace(search))
                books = books.Where(b =>
                    b.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    b.ISBN.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (b.Author?.AuthorName?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (b.Category?.CategoryName?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                ).ToList();
            ViewBag.Search = search;
            return View(books);
        }

        // ── Create ──────────────────────────────────────────────

        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Create()
            => View(await BuildBookViewModelAsync(new BookViewModel()));

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Create(BookViewModel model)
        {
            if (await _bookService.ISBNExistsAsync(model.ISBN))
                ModelState.AddModelError("ISBN", "ISBN already exists.");

            if (!ModelState.IsValid)
                return View(await BuildBookViewModelAsync(model));

            string? fileName = await SaveCoverImageAsync(model.CoverImage);

            var book = new Book
            {
                Title = model.Title,
                ISBN = model.ISBN,
                AuthorId = model.AuthorId,
                CategoryId = model.CategoryId,
                Description = model.Description,
                Keywords = model.Keywords,
                CoverImage = fileName,
                TotalCopies = model.TotalCopies,
                AvailableCopies = model.TotalCopies,
                ShelfLocation = model.ShelfLocation,
                Status = model.Status,
                CreatedAt = DateTime.UtcNow
            };

            await _bookService.CreateBookAsync(book);
            TempData["Success"] = "Book added successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ── Edit ────────────────────────────────────────────────

        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Edit(int id)
        {
            var book = await _bookService.GetBookByIdAsync(id);
            if (book == null) return NotFound();

            var model = new BookViewModel
            {
                BookId = book.BookId,
                Title = book.Title,
                ISBN = book.ISBN,
                AuthorId = book.AuthorId,
                CategoryId = book.CategoryId,
                Description = book.Description,
                Keywords = book.Keywords,
                TotalCopies = book.TotalCopies,
                ShelfLocation = book.ShelfLocation,
                Status = book.Status
            };

            return View(await BuildBookViewModelAsync(model));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Edit(int id, BookViewModel model)
        {
            if (id != model.BookId) return NotFound();

            if (await _bookService.ISBNExistsAsync(model.ISBN, model.BookId))
                ModelState.AddModelError("ISBN", "ISBN already exists.");

            if (!ModelState.IsValid)
                return View(await BuildBookViewModelAsync(model));

            var existingBook = await _bookService.GetBookByIdAsync(model.BookId);
            if (existingBook == null) return NotFound();

            string? newFileName = null;
            if (model.CoverImage != null)
                newFileName = await SaveCoverImageAsync(model.CoverImage);

            var book = new Book
            {
                BookId = model.BookId,
                Title = model.Title,
                ISBN = model.ISBN,
                AuthorId = model.AuthorId,
                CategoryId = model.CategoryId,
                Description = model.Description,
                Keywords = model.Keywords,
                CoverImage = newFileName ?? existingBook.CoverImage,
                TotalCopies = model.TotalCopies,
                ShelfLocation = model.ShelfLocation,
                Status = model.Status
            };

            var error = await _bookService.UpdateBookAsync(book);
            if (!string.IsNullOrEmpty(error))
            {
                ModelState.AddModelError("", error);
                return View(await BuildBookViewModelAsync(model));
            }

            TempData["Success"] = "Book updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ── Delete ──────────────────────────────────────────────

        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Delete(int id)
        {
            var book = await _bookService.GetBookByIdAsync(id);
            return book == null ? NotFound() : View(book);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var book = await _bookService.GetBookByIdAsync(id);
            if (book != null && !string.IsNullOrEmpty(book.CoverImage))
            {
                var imagePath = Path.Combine(
                    Directory.GetCurrentDirectory(), "wwwroot/images/books", book.CoverImage);
                if (System.IO.File.Exists(imagePath))
                    System.IO.File.Delete(imagePath);
            }

            await _bookService.DeleteBookAsync(id);
            TempData["Success"] = "Book deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ── Details / Browse ────────────────────────────────────

        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var book = await _bookService.GetBookByIdAsync(id);
            return book == null ? NotFound() : View(book);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Browse(string? search, int? categoryId)
        {
            var books = await _bookService.BrowseBooksAsync(search, categoryId);
            ViewBag.Categories = await _categoryService.GetAllCategoriesAsync();
            return View(books);
        }

        // ── Helpers ─────────────────────────────────────────────

        private async Task<BookViewModel> BuildBookViewModelAsync(BookViewModel model)
        {
            model.Authors = (await _authorService.GetAllAuthorsAsync())
                .Select(a => new SelectListItem { Value = a.AuthorId.ToString(), Text = a.AuthorName })
                .ToList();

            model.Categories = (await _categoryService.GetAllCategoriesAsync())
                .Select(c => new SelectListItem { Value = c.CategoryId.ToString(), Text = c.CategoryName })
                .ToList();

            return model;
        }

        private static async Task<string?> SaveCoverImageAsync(IFormFile? file)
        {
            if (file == null) return null;

            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(
                Directory.GetCurrentDirectory(), "wwwroot/images/books", fileName);

            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);
            return fileName;
        }
    }
}
