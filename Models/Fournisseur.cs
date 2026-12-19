using System.ComponentModel.DataAnnotations;

namespace Stocko.Models;

public class Fournisseur
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du fournisseur est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom est limité à 100 caractères.")]
    public string Nom { get; set; } = "";

    [Display(Name = "Téléphone")]
    [Required(ErrorMessage = "Le téléphone est obligatoire.")]
    [Phone(ErrorMessage = "Le numéro de téléphone est invalide.")]
    [StringLength(20, ErrorMessage = "Le téléphone est limité à 20 caractères.")]
    public string Telephone { get; set; } = "";

    [Display(Name = "Adresse e-mail")]
    [Required(ErrorMessage = "L’adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L’adresse e-mail est invalide.")]
    [StringLength(254, ErrorMessage = "L’adresse e-mail est limitée à 254 caractères.")]
    public string Email { get; set; } = "";
}
