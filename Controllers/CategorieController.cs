using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Stocko.Models;

namespace Stocko.Controllers;

public class CategorieController(IConfiguration configuration) : Controller
{
    private readonly string connexion = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("La connexion DefaultConnection est absente.");

    public IActionResult Index()
    {
        var categories = new List<Categorie>();
        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("SELECT Id, Nom FROM dbo.Categorie ORDER BY Nom", cn);
        cn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
            categories.Add(new Categorie { Id = reader.GetInt32(0), Nom = reader.GetString(1) });

        return View(categories);
    }

    private IActionResult Afficher(int id)
    {
        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("SELECT Nom FROM dbo.Categorie WHERE Id = @Id", cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        if (cmd.ExecuteScalar() is not string nom)
            return NotFound();

        return View(new Categorie { Id = id, Nom = nom });
    }

    public IActionResult Details(int id) => Afficher(id);

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(Categorie categorie)
    {
        if (!ModelState.IsValid)
            return View(categorie);

        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("INSERT INTO dbo.Categorie (Nom) VALUES (@Nom)", cn);
        cmd.Parameters.AddWithValue("@Nom", categorie.Nom);
        cn.Open();
        cmd.ExecuteNonQuery();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(int id) => Afficher(id);

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(int id, Categorie categorie)
    {
        if (id != categorie.Id)
            return BadRequest();
        if (!ModelState.IsValid)
            return View(categorie);

        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("UPDATE dbo.Categorie SET Nom = @Nom WHERE Id = @Id", cn);
        cmd.Parameters.AddWithValue("@Nom", categorie.Nom);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        if (cmd.ExecuteNonQuery() == 0)
            return NotFound();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Delete(int id) => Afficher(id);

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("DELETE FROM dbo.Categorie WHERE Id = @Id", cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        try
        {
            if (cmd.ExecuteNonQuery() == 0)
                return NotFound();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            TempData["Erreur"] = "Impossible de supprimer cette catégorie car elle contient des produits.";
        }
        return RedirectToAction(nameof(Index));
    }
}
