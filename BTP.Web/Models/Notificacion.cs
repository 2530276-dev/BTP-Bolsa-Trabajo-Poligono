using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models
{
    // Aviso que aparece en la campanita del encabezado (novedades del usuario)
    public class Notificacion
    {
        public int Id { get; set; }

        // Usuario que recibe el aviso
        [Required]
        public string UsuarioId { get; set; } = string.Empty;

        public ApplicationUser? Usuario { get; set; }

        [Required]
        [StringLength(120)]
        [Display(Name = "Título")]
        public string Titulo { get; set; } = string.Empty;

        [Required]
        [StringLength(300)]
        [Display(Name = "Mensaje")]
        public string Mensaje { get; set; } = string.Empty;

        // Página a la que lleva el aviso al abrirlo (ruta dentro del sitio, ej. /Postulaciones/MisPostulaciones)
        [StringLength(300)]
        public string? Url { get; set; }

        // Ícono de Bootstrap Icons (versión de contorno), ej. bi-send
        [Required]
        [StringLength(40)]
        public string Icono { get; set; } = "bi-bell";

        [Display(Name = "Fecha")]
        public DateTime Fecha { get; set; } = DateTime.Now;

        [Display(Name = "Leída")]
        public bool Leida { get; set; }
    }
}
