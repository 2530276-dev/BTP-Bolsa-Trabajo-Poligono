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

        // BTP-RN-05: franjas en las que puede trabajar (Mañana, Tarde, Fines de semana)
        [Display(Name = "Disponibilidad de horario")]
        public Horario Disponibilidad { get; set; } = Horario.Ninguno;

        // BTP-RN-13: privacidad. Solo aparece en el buscador de negocios si lo autoriza (apagado por defecto)
        [Display(Name = "Mostrar mi perfil a los negocios")]
        public bool MostrarPerfilANegocios { get; set; }

        // BTP-RN-15 / BTP-RI-06: datos de contacto que los negocios pueden ver
        [Display(Name = "Mostrar mi teléfono a los negocios")]
        public bool MostrarTelefono { get; set; }

        [Display(Name = "Mostrar mi correo a los negocios")]
        public bool MostrarCorreo { get; set; }

        // Integración con COP: solo con este permiso (apagado por defecto) sus entrevistas
        // se muestran en la app COP del Centro, en su propia cuenta (la que tiene el mismo correo)
        [Display(Name = "Mostrar mis entrevistas en la app COP del Centro")]
        public bool MostrarEntrevistasEnCop { get; set; }

        // BTP-RN-20: el Centro puede retirar un perfil con contenido inapropiado
        [ValidateNever]
        [Display(Name = "Perfil retirado por el Centro")]
        public bool PerfilRetirado { get; set; }

        [ValidateNever]
        [StringLength(300)]
        [Display(Name = "Motivo del retiro")]
        public string? MotivoRetiro { get; set; }

        // Ruta relativa del CV en PDF dentro de wwwroot/uploads/cv
        [ValidateNever]
        [StringLength(260)]
        [Display(Name = "Currículum (PDF)")]
        public string? CvRuta { get; set; }

        public ICollection<Postulacion> Postulaciones { get; set; } = new List<Postulacion>();

        // BTP-RN-05: talleres del Centro que cursó
        public ICollection<TallerCursado> TalleresCursados { get; set; } = new List<TallerCursado>();

        // BTP-RN-06: constancias de los talleres
        public ICollection<Constancia> Constancias { get; set; } = new List<Constancia>();

        // BTP-RN-07: fotos de sus trabajos
        public ICollection<FotoPortafolio> Fotos { get; set; } = new List<FotoPortafolio>();
    }
}
