using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace BTP.Web.Models
{
    // Empresa o empleador que publica vacantes en la bolsa de trabajo
    public class Empresa
    {
        public int Id { get; set; }

        [ValidateNever]
        public string UsuarioId { get; set; } = string.Empty;

        [ValidateNever]
        public ApplicationUser? Usuario { get; set; }

        [Required(ErrorMessage = "El nombre comercial es obligatorio.")]
        [StringLength(120, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Nombre comercial")]
        public string NombreComercial { get; set; } = string.Empty;

        [StringLength(150)]
        [Display(Name = "Razón social")]
        public string? RazonSocial { get; set; }

        [StringLength(13, MinimumLength = 12, ErrorMessage = "El RFC debe tener 12 o 13 caracteres.")]
        [RegularExpression(@"^[A-ZÑ&]{3,4}\d{6}[A-Z0-9]{3}$", ErrorMessage = "Formato de RFC no válido (usa mayúsculas).")]
        [Display(Name = "RFC")]
        public string? Rfc { get; set; }

        [Required(ErrorMessage = "Indica el giro de la empresa.")]
        [StringLength(80)]
        [Display(Name = "Giro")]
        public string Giro { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [Phone(ErrorMessage = "Teléfono no válido.")]
        [StringLength(15)]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo de contacto es obligatorio.")]
        [EmailAddress(ErrorMessage = "Correo no válido.")]
        [StringLength(120)]
        [Display(Name = "Correo de contacto")]
        public string CorreoContacto { get; set; } = string.Empty;

        [Required(ErrorMessage = "La dirección es obligatoria.")]
        [StringLength(200)]
        [Display(Name = "Dirección")]
        public string Direccion { get; set; } = string.Empty;

        [StringLength(1000)]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Descripción de la empresa")]
        public string? Descripcion { get; set; }

        [Url(ErrorMessage = "Escribe una URL completa (https://...).")]
        [StringLength(200)]
        [Display(Name = "Sitio web")]
        public string? SitioWeb { get; set; }

        [Display(Name = "Estatus")]
        public EstatusEmpresa Estatus { get; set; } = EstatusEmpresa.Pendiente;

        [StringLength(300)]
        [Display(Name = "Motivo de rechazo")]
        public string? MotivoRechazo { get; set; }

        [Display(Name = "Fecha de registro")]
        [DataType(DataType.Date)]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        public ICollection<Vacante> Vacantes { get; set; } = new List<Vacante>();
    }
}
