using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Stocko.Models;

namespace Stocko.Controllers;

public class FournisseurController(IConfiguration configuration) : Controller
{
    private readonly string connexion = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("La connexion DefaultConnection est absente.");

    private static Fournisseur Lire(SqlDataReader reader) => new Fournisseur
    {
        Id = reader.GetInt32(0),
        Nom = reader.GetString(1),
        Telephone = reader.GetString(2),
        Email = reader.GetString(3)
    };

    public IActionResult Index()
    {
        var fournisseurs = new List<Fournisseur>();
        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("SELECT Id, Nom, Telephone, Email FROM dbo.Fournisseur ORDER BY Nom", cn);
        cn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
            fournisseurs.Add(Lire(reader));

        return View(fournisseurs);
    }

    private IActionResult Afficher(int id)
    {
        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("SELECT Id, Nom, Telephone, Email FROM dbo.Fournisseur WHERE Id = @Id", cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        return reader.Read() ? View(Lire(reader)) : NotFound();
    }

    public IActionResult Details(int id) => Afficher(id);

    [HttpGet]
    public IActionResult Create() => View();

    private static void AjouterParametres(SqlCommand cmd, Fournisseur fournisseur)
    {
        cmd.Parameters.AddWithValue("@Nom", fournisseur.Nom);
        cmd.Parameters.AddWithValue("@Telephone", fournisseur.Telephone);
        cmd.Parameters.AddWithValue("@Email", fournisseur.Email);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(Fournisseur fournisseur)
    {
        if (!ModelState.IsValid)
            return View(fournisseur);

        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("""
            INSERT INTO dbo.Fournisseur (Nom, Telephone, Email)
            VALUES (@Nom, @Telephone, @Email)
            """, cn);
        AjouterParametres(cmd, fournisseur);
        cn.Open();
        cmd.ExecuteNonQuery();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(int id) => Afficher(id);

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(int id, Fournisseur fournisseur)
    {
        if (id != fournisseur.Id)
            return BadRequest();
        if (!ModelState.IsValid)
            return View(fournisseur);

        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("""
            UPDATE dbo.Fournisseur SET Nom = @Nom, Telephone = @Telephone, Email = @Email
            WHERE Id = @Id
            """, cn);
        AjouterParametres(cmd, fournisseur);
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
        using var cmd = new SqlCommand("DELETE FROM dbo.Fournisseur WHERE Id = @Id", cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        try
        {
            if (cmd.ExecuteNonQuery() == 0)
                return NotFound();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            TempData["Erreur"] = "Impossible de supprimer ce fournisseur car des produits lui sont associés.";
        }
        return RedirectToAction(nameof(Index));
    }
}
