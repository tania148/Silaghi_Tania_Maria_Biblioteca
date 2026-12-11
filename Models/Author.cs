namespace Biblioteca.Models;
using System.ComponentModel.DataAnnotations;
public class Author
{
    public int ID { get; set; }
    [StringLength(100)]
    public string FirstName { get; set; } = "";
    [StringLength(100)]
    public string LastName { get; set; } = "";
    public string FullName => $"{FirstName} {LastName}";   // nemapată la bd
    public ICollection<Book> Books { get; set; } = [];
}
