using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models.ViewModels
{
    // Formulario de la empresa para agendar o reprogramar una entrevista
    public class EntrevistaFormulario
    {
        public int PostulacionId { get; set; }

        // Vacío al agendar; con valor al reprogramar
        public int? EntrevistaId { get; set; }

        [Required(ErrorMessage = "Elige la fecha.")]
        [Display(Name = "Fecha")]
        public DateOnly? Fecha { get; set; }

        [Required(ErrorMessage = "Elige la hora.")]
        [Display(Name = "Hora")]
        public TimeOnly? Hora { get; set; }

        [Range(15, 120, ErrorMessage = "La duración debe ser de {1} a {2} minutos.")]
        [Display(Name = "Duración (minutos)")]
        public int DuracionMinutos { get; set; } = 30;

        [Display(Name = "Modalidad")]
        public ModalidadEntrevista Modalidad { get; set; } = ModalidadEntrevista.Presencial;

        [StringLength(200, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Lugar")]
        public string? Lugar { get; set; }

        [StringLength(300, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Enlace de la reunión")]
        public string? Enlace { get; set; }

        [StringLength(500, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Notas para el candidato")]
        public string? Notas { get; set; }

        // Solo al reprogramar (opcional): se le explica al candidato por qué cambió
        [StringLength(300, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Motivo del cambio")]
        public string? MotivoCambio { get; set; }
    }

    // Datos que la vista del formulario necesita además del formulario
    public class EntrevistaFormularioPagina
    {
        public EntrevistaFormulario Formulario { get; set; } = new();

        public string NombreCandidato { get; set; } = string.Empty;

        public string Puesto { get; set; } = string.Empty;

        public bool EsReprogramacion => Formulario.EntrevistaId.HasValue;

        // Si el candidato pidió otro horario, la empresa ve su motivo al reprogramar
        public string? MotivoDelCandidato { get; set; }

        // Para el mínimo del selector de fecha
        public DateOnly Hoy { get; set; }
    }

    // Datos de la pantalla pública de una entrevista (/Postulaciones/Entrevista/{id})
    public class EntrevistaDetalleViewModel
    {
        public Entrevista Entrevista { get; set; } = null!;

        public string Empresa { get; set; } = string.Empty;

        public string Puesto { get; set; } = string.Empty;

        public string NombreCandidato { get; set; } = string.Empty;

        public bool EsCandidato { get; set; }

        public bool EsEmpresa { get; set; }
    }
}
