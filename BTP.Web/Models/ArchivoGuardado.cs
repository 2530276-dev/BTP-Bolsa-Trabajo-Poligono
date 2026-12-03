using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models
{
    // Archivo privado (CV, constancia o foto de portafolio) guardado dentro de la base de datos.
    // Se usa en servidores cuyo disco se borra al reiniciar (Render).
    // Ver Services/AlmacenArchivos.cs y "Archivos:Almacen" en la configuración.
    public class ArchivoGuardado
    {
        public int Id { get; set; }

        // Tipo de archivo: cv, constancias o portafolio
        [Required]
        [StringLength(40)]
        public string Carpeta { get; set; } = string.Empty;

        // Nombre con el que lo conoce la app (el mismo que se guarda en CvRuta / ArchivoRuta)
        [Required]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        public byte[] Contenido { get; set; } = Array.Empty<byte>();

        public DateTime FechaSubida { get; set; } = DateTime.Now;
    }
}
