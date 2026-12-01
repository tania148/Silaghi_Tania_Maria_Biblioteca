using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.Extensions.Logging;

namespace Biblioteca.Controllers
{
    public class BooksController : Controller
    {
        private readonly LibraryContext _context;
        private readonly ILogger<BooksController> _logger;

        public BooksController(LibraryContext context, ILogger<BooksController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Books
        
public async Task<IActionResult> Index()
{
    var sw = System.Diagnostics.Stopwatch.StartNew();

    var rows = await _context.Book
        .Select(b => new BookRow(
            b.Title,
            b.Author!.FirstName + " " + b.Author.LastName,
            b.Orders.Count
        ))
        .ToListAsync();

    _logger.LogInformation("Index: {Ms} ms", sw.ElapsedMilliseconds);

    return View(rows);
}
        // GET: Books/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Book
                .Include(b => b.Author)
                .Include(b => b.Genre)
                .FirstOrDefaultAsync(m => m.ID == id);
            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        // GET: Books/Create
        public IActionResult Create()
        {
            ViewData["AuthorID"] = new SelectList(_context.Author, "ID", "ID");
            ViewData["GenreID"] = new SelectList(_context.Genre, "ID", "ID");
            return View();
        }

        // POST: Books/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ID,Title,Year,Price,Description,AuthorID,GenreID")] Book book)
        {
            if (ModelState.IsValid)
            {
                _context.Add(book);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["AuthorID"] = new SelectList(_context.Author, "ID", "ID", book.AuthorID);
            ViewData["GenreID"] = new SelectList(_context.Genre, "ID", "ID", book.GenreID);
            return View(book);
        }

        // GET: Books/Edit/5
        public async Task<IActionResult> Edit(int? id)
{
    if (id == null) return NotFound();

    var book = await _context.Book.FindAsync(id);
    if (book == null) return NotFound();

    var vm = new BookEditViewModel
    {
        ID = book.ID,
        Title = book.Title,
        Price = book.Price,
        AuthorID = book.AuthorID,
        GenreID = book.GenreID
    };

    ViewData["AuthorID"] = new SelectList(_context.Author, "ID", "ID", vm.AuthorID);
    ViewData["GenreID"] = new SelectList(_context.Genre, "ID", "ID", vm.GenreID);

    return View(vm);
}

        // POST: Books/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken]
public async Task<IActionResult> Edit(int id,
    [Bind("ID,Title,Price,AuthorID,GenreID")] Book book)
{
    if (id != book.ID) return NotFound();

    _context.Update(book);
    await _context.SaveChangesAsync();

    return RedirectToAction(nameof(Index));
}

        // GET: Books/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Book
                .Include(b => b.Author)
                .Include(b => b.Genre)
                .FirstOrDefaultAsync(m => m.ID == id);
            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        // POST: Books/Delete/5
        // POST: Books/Edit/5
[HttpPost, ValidateAntiForgeryToken]
public async Task<IActionResult> Edit(int id, BookEditViewModel vm)
{
    if (id != vm.ID) return NotFound();

    if (!ModelState.IsValid) return View(vm);

    var book = await _context.Book.FindAsync(id);
    if (book is null) return NotFound();

    book.Title = vm.Title;
    book.Price = vm.Price;
    book.AuthorID = vm.AuthorID;
    book.GenreID = vm.GenreID;

    await _context.SaveChangesAsync();
    return RedirectToAction(nameof(Index));
}

        private bool BookExists(int id)
        {
            return _context.Book.Any(e => e.ID == id);
        }
    }
}
