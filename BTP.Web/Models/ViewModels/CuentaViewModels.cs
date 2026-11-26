using BTP.Web.Helpers;
using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models.ViewModels
{
    public class RegistroViewModel
    {
        [Required(ErrorMessage = "Escribe tu nombre completo.")]
        [StringLength(120)]
        [Display(Name = "Nombre completo")]
        [RegularExpression(Comodines.Alfabetico, ErrorMessage = Comodines.MensajeAlfabetico)]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Correo no válido.")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mínimo {2} caracteres.")]
        [RegularExpression(Comodines.Contrasena, ErrorMessage = Comodines.MensajeContrasena)]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirma tu contraseña.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
        [Display(Name = "Confirmar contraseña")]
        public string ConfirmarPassword { get; set; } = string.Empty;

        [Display(Name = "Tipo de cuenta")]
        public TipoCuenta TipoCuenta { get; set; } = TipoCuenta.Candidato;
    }

    public class IniciarSesionViewModel
    {
        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Correo no válido.")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Mantener sesión iniciada")]
        public bool Recordarme { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
