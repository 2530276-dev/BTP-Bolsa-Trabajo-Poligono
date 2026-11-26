using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace BTP.Web.Models
{
    // Usuario del sistema (extiende la tabla AspNetUsers de Identity)
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(120)]
        [Display(Name = "Nombre completo")]
        public string NombreCompleto { get; set; } = string.Empty;

        [Display(Name = "Fecha de registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
    }
}
