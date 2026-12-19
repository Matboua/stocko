using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Stocko.Models;

namespace Stocko.Controllers;

public class ProduitController(IConfiguration configuration) : Controller
{
    private readonly string connexion = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("La connexion DefaultConnection est absente.");

    private static Produit Lire(SqlDataReader reader) => new Produit
    {
        Id = reader.GetInt32(0),
        Nom = reader.GetString(1),
        Prix = reader.GetDecimal(2),
        Quantite = reader.GetInt32(3),
        CategorieId = reader.GetInt32(4),
        FournisseurId = reader.GetInt32(5),
        Actif = reader.GetBoolean(6)
    };

    public IActionResult Index(string? recherche, bool archives = false)
    {
        ViewData["Recherche"] = recherche;
        ViewData["Archives"] = archives;
        var produits = new List<(Produit Article, string Categorie, string Fournisseur)>();
        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("""
            SELECT p.Id, p.Nom, p.Prix, p.Quantite, p.CategorieId, p.FournisseurId, p.Actif, c.Nom, f.Nom
            FROM dbo.Produit p
            JOIN dbo.Categorie c ON c.Id = p.CategorieId
            JOIN dbo.Fournisseur f ON f.Id = p.FournisseurId
            WHERE p.Actif = @Actif AND (@Nom = N'' OR CHARINDEX(@Nom, p.Nom) > 0)
            ORDER BY p.Nom
            """, cn);
        cmd.Parameters.AddWithValue("@Actif", !archives);
        cmd.Parameters.AddWithValue("@Nom", recherche?.Trim() ?? "");
        cn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
            produits.Add((Lire(reader), reader.GetString(7), reader.GetString(8)));

        return View(produits);
    }

    private Produit? Trouver(int id)
    {
        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("""
            SELECT p.Id, p.Nom, p.Prix, p.Quantite, p.CategorieId, p.FournisseurId, p.Actif, c.Nom, f.Nom
            FROM dbo.Produit p
            JOIN dbo.Categorie c ON c.Id = p.CategorieId
            JOIN dbo.Fournisseur f ON f.Id = p.FournisseurId
            WHERE p.Id = @Id
            """, cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        if (!reader.Read())
            return null;

        ViewData["Categorie"] = reader.GetString(7);
        ViewData["Fournisseur"] = reader.GetString(8);
        return Lire(reader);
    }

    private IActionResult Formulaire(Produit produit)
    {
        var categories = new List<SelectListItem>();
        var fournisseurs = new List<SelectListItem>();
        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("""
            SELECT Id, Nom FROM dbo.Categorie ORDER BY Nom;
            SELECT Id, Nom FROM dbo.Fournisseur ORDER BY Nom;
            """, cn);
        cn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
            categories.Add(new SelectListItem(reader.GetString(1), reader.GetInt32(0).ToString()));
        reader.NextResult();
        while (reader.Read())
            fournisseurs.Add(new SelectListItem(reader.GetString(1), reader.GetInt32(0).ToString()));

        ViewBag.Categories = categories;
        ViewBag.Fournisseurs = fournisseurs;
        return View(produit);
    }

    public IActionResult Details(int id) => Trouver(id) is Produit p ? View(p) : NotFound();

    [HttpGet]
    public IActionResult Create() => Formulaire(new Produit());

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(Produit produit)
    {
        // La valeur par défaut de Quantite en base est zéro.
        return Enregistrer(produit, """
            INSERT INTO dbo.Produit (Nom, Prix, CategorieId, FournisseurId)
            VALUES (@Nom, @Prix, @CategorieId, @FournisseurId)
            """);
    }

    [HttpGet]
    public IActionResult Edit(int id) => Trouver(id) is Produit p ? Formulaire(p) : NotFound();

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(int id, Produit produit)
    {
        if (id != produit.Id)
            return BadRequest();

        // Le stock est exclu du formulaire et doit rester visible si la validation échoue.
        var actuel = Trouver(id);
        if (actuel is null)
            return NotFound();
        produit.Quantite = actuel.Quantite;
        produit.Actif = actuel.Actif;

        return Enregistrer(produit, """
            UPDATE dbo.Produit SET Nom = @Nom, Prix = @Prix,
                CategorieId = @CategorieId, FournisseurId = @FournisseurId
            WHERE Id = @Id
            """);
    }

    private IActionResult Enregistrer(Produit produit, string sql)
    {
        if (decimal.Round(produit.Prix, 2) != produit.Prix)
            ModelState.AddModelError(nameof(Produit.Prix), "Le prix est limité à deux décimales.");
        if (!ModelState.IsValid)
            return Formulaire(produit);

        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", produit.Id);
        cmd.Parameters.AddWithValue("@Nom", produit.Nom);
        cmd.Parameters.AddWithValue("@Prix", produit.Prix);
        cmd.Parameters.AddWithValue("@CategorieId", produit.CategorieId);
        cmd.Parameters.AddWithValue("@FournisseurId", produit.FournisseurId);
        cn.Open();
        try
        {
            if (cmd.ExecuteNonQuery() == 0)
                return NotFound();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            ModelState.AddModelError("", "La catégorie ou le fournisseur sélectionné n’existe plus.");
            return Formulaire(produit);
        }
        return RedirectToAction(nameof(Index), new { archives = !produit.Actif });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Archiver(int id)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        // Tester le stock dans la mise à jour évite une course avec une entrée.
        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("""
            UPDATE dbo.Produit SET Actif = 0
            WHERE Id = @Id AND Actif = 1 AND Quantite = 0
            """, cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        if (cmd.ExecuteNonQuery() == 0)
            TempData["Erreur"] = "Seul un produit actif dont le stock est nul peut être archivé.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Restaurer(int id)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand(
            "UPDATE dbo.Produit SET Actif = 1 WHERE Id = @Id AND Actif = 0", cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        if (cmd.ExecuteNonQuery() == 0)
            TempData["Erreur"] = "Ce produit est déjà actif ou n’existe plus.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Delete(int id) => Trouver(id) is Produit p ? View(p) : NotFound();

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("DELETE FROM dbo.Produit WHERE Id = @Id", cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        try
        {
            if (cmd.ExecuteNonQuery() == 0)
                return NotFound();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            TempData["Erreur"] = "Impossible de supprimer ce produit car il possède des mouvements de stock.";
        }
        return RedirectToAction(nameof(Index));
    }
}
