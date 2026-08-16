using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AuthorController : Controller
    {
        private readonly AuthorService _authorService;

        public AuthorController(AuthorService authorService)
        {
            _authorService = authorService;
        }

        public async Task<IActionResult> Index()
            => View(await _authorService.GetAllAuthorsAsync());

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Author author)
        {
            if (await _authorService.AuthorExistsAsync(author.AuthorName))
                ModelState.AddModelError("AuthorName", "Author already exists.");

            if (!ModelState.IsValid) return View(author);

            await _authorService.CreateAuthorAsync(author);
            TempData["Success"] = "Author created successfully.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var author = await _authorService.GetAuthorByIdAsync(id);
            return author == null ? NotFound() : View(author);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Author author)
        {
            if (id != author.AuthorId) return NotFound();

            if (await _authorService.AuthorExistsAsync(author.AuthorName, author.AuthorId))
                ModelState.AddModelError("AuthorName", "Author already exists.");

            if (!ModelState.IsValid) return View(author);

            await _authorService.UpdateAuthorAsync(author);
            TempData["Success"] = "Author updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var author = await _authorService.GetAuthorByIdAsync(id);
            return author == null ? NotFound() : View(author);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _authorService.DeleteAuthorAsync(id);
            TempData["Success"] = "Author deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
