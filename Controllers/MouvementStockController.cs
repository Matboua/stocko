using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Stocko.Models;

namespace Stocko.Controllers;

public class MouvementStockController(IConfiguration configuration) : Controller
{
    private readonly string connexion = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("La connexion DefaultConnection est absente.");

    public IActionResult Index()
    {
        var mouvements = new List<(MouvementStock Mouvement, string Produit)>();
        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("""
            SELECT m.Id, m.ProduitId, m.[Type], m.Quantite, m.[Date], p.Nom
            FROM dbo.MouvementStock m
            JOIN dbo.Produit p ON p.Id = m.ProduitId
            ORDER BY m.[Date] DESC, m.Id DESC
            """, cn);
        cn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var mouvement = new MouvementStock
            {
                Id = reader.GetInt32(0),
                ProduitId = reader.GetInt32(1),
                Type = reader.GetString(2),
                Quantite = reader.GetInt32(3),
                Date = reader.GetDateTime(4)
            };
            mouvements.Add((mouvement, reader.GetString(5)));
        }
        return View(mouvements);
    }

    private IActionResult Formulaire(MouvementStock mouvement)
    {
        var produits = new List<SelectListItem>();
        using var cn = new SqlConnection(connexion);
        using var cmd = new SqlCommand("SELECT Id, Nom FROM dbo.Produit WHERE Actif = 1 ORDER BY Nom", cn);
        cn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
            produits.Add(new SelectListItem(reader.GetString(1), reader.GetInt32(0).ToString()));

        ViewBag.Produits = produits;
        return View(mouvement);
    }

    [HttpGet]
    public IActionResult Create() => Formulaire(new MouvementStock());

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(MouvementStock mouvement)
    {
        if (!ModelState.IsValid)
            return Formulaire(mouvement);

        using var cn = new SqlConnection(connexion);
        cn.Open();
        using var transaction = cn.BeginTransaction();

        // Deux sorties simultanées ne doivent pas utiliser le même stock initial.
        using var lecture = new SqlCommand(
            "SELECT Quantite FROM dbo.Produit WITH (UPDLOCK) WHERE Id = @Id AND Actif = 1", cn, transaction);
        lecture.Parameters.AddWithValue("@Id", mouvement.ProduitId);
        if (lecture.ExecuteScalar() is not int stock)
        {
            transaction.Rollback();
            ModelState.AddModelError(nameof(mouvement.ProduitId), "Ce produit est archivé ou n’existe plus.");
            return Formulaire(mouvement);
        }

        long nouveauStock = mouvement.Type == "Entrée"
            ? (long)stock + mouvement.Quantite
            : (long)stock - mouvement.Quantite;

        if (nouveauStock < 0 || nouveauStock > int.MaxValue)
        {
            transaction.Rollback();
            ModelState.AddModelError(nameof(mouvement.Quantite), nouveauStock < 0
                ? $"Stock insuffisant. Quantité disponible : {stock}."
                : "Cette entrée dépasse la capacité maximale du stock.");
            return Formulaire(mouvement);
        }

        // En cas d’exception, using annule la transaction non validée.
        using var miseAJour = new SqlCommand(
            "UPDATE dbo.Produit SET Quantite = @Stock WHERE Id = @Id", cn, transaction);
        miseAJour.Parameters.AddWithValue("@Stock", (int)nouveauStock);
        miseAJour.Parameters.AddWithValue("@Id", mouvement.ProduitId);
        miseAJour.ExecuteNonQuery();

        using var ajout = new SqlCommand("""
            INSERT INTO dbo.MouvementStock (ProduitId, [Type], Quantite)
            VALUES (@ProduitId, @Type, @Quantite)
            """, cn, transaction);
        ajout.Parameters.AddWithValue("@ProduitId", mouvement.ProduitId);
        ajout.Parameters.AddWithValue("@Type", mouvement.Type);
        ajout.Parameters.AddWithValue("@Quantite", mouvement.Quantite);
        ajout.ExecuteNonQuery();

        transaction.Commit();
        return RedirectToAction(nameof(Index));
    }
}
