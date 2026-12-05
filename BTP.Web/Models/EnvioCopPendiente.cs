using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models
{
    // Cola de envíos a COP. Cada fila es "manda esta entrevista a COP" (PUT) o "bórrala de COP" (DELETE).
    // No guarda datos de la entrevista: se leen de la base justo al enviar, así siempre va lo más reciente.
    // La procesa Services/Cop/ServicioEnviosCop.cs en segundo plano, para que la empresa
    // o el candidato nunca esperen a que COP despierte.
    public class EnvioCopPendiente
    {
        public int Id { get; set; }

        // Id de la entrevista en BTP (también es su id en COP). Sin llave foránea:
        // si la entrevista se borra, el DELETE debe seguir en la cola.
        public int EntrevistaId { get; set; }

        public OperacionCop Operacion { get; set; }

        public int Intentos { get; set; }

        // Fechas en UTC (solo las usa la cola; en pantalla se muestran en hora de México)
        public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;

        public DateTime ProximoIntentoUtc { get; set; } = DateTime.UtcNow;

        public DateTime? UltimoIntentoUtc { get; set; }

        // Pasado este momento (24 h) ya no se reintenta solo; el administrador puede pulsar "Reintentar ahora"
        public DateTime LimiteUtc { get; set; } = DateTime.UtcNow.AddHours(24);

        public bool Abandonado { get; set; }

        // Solo el código y una descripción general (nunca datos de la entrevista)
        [StringLength(300)]
        public string? UltimoError { get; set; }
    }
}
