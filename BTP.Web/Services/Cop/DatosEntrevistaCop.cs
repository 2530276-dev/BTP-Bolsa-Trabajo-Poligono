using BTP.Web.Helpers;
using BTP.Web.Models;

namespace BTP.Web.Services
{
    // Cuerpo JSON del PUT a COP. Se serializa en camelCase (contrato acordado con COP):
    // { "correoCandidato", "empresa", "puesto", "fecha": "AAAA-MM-DD", "hora": "HH:mm",
    //   "duracionMinutos", "modalidad", "lugar", "enlace", "notas", "estado", "urlBtp" }
    public class DatosEntrevistaCop
    {
        public string CorreoCandidato { get; set; } = string.Empty;

        public string Empresa { get; set; } = string.Empty;

        public string Puesto { get; set; } = string.Empty;

        // "AAAA-MM-DD"
        public string Fecha { get; set; } = string.Empty;

        // "HH:mm" (24 horas)
        public string Hora { get; set; } = string.Empty;

        public int DuracionMinutos { get; set; }

        // "Presencial" | "En línea" | "Telefónica"
        public string Modalidad { get; set; } = string.Empty;

        public string? Lugar { get; set; }

        public string? Enlace { get; set; }

        public string? Notas { get; set; }

        // "Programada" | "Confirmada" | "Cambio solicitado" | "Cancelada" | "Realizada"
        public string Estado { get; set; } = string.Empty;

        // {UrlPublicaBtp}/Postulaciones/Entrevista/{id}
        public string UrlBtp { get; set; } = string.Empty;

        // Arma el cuerpo con una entrevista que ya trae su postulación, vacante, empresa, candidato y usuario
        public static DatosEntrevistaCop Desde(Entrevista entrevista, string urlPublicaBtp)
        {
            var postulacion = entrevista.Postulacion;

            return new DatosEntrevistaCop
            {
                CorreoCandidato = postulacion?.Candidato?.Usuario?.Email ?? string.Empty,
                Empresa = postulacion?.Vacante?.Empresa?.NombreComercial ?? string.Empty,
                Puesto = postulacion?.Vacante?.Titulo ?? string.Empty,
                Fecha = entrevista.Fecha.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                Hora = entrevista.Hora.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                DuracionMinutos = entrevista.DuracionMinutos,
                Modalidad = entrevista.Modalidad.Nombre(),
                Lugar = entrevista.Lugar,
                Enlace = entrevista.Enlace,
                Notas = entrevista.Notas,
                Estado = entrevista.Estado.Nombre(),
                UrlBtp = UrlEntrevista(urlPublicaBtp, entrevista.Id)
            };
        }

        // Enlace público de la entrevista en BTP (pide iniciar sesión)
        public static string UrlEntrevista(string urlPublicaBtp, int entrevistaId)
        {
            return $"{(urlPublicaBtp ?? string.Empty).TrimEnd('/')}/Postulaciones/Entrevista/{entrevistaId}";
        }
    }
}
