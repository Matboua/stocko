using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();

if (args.Contains("--test-db"))
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("La connexion DefaultConnection est absente.");
    using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();
    Console.WriteLine($"Connexion réussie à {connection.Database}.");
    return;
}

var app = builder.Build();
app.MapDefaultControllerRoute();
app.Run();
