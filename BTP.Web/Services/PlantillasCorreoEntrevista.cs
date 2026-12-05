using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using BTP.Web.Helpers;
using BTP.Web.Models;

namespace BTP.Web.Services
{
    // Correos del módulo de entrevistas. Usan el mismo diseño base que el resto de los correos de BTP.
    public static class PlantillasCorreoEntrevista
    {
        private static readonly HtmlEncoder Codificador = HtmlEncoder.Create(UnicodeRanges.All);
        private static readonly CultureInfo CulturaMx = new("es-MX");

        private static string E(string? texto) => Codificador.Encode(texto ?? string.Empty);

        private static string Parrafo(string html) => $@"<p style=""margin:0 0 12px;line-height:1.5;"">{html}</p>";

        // "martes 9 de diciembre de 2026, 10:30 h"
        public static string FechaLarga(Entrevista entrevista)
        {
            var fecha = entrevista.Fecha.ToString("dddd d 'de' MMMM 'de' yyyy", CulturaMx);
            var hora = entrevista.Hora.ToString("HH:mm", CulturaMx);
            return $"{fecha}, {hora} h";
        }

        // Tabla con los datos de la entrevista
        private static string Datos(Entrevista entrevista, string empresa, string puesto)
        {
            var filas = new List<(string Etiqueta, string Valor)>
            {
                ("Empresa", E(empresa)),
                ("Puesto", E(puesto)),
                ("Fecha y hora", E(FechaLarga(entrevista)) + " (hora de Tulancingo)"),
                ("Duración", $"{entrevista.DuracionMinutos} minutos"),
                ("Modalidad", E(entrevista.Modalidad.Nombre()))
            };

            if (!string.IsNullOrWhiteSpace(entrevista.Lugar))
            {
                filas.Add(("Lugar", E(entrevista.Lugar)));
            }

            if (!string.IsNullOrWhiteSpace(entrevista.Enlace))
            {
                filas.Add(("Enlace", $@"<a href=""{E(entrevista.Enlace)}"">{E(entrevista.Enlace)}</a>"));
            }

            if (!string.IsNullOrWhiteSpace(entrevista.Notas))
            {
                filas.Add(("Notas", E(entrevista.Notas)));
            }

            var html = string.Concat(filas.Select(f => $@"
                <tr>
                    <td style=""padding:6px 12px 6px 0;color:#5e5053;vertical-align:top;white-space:nowrap;"">{f.Etiqueta}</td>
                    <td style=""padding:6px 0;"">{f.Valor}</td>
                </tr>"));

            return $@"<table role=""presentation"" cellspacing=""0"" cellpadding=""0"" style=""margin:8px 0 16px;border-collapse:collapse;"">{html}</table>";
        }

        // Al candidato: la empresa agendó una entrevista
        public static string Agendada(string candidato, string empresa, string puesto, Entrevista entrevista, string urlEntrevista)
        {
            return PlantillasCorreo.Base(
                "Tienes una entrevista de trabajo",
                $"Hola, {candidato}:",
                Parrafo($"{E(empresa)} te invitó a una entrevista para el puesto <strong>{E(puesto)}</strong>.")
                    + Datos(entrevista, empresa, puesto)
                    + Parrafo("Confirma tu asistencia desde la app COP del Centro, en «Entrevistas de trabajo». "
                        + "Para verla ahí, activa en tu perfil de BTP «Mostrar mis entrevistas en la app COP del Centro».")
                    + Parrafo("Si necesitas otro horario, pídelo desde «Mis postulaciones» en BTP."),
                "Ver la entrevista",
                urlEntrevista);
        }

        // Al candidato: la empresa cambió la fecha, la hora u otros datos
        public static string Reprogramada(string candidato, string empresa, string puesto, Entrevista entrevista, string? motivo, string urlEntrevista)
        {
            var textoMotivo = string.IsNullOrWhiteSpace(motivo)
                ? string.Empty
                : Parrafo($"<strong>Motivo:</strong> {E(motivo)}");

            return PlantillasCorreo.Base(
                "Tu entrevista cambió",
                $"Hola, {candidato}:",
                Parrafo($"{E(empresa)} actualizó tu entrevista para <strong>{E(puesto)}</strong>. Estos son los datos nuevos:")
                    + Datos(entrevista, empresa, puesto)
                    + textoMotivo
                    + Parrafo("Vuelve a confirmar tu asistencia desde la app COP del Centro."),
                "Ver la entrevista",
                urlEntrevista);
        }

        // Al candidato: la empresa canceló la entrevista
        public static string Cancelada(string candidato, string empresa, string puesto, Entrevista entrevista, string motivo, string urlPostulaciones)
        {
            return PlantillasCorreo.Base(
                "Tu entrevista se canceló",
                $"Hola, {candidato}:",
                Parrafo($"{E(empresa)} canceló la entrevista para <strong>{E(puesto)}</strong> del {E(FechaLarga(entrevista))}.")
                    + Parrafo($"<strong>Motivo:</strong> {E(motivo)}"),
                "Ver mis postulaciones",
                urlPostulaciones);
        }

        // A la empresa: el candidato confirmó su asistencia
        public static string Confirmada(string empresa, string candidato, string puesto, Entrevista entrevista, string urlRevisar)
        {
            return PlantillasCorreo.Base(
                "El candidato confirmó la entrevista",
                $"Hola, {empresa}:",
                Parrafo($"{E(candidato)} confirmó que asistirá a la entrevista para <strong>{E(puesto)}</strong>.")
                    + Datos(entrevista, empresa, puesto),
                "Ver la postulación",
                urlRevisar);
        }

        // A la empresa: el candidato pidió otro horario
        public static string CambioSolicitado(string empresa, string candidato, string puesto, Entrevista entrevista, string motivo, string urlRevisar)
        {
            return PlantillasCorreo.Base(
                "El candidato pidió otro horario",
                $"Hola, {empresa}:",
                Parrafo($"{E(candidato)} no puede asistir a la entrevista para <strong>{E(puesto)}</strong> del {E(FechaLarga(entrevista))}.")
                    + Parrafo($"<strong>Motivo:</strong> {E(motivo)}")
                    + Parrafo("Puedes reprogramarla desde el detalle de la postulación."),
                "Reprogramar",
                urlRevisar);
        }
    }
}
