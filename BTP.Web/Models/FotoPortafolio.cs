using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models
{
    // BTP-RN-07: foto de un trabajo del participante (JPG o PNG) para su portafolio
    public class FotoPortafolio
    {
        public int Id { get; set; }

        public int CandidatoId { get; set; }

        public Candidato? Candidato { get; set; }

        [StringLength(260)]
        public string ArchivoRuta { get; set; } = string.Empty;

        [StringLength(50)]
        public string TipoContenido { get; set; } = string.Empty;

        public long TamanioBytes { get; set; }

        [Required(ErrorMessage = "Escribe una descripción corta de la foto.")]
        [StringLength(150, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;

        [Display(Name = "Fecha en que se subió")]
        public DateTime FechaSubida { get; set; } = DateTime.Now;
    }
}
