using BTP.Web.Helpers;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace BTP.Web.Models
{
    // Oferta de empleo publicada por una empresa
    public class Vacante : IValidatableObject
    {
        public int Id { get; set; }

        [ValidateNever]
        [Display(Name = "Empresa")]
        public int EmpresaId { get; set; }

        [ValidateNever]
        public Empresa? Empresa { get; set; }

        [Required(ErrorMessage = "Selecciona el taller o área del puesto.")]
        [Display(Name = "Taller o área")]
        public int? CategoriaId { get; set; }

        [ValidateNever]
        public Categoria? Categoria { get; set; }

        [Required(ErrorMessage = "El título es obligatorio.")]
        [StringLength(100, MinimumLength = 5, ErrorMessage = "Entre {2} y {1} caracteres.")]
        [Display(Name = "Puesto")]
        [RegularExpression(Comodines.Alfanumerico, ErrorMessage = Comodines.MensajeAlfanumerico)]
        public string Titulo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Describe las actividades del puesto.")]
        [StringLength(2000)]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Descripción del puesto")]
        public string Descripcion { get; set; } = string.Empty;

        [Required(ErrorMessage = "Indica los requisitos.")]
        [StringLength(1500)]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Requisitos")]
        public string Requisitos { get; set; } = string.Empty;

        [StringLength(1000)]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Prestaciones")]
        public string? Prestaciones { get; set; }

        [Range(0, 999999, ErrorMessage = "Salario no válido.")]
        [Column(TypeName = "decimal(10,2)")]
        [DataType(DataType.Currency)]
        [Display(Name = "Salario mínimo mensual")]
        public decimal? SalarioMinimo { get; set; }

        [Range(0, 999999, ErrorMessage = "Salario no válido.")]
        [Column(TypeName = "decimal(10,2)")]
        [DataType(DataType.Currency)]
        [Display(Name = "Salario máximo mensual")]
        public decimal? SalarioMaximo { get; set; }

        // BTP-RN-08: empleo, aprendiz o por encargo
        [Display(Name = "Tipo de puesto")]
        public TipoPuesto TipoPuesto { get; set; } = TipoPuesto.Empleo;

        // BTP-RN-08: habilidades que busca el negocio (separadas por coma)
        [StringLength(300, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Habilidades solicitadas")]
        [RegularExpression(Comodines.Alfanumerico, ErrorMessage = Comodines.MensajeAlfanumerico)]
        public string? HabilidadesSolicitadas { get; set; }

        // BTP-RN-10: franjas de horario del puesto (Mañana, Tarde, Fines de semana)
        [Display(Name = "Horario")]
        public Horario Horario { get; set; } = Horario.Ninguno;

        [Display(Name = "Jornada")]
        public TipoJornada Jornada { get; set; } = TipoJornada.TiempoCompleto;

        [Display(Name = "Modalidad")]
        public Modalidad Modalidad { get; set; } = Modalidad.Presencial;

        [Required(ErrorMessage = "Indica la ubicación.")]
        [StringLength(150)]
        [Display(Name = "Ubicación")]
        [RegularExpression(Comodines.Alfanumerico, ErrorMessage = Comodines.MensajeAlfanumerico)]
        public string Ubicacion { get; set; } = "Tulancingo, Hgo.";

        [Range(1, 100, ErrorMessage = "Entre {1} y {2} plazas.")]
        [Display(Name = "Número de plazas")]
        public int Plazas { get; set; } = 1;

        [Display(Name = "Fecha de publicación")]
        [DataType(DataType.Date)]
        public DateTime FechaPublicacion { get; set; } = DateTime.Now;

        [Display(Name = "Fecha de cierre")]
        [DataType(DataType.Date)]
        public DateTime? FechaCierre { get; set; }

        [Display(Name = "Estatus")]
        public EstatusVacante Estatus { get; set; } = EstatusVacante.EnRevision;

        [StringLength(300)]
        [Display(Name = "Observaciones del Centro")]
        public string? MotivoRechazo { get; set; }

        public ICollection<Postulacion> Postulaciones { get; set; } = new List<Postulacion>();

        // Una vacante está visible al público si está publicada y no ha vencido
        [NotMapped]
        public bool EstaVigente =>
            Estatus == EstatusVacante.Publicada &&
            (FechaCierre == null || FechaCierre.Value.Date >= DateTime.Today);

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (SalarioMinimo.HasValue && SalarioMaximo.HasValue && SalarioMinimo > SalarioMaximo)
            {
                yield return new ValidationResult(
                    "El salario mínimo no puede ser mayor que el máximo.",
                    new[] { nameof(SalarioMinimo) });
            }

            if (FechaCierre.HasValue && FechaCierre.Value.Date < DateTime.Today)
            {
                yield return new ValidationResult(
                    "La fecha de cierre no puede estar en el pasado.",
                    new[] { nameof(FechaCierre) });
            }
        }
    }
}
