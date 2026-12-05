using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models
{
    // Entrevista de trabajo entre una empresa y un candidato, ligada a una postulación.
    // BTP es el único lugar donde se agenda, cambia, confirma o cancela.
    // Si el candidato lo permite, COP la muestra en su cuenta y solo puede PEDIR a BTP que se confirme;
    // BTP revisa la petición y la aplica con sus propias reglas.
    public class Entrevista
    {
        public int Id { get; set; }

        [Display(Name = "Postulación")]
        public int PostulacionId { get; set; }

        public Postulacion? Postulacion { get; set; }

        // Fecha y hora de Tulancingo (America/Mexico_City), guardadas tal cual, sin convertir a UTC
        [Display(Name = "Fecha")]
        public DateOnly Fecha { get; set; }

        [Display(Name = "Hora")]
        public TimeOnly Hora { get; set; }

        [Range(15, 120, ErrorMessage = "La duración debe ser de {1} a {2} minutos.")]
        [Display(Name = "Duración (minutos)")]
        public int DuracionMinutos { get; set; } = 30;

        [Display(Name = "Modalidad")]
        public ModalidadEntrevista Modalidad { get; set; } = ModalidadEntrevista.Presencial;

        // Obligatorio si es presencial
        [StringLength(200)]
        [Display(Name = "Lugar")]
        public string? Lugar { get; set; }

        // Obligatorio si es en línea (solo http o https)
        [StringLength(300)]
        [Display(Name = "Enlace de la reunión")]
        public string? Enlace { get; set; }

        [StringLength(500)]
        [Display(Name = "Notas para el candidato")]
        public string? Notas { get; set; }

        [Display(Name = "Estado")]
        public EstadoEntrevista Estado { get; set; } = EstadoEntrevista.Programada;

        // Motivo del último cambio: la empresa al reprogramar o cancelar, o el candidato al pedir otro horario
        [StringLength(300)]
        [Display(Name = "Motivo")]
        public string? MotivoCambio { get; set; }

        // true si el candidato confirmó desde la app COP (COP lo pidió y BTP lo aplicó)
        [Display(Name = "Confirmada desde COP")]
        public bool ConfirmadaDesdeCop { get; set; }

        [Display(Name = "Creada")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Display(Name = "Última actualización")]
        public DateTime FechaActualizacion { get; set; } = DateTime.Now;
    }
}
