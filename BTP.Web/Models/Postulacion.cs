using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models
{
    // Relación entre un candidato y la vacante a la que se postula
    public class Postulacion
    {
        public int Id { get; set; }

        [Display(Name = "Vacante")]
        public int VacanteId { get; set; }

        public Vacante? Vacante { get; set; }

        [Display(Name = "Candidato")]
        public int CandidatoId { get; set; }

        public Candidato? Candidato { get; set; }

        [Display(Name = "Fecha de postulación")]
        public DateTime FechaPostulacion { get; set; } = DateTime.Now;

        [StringLength(1000, ErrorMessage = "Máximo {1} caracteres.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Mensaje para la empresa")]
        public string? Mensaje { get; set; }

        [Display(Name = "Estatus")]
        public EstatusPostulacion Estatus { get; set; } = EstatusPostulacion.Enviada;

        [StringLength(500)]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Comentarios de la empresa")]
        public string? NotasEmpresa { get; set; }

        [Display(Name = "Última actualización")]
        public DateTime FechaActualizacion { get; set; } = DateTime.Now;

        // Entrevistas agendadas por la empresa (solo una activa a la vez)
        public ICollection<Entrevista> Entrevistas { get; set; } = new List<Entrevista>();
    }
}
