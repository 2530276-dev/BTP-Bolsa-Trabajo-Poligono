using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models
{
    // BTP-RN-06: constancia de un taller (PDF, JPG o PNG) que sube el participante.
    // El archivo se guarda en ArchivosPrivados/constancias y se sirve por un controlador con permisos.
    public class Constancia
    {
        public int Id { get; set; }

        public int CandidatoId { get; set; }

        public Candidato? Candidato { get; set; }

        // Taller al que pertenece la constancia
        [Display(Name = "Taller")]
        public int CategoriaId { get; set; }

        public Categoria? Categoria { get; set; }

        // Nombre del archivo guardado (GUID + extensión según su contenido real)
        [StringLength(260)]
        public string ArchivoRuta { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Archivo")]
        public string NombreOriginal { get; set; } = string.Empty;

        [StringLength(50)]
        public string TipoContenido { get; set; } = string.Empty;

        public long TamanioBytes { get; set; }

        [Display(Name = "Fecha en que se subió")]
        public DateTime FechaSubida { get; set; } = DateTime.Now;

        // BTP-RN-18: toda constancia nueva queda pendiente hasta que el Centro la revisa
        [Display(Name = "Estatus")]
        public EstatusConstancia Estatus { get; set; } = EstatusConstancia.Pendiente;

        [StringLength(300)]
        [Display(Name = "Motivo del rechazo")]
        public string? MotivoRechazo { get; set; }

        [Display(Name = "Fecha de revisión")]
        public DateTime? FechaRevision { get; set; }
    }
}
