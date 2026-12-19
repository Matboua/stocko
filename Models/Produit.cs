using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Stocko.Models;

public class Produit
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du produit est obligatoire.")]
    [StringLength(120, ErrorMessage = "Le nom est limité à 120 caractères.")]
    public string Nom { get; set; } = "";

    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Le prix doit être compris entre 0,01 et 9 999 999 999,99.")]
    public decimal Prix { get; set; }

    [BindNever]
    [Display(Name = "Quantité en stock")]
    [Range(0, int.MaxValue, ErrorMessage = "Le stock ne peut pas être négatif.")]
    public int Quantite { get; set; }

    [Display(Name = "Catégorie")]
    [Range(1, int.MaxValue, ErrorMessage = "Sélectionnez une catégorie.")]
    public int CategorieId { get; set; }

    [Display(Name = "Fournisseur")]
    [Range(1, int.MaxValue, ErrorMessage = "Sélectionnez un fournisseur.")]
    public int FournisseurId { get; set; }

    [BindNever]
    public bool Actif { get; set; } = true;
}
