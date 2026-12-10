using System.Data.Common;
using System.Diagnostics;
using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Biblioteca.Data;

// Numără interogările SQL trimise către baza de date
public class QueryCounter : DbCommandInterceptor
{
    private int _count;
    public int Count => _count;
    public void Reset() => Interlocked.Exchange(ref _count, 0);

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Interlocked.Increment(ref _count);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _count);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}

public record LoadResult(string Strategy, int Books, double Ms, int Queries)
{
    public string Label => Strategy switch
    {
        "include" => "C1 (Include)",
        "select" => "C2 (Select)",
        "split" => "C3 (AsSplitQuery)",
        _ => Strategy
    };
}

public class BookLoader
{
    private readonly LibraryContext _db;
    private readonly QueryCounter _counter;

    public static readonly string[] Strategies = { "include", "select", "split" };

    public BookLoader(LibraryContext db, QueryCounter counter)
    {
        _db = db;
        _counter = counter;
    }

    // Încarcă TOATE cărțile cu strategia aleasă și măsoară timpul și interogările
    public async Task<LoadResult> LoadAllAsync(string strategy)
    {
        _counter.Reset();
        var sw = Stopwatch.StartNew();
        int n;

        switch (strategy)
        {
            case "select":
                n = (await _db.Book.AsNoTracking()
                    .Select(b => new BookListItem(
                        b.ID,
                        b.Title,
                        b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
                        b.Genre != null ? b.Genre.Name : "",
                        b.Price,
                        b.Orders.Count()))
                    .ToListAsync()).Count;
                break;

            case "split":
                n = (await _db.Book.AsNoTracking()
                    .Include(b => b.Author)
                    .Include(b => b.Genre)
                    .Include(b => b.Orders)
                    .Include(b => b.Publishers)
                    .AsSplitQuery()
                    .ToListAsync()).Count;
                break;

            default: // include
                n = (await _db.Book.AsNoTracking()
                    .Include(b => b.Author)
                    .Include(b => b.Genre)
                    .Include(b => b.Orders)
                    .Include(b => b.Publishers)
                    .ToListAsync()).Count;
                break;
        }

        sw.Stop();
        return new LoadResult(strategy, n, sw.Elapsed.TotalMilliseconds, _counter.Count);
    }

    // O rulare de încălzire (nu se numără) + 'runs' rulări; se afișează media
    public async Task<List<LoadResult>> RunBenchmarkAsync(int runs = 3, string? only = null)
    {
        var results = new List<LoadResult>();
        foreach (var s in Strategies.Where(x => only == null || x == only))
        {
            await LoadAllAsync(s);

            var times = new List<double>();
            int books = 0, queries = 0;
            for (int i = 0; i < runs; i++)
            {
                var r = await LoadAllAsync(s);
                times.Add(r.Ms);
                books = r.Books;
                queries = r.Queries;
            }

            var res = new LoadResult(s, books, times.Average(), queries);
            Console.WriteLine($"{res.Label}: {res.Books} cărți, {res.Ms:F1} ms (medie din {runs} rulări), {res.Queries} interogări");
            results.Add(res);
        }
        return results;
    }
}