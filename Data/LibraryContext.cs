
using Microsoft.EntityFrameworkCore;
using Biblioteca.Models;

public class LibraryContext : DbContext
{
    public LibraryContext(DbContextOptions<LibraryContext> options)
        : base(options)
    {
    }

    public DbSet<Book> Book { get; set; } = default!;
    public DbSet<Genre> Genre { get; set; } = default!;
}
