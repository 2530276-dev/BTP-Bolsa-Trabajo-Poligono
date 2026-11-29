using System.Text.Encodings.Web;
using System.Text.Unicode;
using BTP.Web.Helpers;
using BTP.Web.Models;

namespace BTP.Web.Services
{
    // Mensajes de correo con el diseño de BTP (estilos en línea para que se vean bien en Gmail/Outlook)
    public static class PlantillasCorreo
    {
        // Codifica el texto del usuario para que no se pueda inyectar HTML (deja acentos y ñ normales)
        private static readonly HtmlEncoder Codificador = HtmlEncoder.Create(UnicodeRanges.All);

        private static string E(string? texto) => Codificador.Encode(texto ?? string.Empty);

        public static string Base(string titulo, string saludo, string contenidoHtml, string? textoBoton = null, string? urlBoton = null)
        {
            var boton = string.IsNullOrEmpty(textoBoton) || string.IsNullOrEmpty(urlBoton)
                ? string.Empty
                : $@"
                <p style=""margin:28px 0 8px;"">
                    <a href=""{E(urlBoton)}"" style=""background:#0b7368;color:#ffffff;text-decoration:none;padding:12px 22px;border-radius:8px;font-weight:bold;display:inline-block;"">{E(textoBoton)}</a>
                </p>";

            return $@"<!DOCTYPE html>
<html lang=""es-MX"">
<head>
    <meta charset=""utf-8"" />
    <title>{E(titulo)}</title>
</head>
<body style=""margin:0;padding:0;background:#f6f8f7;font-family:Segoe UI,Arial,sans-serif;color:#1f2a28;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""background:#f6f8f7;padding:24px 0;"">
        <tr>
            <td align=""center"">
                <table role=""presentation"" width=""600"" cellspacing=""0"" cellpadding=""0"" style=""max-width:600px;width:100%;background:#ffffff;border-radius:12px;overflow:hidden;border:1px solid #dfe7e5;"">
                    <tr>
                        <td style=""background:#0b7368;padding:20px 28px;color:#ffffff;"">
                            <strong style=""font-size:20px;"">BTP</strong>
                            <span style=""font-size:13px;opacity:.85;""> · Bolsa de Trabajo Polígono</span>
                        </td>
                    </tr>
                    <tr>
                        <td style=""padding:28px;"">
                            <h1 style=""font-size:22px;margin:0 0 16px;color:#073b36;"">{E(titulo)}</h1>
                            <p style=""margin:0 0 12px;"">{E(saludo)}</p>
                            {contenidoHtml}
                            {boton}
                        </td>
                    </tr>
                    <tr>
                        <td style=""background:#fdf0d5;padding:16px 28px;font-size:12px;color:#6b4103;"">
                            Centro de Desarrollo Comunitario Polígono Guadalupe · Tulancingo, Hgo.<br />
                            Recibiste este correo porque tienes una cuenta en la Bolsa de Trabajo Polígono.
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";
        }

        private static string Parrafo(string html) => $@"<p style=""margin:0 0 12px;line-height:1.5;"">{html}</p>";

        public static string Bienvenida(string nombre, bool esEmpresa, string urlPerfil)
        {
            var texto = esEmpresa
                ? "Ya puedes registrar los datos de tu empresa. El Centro los validará y después podrás publicar vacantes para las personas egresadas de nuestros talleres."
                : "Ya puedes completar tu perfil, subir tu CV y postularte a vacantes relacionadas con los talleres del Centro: barbería, uñas, velas, Lengua de Señas Mexicana y más.";

            return Base(
                "¡Bienvenido a BTP!",
                $"Hola, {nombre}:",
                Parrafo(E(texto)),
                esEmpresa ? "Registrar mi empresa" : "Completar mi perfil",
                urlPerfil);
        }

        public static string NuevaPostulacion(string empresa, string vacante, string candidato, string urlRevisar)
        {
            return Base(
                "Tienes una nueva postulación",
                $"Hola, {empresa}:",
                Parrafo($"<strong>{E(candidato)}</strong> se postuló a tu vacante <strong>{E(vacante)}</strong>.") +
                Parrafo("Revisa su perfil y actualiza el estatus para que sepa cómo va su proceso."),
                "Revisar postulación",
                urlRevisar);
        }

        public static string CambioEstatus(string candidato, string vacante, string empresa, EstatusPostulacion estatus, string? notas, string urlPostulaciones)
        {
            var comentario = string.IsNullOrWhiteSpace(notas)
                ? string.Empty
                : $@"<p style=""margin:0 0 12px;padding:12px 16px;background:#effaf8;border-left:4px solid #0f8a7c;border-radius:6px;""><strong>Mensaje de la empresa:</strong><br />{E(notas)}</p>";

            return Base(
                "Tu postulación cambió de estatus",
                $"Hola, {candidato}:",
                Parrafo($"Tu postulación a <strong>{E(vacante)}</strong> en <strong>{E(empresa)}</strong> ahora está en: <strong>{E(estatus.Nombre())}</strong>.") +
                comentario,
                "Ver mis postulaciones",
                urlPostulaciones);
        }

        public static string EmpresaAprobada(string empresa, string urlPublicar)
        {
            return Base(
                "Tu empresa fue aprobada",
                $"Hola, {empresa}:",
                Parrafo("El Centro de Desarrollo Comunitario validó tus datos. Ya puedes publicar vacantes en la Bolsa de Trabajo Polígono."),
                "Publicar una vacante",
                urlPublicar);
        }

        public static string EmpresaRechazada(string empresa, string motivo, string urlPerfil)
        {
            return Base(
                "Revisa los datos de tu empresa",
                $"Hola, {empresa}:",
                Parrafo("El Centro no pudo validar tu registro por el siguiente motivo:") +
                Parrafo($"<em>{E(motivo)}</em>") +
                Parrafo("Corrige tus datos y se enviarán de nuevo a revisión."),
                "Corregir mis datos",
                urlPerfil);
        }

        public static string VacantePublicada(string empresa, string vacante, string urlVacante)
        {
            return Base(
                "Tu vacante ya está publicada",
                $"Hola, {empresa}:",
                Parrafo($"La vacante <strong>{E(vacante)}</strong> ya es visible para las personas que buscan empleo."),
                "Ver vacante",
                urlVacante);
        }

        public static string VacanteRechazada(string empresa, string vacante, string motivo, string urlEditar)
        {
            return Base(
                "Tu vacante necesita cambios",
                $"Hola, {empresa}:",
                Parrafo($"La vacante <strong>{E(vacante)}</strong> no se publicó. Observaciones del Centro:") +
                Parrafo($"<em>{E(motivo)}</em>"),
                "Editar vacante",
                urlEditar);
        }

        // BTP-RN-18: el Centro verificó una constancia
        public static string ConstanciaVerificada(string nombre, string taller, string urlDocumentos)
        {
            return Base(
                "Tu constancia fue verificada",
                $"Hola, {nombre}:",
                Parrafo($"El Centro de Desarrollo Comunitario revisó tu constancia del taller <strong>{E(taller)}</strong> y la marcó como <strong>Verificada por el Centro</strong>.")
                    + Parrafo("Los negocios que vean tu perfil verán esta insignia junto al taller."),
                "Ver mis constancias",
                urlDocumentos);
        }

        // BTP-RN-18: el Centro rechazó una constancia (con motivo)
        public static string ConstanciaRechazada(string nombre, string taller, string motivo, string urlDocumentos)
        {
            return Base(
                "Revisa tu constancia",
                $"Hola, {nombre}:",
                Parrafo($"El Centro no pudo verificar tu constancia del taller <strong>{E(taller)}</strong>.")
                    + Parrafo($"<strong>Motivo:</strong> {E(motivo)}")
                    + Parrafo("Puedes subir una nueva constancia desde tu perfil."),
                "Subir otra constancia",
                urlDocumentos);
        }

        // BTP-RN-15: un negocio quiere contactar al participante.
        // El participante contesta directo al negocio; su correo no se le muestra al negocio.
        public static string MensajeDeNegocio(
            string participante,
            string negocio,
            string personaContacto,
            string telefonoNegocio,
            string correoNegocio,
            string mensaje,
            string urlNegocio)
        {
            return Base(
                $"{negocio} quiere contactarte",
                $"Hola, {participante}:",
                Parrafo($"<strong>{E(negocio)}</strong> vio tu perfil en la Bolsa de Trabajo Polígono y te envió este mensaje:")
                    + $@"<blockquote style=""margin:0 0 16px;padding:12px 16px;border-left:4px solid #0b7368;background:#effaf8;white-space:pre-line;"">{E(mensaje)}</blockquote>"
                    + Parrafo($"Si te interesa, comunícate con <strong>{E(personaContacto)}</strong> al teléfono <strong>{E(telefonoNegocio)}</strong> o al correo <strong>{E(correoNegocio)}</strong>.")
                    + Parrafo("BTP no compartió tu correo con el negocio. Tú decides si le contestas."),
                "Ver al negocio en BTP",
                urlNegocio);
        }

        public static string RestablecerContrasena(string nombre, string urlRestablecer)
        {
            return Base(
                "Restablece tu contraseña",
                $"Hola, {nombre}:",
                Parrafo("Recibimos una solicitud para cambiar la contraseña de tu cuenta. Si no fuiste tú, ignora este correo.") +
                Parrafo("El enlace vence en 3 horas."),
                "Crear nueva contraseña",
                urlRestablecer);
        }
    }
}
