using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Models;

namespace Biblioteca.Data; 

public class CsvRow
{
    public string Title { get; set; } = "";
    public string AuthorFirstName { get; set; } = "";
    public string AuthorLastName { get; set; } = "";
    public string Genre { get; set; } = "";
    public decimal Price { get; set; }
    public int Year { get; set; }
    public string Description { get; set; } = "";
}

public static class BulkImport
{
    public static void Run(LibraryContext db, string csvPath)
    {
        if (db.Book.Count() >= 5000) return;          // daca sunt deja multe un mai importa

        var rows = ReadRows(csvPath);       //citeste fisierul

        var rnd = new Random(42);             //face numerele aleatoare sa fie aceleasi la fiecare rulare
        
        var authors = db.Author.AsEnumerable()             //dictionare 
            .GroupBy(a => (a.FirstName, a.LastName))
            .ToDictionary(g => g.Key, g => g.First());
        var genres = db.Genre.AsEnumerable()
            .GroupBy(g => g.Name)
            .ToDictionary(g => g.Key, g => g.First());

        var customers = db.Customer.ToList();
        for (int i = customers.Count; i < 200; i++)
        {
            var c = new Customer
            {
                Name = $"Cititor {i + 1}",
                Adress = $"Strada {i + 1}",
                BirthDate = new DateTime(1970, 1, 1).AddDays(rnd.Next(0, 12000))
            };
            db.Customer.Add(c);
            customers.Add(c);
        }

        var publishers = db.Publisher.ToList();
        for (int i = publishers.Count; i < 20; i++)
        {
            var p = new Publisher { Name = $"Editura {i + 1}" };
            db.Publisher.Add(p);
            publishers.Add(p);
        }

        foreach (var r in rows)
        {
            var key = (r.AuthorFirstName, r.AuthorLastName);
            if (!authors.TryGetValue(key, out var author))
            {
                author = new Author { FirstName = r.AuthorFirstName, LastName = r.AuthorLastName };
                authors[key] = author;
                db.Author.Add(author);
            }
            if (!genres.TryGetValue(r.Genre, out var genre))
            {
                genre = new Genre { Name = r.Genre };
                genres[r.Genre] = genre;
                db.Genre.Add(genre);
            }

            var book = new Book
            {
                Title = r.Title, Year = r.Year, Price = r.Price,
                Description = r.Description, Author = author, Genre = genre
            };
            book.Publishers.Add(publishers[rnd.Next(publishers.Count)]);
            for (int k = rnd.Next(0, 5); k > 0; k--)   // 0-4 comenzi per carte
                book.Orders.Add(new Order
                {
                    Customer = customers[rnd.Next(customers.Count)],
                    OrderDate = DateTime.Today.AddDays(-rnd.Next(0, 730))
                });
            db.Book.Add(book);
        }
        db.SaveChanges();
    }

    private static List<CsvRow> ReadRows(string path)  
    {
        var table = ParseCsv(path).Where(r => r.Count > 1).ToList();
        var h = table[0].Select(x => x.Trim()).ToList();
        int title = h.IndexOf("Title"), fn = h.IndexOf("AuthorFirstName"),
            ln = h.IndexOf("AuthorLastName"), genre = h.IndexOf("Genre"),
            price = h.IndexOf("Price"), year = h.IndexOf("Year"),
            desc = h.IndexOf("Description");

        return table.Skip(1).Select(r => new CsvRow
        {
            Title = r[title],
            AuthorFirstName = r[fn],
            AuthorLastName = r[ln],
            Genre = r[genre],
            Price = decimal.Parse(r[price], CultureInfo.InvariantCulture),
            Year = int.Parse(r[year]),
            Description = r[desc]
        }).ToList();
    }

    private static List<List<string>> ParseCsv(string path) //parcurge textul carecter cu caracter
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var sb = new System.Text.StringBuilder();
        bool inQuotes = false;
        string text = File.ReadAllText(path);

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = false;
                }
                else sb.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { row.Add(sb.ToString()); sb.Clear(); }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(sb.ToString()); sb.Clear();
                rows.Add(row); row = new List<string>();
            }
            else sb.Append(c);
        }
        if (sb.Length > 0 || row.Count > 0) { row.Add(sb.ToString()); rows.Add(row); }
        return rows;
    }
}