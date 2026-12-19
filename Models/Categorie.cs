using System.ComponentModel.DataAnnotations;

namespace Stocko.Models;

public class Categorie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom de la catégorie est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom est limité à 100 caractères.")]
    public string Nom { get; set; } = "";
}
