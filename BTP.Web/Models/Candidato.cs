using BTP.Web.Helpers;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace BTP.Web.Models
{
    // Persona que busca empleo (perfil del buscador)
    public class Candidato
    {
        public int Id { get; set; }

        [ValidateNever]
        public string UsuarioId { get; set; } = string.Empty;

        [ValidateNever]
        public ApplicationUser? Usuario { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(120)]
        [Display(Name = "Nombre completo")]
        [RegularExpression(Comodines.Alfabetico, ErrorMessage = Comodines.MensajeAlfabetico)]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [StringLength(15)]
        [Display(Name = "Teléfono")]
        [RegularExpression(Comodines.Telefono, ErrorMessage = Comodines.MensajeTelefono)]
        public string Telefono { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de nacimiento")]
        public DateTime? FechaNacimiento { get; set; }

        [Required(ErrorMessage = "Indica tu colonia.")]
        [StringLength(100)]
        [Display(Name = "Colonia")]
        [RegularExpression(Comodines.Alfanumerico, ErrorMessage = Comodines.MensajeAlfanumerico)]
        public string Colonia { get; set; } = string.Empty;

        [Display(Name = "Último grado de estudios")]
        public Escolaridad Escolaridad { get; set; } = Escolaridad.Secundaria;

        [StringLength(2000)]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Experiencia laboral")]
        public string? ExperienciaLaboral { get; set; }

        [StringLength(500)]
        [Display(Name = "Habilidades (separadas por coma)")]
        [RegularExpression(Comodines.Alfanumerico, ErrorMessage = Comodines.MensajeAlfanumerico)]
        public string? Habilidades { get; set; }

        // Ruta relativa del CV en PDF dentro de wwwroot/uploads/cv
        [ValidateNever]
        [StringLength(260)]
        [Display(Name = "Currículum (PDF)")]
        public string? CvRuta { get; set; }

        public ICollection<Postulacion> Postulaciones { get; set; } = new List<Postulacion>();
    }
}
