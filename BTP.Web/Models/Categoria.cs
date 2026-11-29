using BTP.Web.Helpers;
using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models
{
    // BTP-RN-17: catálogo de talleres del Centro (barbería, uñas, velas, Lengua de Señas...).
    // Se reutiliza la tabla Categorias: el mismo taller clasifica las vacantes,
    // los talleres que cursó cada participante y sus constancias.
    public class Categoria
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(60, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Taller")]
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

        // BTP-RN-17: un taller inactivo ya no se ofrece en formularios nuevos, pero conserva su historial
        [Display(Name = "Inactivo")]
        public bool Inactivo { get; set; }

        public ICollection<Vacante> Vacantes { get; set; } = new List<Vacante>();

        public ICollection<TallerCursado> Participantes { get; set; } = new List<TallerCursado>();
    }
}
