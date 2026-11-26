using BTP.Web.Helpers;
using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models.ViewModels
{
    // Datos que se piden la primera vez que alguien entra con Google
    public class CompletarRegistroViewModel
    {
        [Required(ErrorMessage = "Escribe tu nombre completo.")]
        [StringLength(120)]
        [Display(Name = "Nombre completo")]
        [RegularExpression(Comodines.Alfabetico, ErrorMessage = Comodines.MensajeAlfabetico)]
        public string NombreCompleto { get; set; } = string.Empty;

        // Solo se muestra; el correo real se toma de la cuenta de Google
        [Display(Name = "Correo de Google")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Tipo de cuenta")]
        public TipoCuenta TipoCuenta { get; set; } = TipoCuenta.Candidato;

        public string Proveedor { get; set; } = "Google";

        public string? ReturnUrl { get; set; }
    }

    public class OlvideContrasenaViewModel
    {
        [Required(ErrorMessage = "Escribe tu correo.")]
        [EmailAddress(ErrorMessage = "Correo no válido.")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;
    }

    public class RestablecerContrasenaViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Codigo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mínimo {2} caracteres.")]
        [RegularExpression(Comodines.Contrasena, ErrorMessage = Comodines.MensajeContrasena)]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirma tu contraseña.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
        [Display(Name = "Confirmar contraseña")]
        public string ConfirmarPassword { get; set; } = string.Empty;
    }
}
