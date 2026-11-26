using BTP.Web.Helpers;
using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models
{
    // Área laboral para clasificar las vacantes (Ventas, Construcción, etc.)
    public class Categoria
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(60, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Nombre")]
        [RegularExpression(Comodines.Alfabetico, ErrorMessage = Comodines.MensajeAlfabetico)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Descripción")]
        public string? Descripcion { get; set; }

        // Clase de Bootstrap Icons, por ejemplo: bi-shop
        [Required(ErrorMessage = "Indica un icono.")]
        [StringLength(40)]
        [RegularExpression(@"^bi-[a-z0-9-]+$", ErrorMessage = "Usa el nombre de un icono de Bootstrap Icons, por ejemplo bi-shop.")]
        [Display(Name = "Icono (Bootstrap Icons)")]
        public string Icono { get; set; } = "bi-briefcase";

        public ICollection<Vacante> Vacantes { get; set; } = new List<Vacante>();
    }
}
