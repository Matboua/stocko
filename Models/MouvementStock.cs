using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Stocko.Models;

public class MouvementStock
{
    public int Id { get; set; }

    [Display(Name = "Produit")]
    [Range(1, int.MaxValue, ErrorMessage = "Sélectionnez un produit.")]
    public int ProduitId { get; set; }

    [Required(ErrorMessage = "Le type de mouvement est obligatoire.")]
    [AllowedValues("Entrée", "Sortie", ErrorMessage = "Choisissez Entrée ou Sortie.")]
    public string Type { get; set; } = "";

    [Display(Name = "Quantité")]
    [Range(1, int.MaxValue, ErrorMessage = "La quantité doit être supérieure à zéro.")]
    public int Quantite { get; set; }

    [BindNever]
    public DateTime Date { get; set; }
}
