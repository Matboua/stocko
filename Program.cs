using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    messages.SetAttemptedValueIsInvalidAccessor((_, champ) => $"Valeur invalide pour le champ « {champ} ».");
    messages.SetValueMustBeANumberAccessor(champ => $"Le champ « {champ} » doit être un nombre.");
});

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
app.UseRequestLocalization("fr-FR");
app.UseStaticFiles();
app.MapControllerRoute("default", "{controller=Dashboard}/{action=Index}/{id?}");
app.Run();
