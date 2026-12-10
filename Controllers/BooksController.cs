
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
using System.Diagnostics;

namespace Biblioteca.Controllers
{
    public class BooksController : Controller
    {
        private readonly LibraryContext _context;
        private readonly ILogger<BooksController> _logger;
        private readonly BookLoader _loader;
        private readonly QueryCounter _counter;

        public BooksController(LibraryContext context, ILogger<BooksController> logger,
            BookLoader loader, QueryCounter counter)
        {
            _context = context;
            _logger = logger;
            _loader = loader;
            _counter = counter;
        }
        // GET: Books
        
        public async Task<IActionResult> Index(
            string? sortOrder,
            string? currentFilter,
            string? searchString,
            int? pageNumber)
        {
            ViewData["CurrentSort"] = sortOrder;
            ViewData["TitleSortParm"] = sortOrder == "title" ? "title_desc" : "title";
            ViewData["PriceSortParm"] = sortOrder == "price" ? "price_desc" : "price";
            ViewData["AuthorSortParm"] = sortOrder == "author" ? "author_desc" : "author";

            if (searchString != null)
            {
                pageNumber = 1;
            }
            else
            {
                searchString = currentFilter;
            }

            ViewData["CurrentFilter"] = searchString;

            var books = _context.Book
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                books = books.Where(b => b.Title.Contains(searchString));
            }

            books = sortOrder switch
            {
                "title" => books.OrderBy(b => b.Title),
                "title_desc" => books.OrderByDescending(b => b.Title),
                "price" => books.OrderBy(b => b.Price),
                "price_desc" => books.OrderByDescending(b => b.Price),
                "author" => books.OrderBy(b => b.Author!.LastName).ThenBy(b => b.Author!.FirstName).ThenBy(b => b.Title),
                "author_desc" => books.OrderByDescending(b => b.Author!.LastName).ThenByDescending(b => b.Author!.FirstName).ThenBy(b => b.Title),
                _ => books.OrderByDescending(b => b.Orders.Count())
            };

            var rows = books.Select(b => new BookListItem(
                b.ID,
                b.Title,
                b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
                b.Genre != null ? b.Genre.Name : "",
                b.Price,
                b.Orders.Count()
            ));

            int pageSize = 9;

            _counter.Reset();
            var sw = Stopwatch.StartNew();
            var list = await PaginatedList<BookListItem>.CreateAsync(rows, pageNumber ?? 1, pageSize);
            sw.Stop();

            ViewData["LoadMs"] = sw.Elapsed.TotalMilliseconds;
            ViewData["LoadQueries"] = _counter.Count;

            return View(list);
        }

        // GET: Books/Benchmark
        // GET: Books/Benchmark?strategy=select&runs=3
        public async Task<IActionResult> Benchmark(string? strategy, int runs = 3)
        {
            var results = await _loader.RunBenchmarkAsync(runs, strategy);
            var text = string.Join("\n", results.Select(r =>
                $"{r.Label}: {r.Books} cărți, {r.Ms:F1} ms (medie), {r.Queries} interogări"));
            return Content(text, "text/plain; charset=utf-8");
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
                .Include(b => b.Orders)
                    .ThenInclude(o => o.Customer)
                .AsNoTracking()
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
            ViewData["AuthorID"] = new SelectList(
                _context.Author.OrderBy(a => a.LastName), "ID", "FullName");

            ViewData["GenreID"] = new SelectList(
                _context.Genre.OrderBy(g => g.Name), "ID", "Name");

            return View();
        }

        // POST: Books/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("ID,Title,Year,Price,Description,AuthorID,GenreID")] Book book)
        {
            if (ModelState.IsValid)
            {
                _context.Add(book);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["AuthorID"] = new SelectList(
                _context.Author.OrderBy(a => a.LastName), "ID", "FullName", book.AuthorID);

            ViewData["GenreID"] = new SelectList(
                _context.Genre.OrderBy(g => g.Name), "ID", "Name", book.GenreID);

            return View(book);
        }

        // GET: Books/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Book.FindAsync(id);

            if (book == null)
            {
                return NotFound();
            }

            var vm = new BookEditViewModel
            {
                ID = book.ID,
                Title = book.Title,
                Price = book.Price,
                AuthorID = book.AuthorID,
                GenreID = book.GenreID
            };

            ViewData["AuthorID"] = new SelectList(
                _context.Author.OrderBy(a => a.LastName), "ID", "FullName", vm.AuthorID);

            ViewData["GenreID"] = new SelectList(
                _context.Genre.OrderBy(g => g.Name), "ID", "Name", vm.GenreID);

            return View(vm);
        }

        // POST: Books/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BookEditViewModel vm)
        {
            if (id != vm.ID)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewData["AuthorID"] = new SelectList(
                    _context.Author.OrderBy(a => a.LastName), "ID", "FullName", vm.AuthorID);

                ViewData["GenreID"] = new SelectList(
                    _context.Genre.OrderBy(g => g.Name), "ID", "Name", vm.GenreID);

                return View(vm);
            }

            var book = await _context.Book.FindAsync(id);

            if (book == null)
            {
                return NotFound();
            }

            book.Title = vm.Title;
            book.Price = vm.Price;
            book.AuthorID = vm.AuthorID;
            book.GenreID = vm.GenreID;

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

        private bool BookExists(int id)
        {
            return _context.Book.Any(e => e.ID == id);
        }
    }
}
