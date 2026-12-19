using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Stocko.Models;

namespace Stocko.Controllers;

public class DashboardController(IConfiguration configuration) : Controller
{
    public IActionResult Index()
    {
        using var cn = new SqlConnection(configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("La connexion DefaultConnection est absente."));
        cn.Open();

        using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Produit WHERE Actif = 1", cn);
        ViewBag.ProduitsActifs = (int)cmd.ExecuteScalar();

        cmd.CommandText = "SELECT COALESCE(SUM(CAST(Quantite AS bigint)), 0) FROM dbo.Produit WHERE Actif = 1";
        ViewBag.Unites = (long)cmd.ExecuteScalar();

        cmd.CommandText = "SELECT COUNT(*) FROM dbo.Produit WHERE Actif = 1 AND Quantite <= 5";
        ViewBag.StockFaible = (int)cmd.ExecuteScalar();

        cmd.CommandText = "SELECT COALESCE(SUM(Prix * Quantite), 0) FROM dbo.Produit WHERE Actif = 1";
        ViewBag.Valeur = (decimal)cmd.ExecuteScalar();

        // L’historique inclut aussi les produits archivés.
        cmd.CommandText = """
            SELECT TOP (5) m.Id, m.ProduitId, m.[Type], m.Quantite, m.[Date], p.Nom
            FROM dbo.MouvementStock m
            JOIN dbo.Produit p ON p.Id = m.ProduitId
            ORDER BY m.[Date] DESC, m.Id DESC
            """;
        var mouvements = new List<(MouvementStock Mouvement, string Produit)>();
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
}
