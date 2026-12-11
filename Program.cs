using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Biblioteca.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<QueryCounter>();
builder.Services.AddDbContext<LibraryContext>((sp, options) =>
    options.UseSqlServer(
            builder.Configuration.GetConnectionString("LibraryContext")
                ?? throw new InvalidOperationException("Connection string 'LibraryContext' not found."),
            sql => sql.CommandTimeout(300))
        .AddInterceptors(sp.GetRequiredService<QueryCounter>()));
builder.Services.AddScoped<BookLoader>();

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LibraryContext>();
    db.Database.Migrate();          // aplică migrările (înlocuiește Update-Database)
    LibrarySeed.Seed(db);
    BulkImport.Run(db, Path.Combine(app.Environment.ContentRootPath, "Data", "carti_10000.csv")); // cod nou
}


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "start",
    pattern: "start",
    defaults: new { controller = "Home", action = "Index" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
