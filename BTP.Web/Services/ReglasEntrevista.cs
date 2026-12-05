using BTP.Web.Models;
using BTP.Web.Models.ViewModels;

namespace BTP.Web.Services
{
    // Reglas del módulo de entrevistas. Son funciones sin base de datos para poder probarlas solas.
    public static class ReglasEntrevista
    {
        public const int DuracionMinima = 15;
        public const int DuracionMaxima = 120;
        public const int LargoMaximoNotas = 500;
        public const int LargoMaximoMotivo = 300;

        // Una entrevista "activa" todavía está por suceder
        public static readonly EstadoEntrevista[] EstadosActivos =
        {
            EstadoEntrevista.Programada,
            EstadoEntrevista.Confirmada,
            EstadoEntrevista.CambioSolicitado
        };

        public static bool EsActiva(EstadoEntrevista estado)
        {
            return EstadosActivos.Contains(estado);
        }

        // La empresa solo agenda en postulaciones "En revisión" o "Entrevista" (preseleccionada)
        public static bool PostulacionPermiteAgendar(EstatusPostulacion estatus)
        {
            return estatus is EstatusPostulacion.EnRevision or EstatusPostulacion.Entrevista;
        }

        // Momento de la entrevista en hora de México
        public static DateTime Inicio(DateOnly fecha, TimeOnly hora)
        {
            return fecha.ToDateTime(hora);
        }

        public static bool YaPaso(Entrevista entrevista, DateTime ahoraMexico)
        {
            return Inicio(entrevista.Fecha, entrevista.Hora) <= ahoraMexico;
        }

        // El candidato confirma una entrevista programada (o cambia de opinión después de pedir otro horario)
        public static bool CandidatoPuedeConfirmar(Entrevista entrevista, DateTime ahoraMexico)
        {
            return entrevista.Estado is EstadoEntrevista.Programada or EstadoEntrevista.CambioSolicitado
                && !YaPaso(entrevista, ahoraMexico);
        }

        // El candidato pide otro horario a una entrevista programada o confirmada
        public static bool CandidatoPuedePedirCambio(Entrevista entrevista, DateTime ahoraMexico)
        {
            return entrevista.Estado is EstadoEntrevista.Programada or EstadoEntrevista.Confirmada
                && !YaPaso(entrevista, ahoraMexico);
        }

        // La empresa la marca como realizada cuando ya pasó la hora
        public static bool EmpresaPuedeMarcarRealizada(Entrevista entrevista, DateTime ahoraMexico)
        {
            return EsActiva(entrevista.Estado) && YaPaso(entrevista, ahoraMexico);
        }

        // Solo direcciones completas que empiezan con http:// o https://
        public static bool EnlaceValido(string? enlace)
        {
            if (string.IsNullOrWhiteSpace(enlace))
            {
                return false;
            }

            return Uri.TryCreate(enlace.Trim(), UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && !string.IsNullOrEmpty(uri.Host);
        }

        // Revisa el formulario de la empresa. Devuelve (campo, mensaje) por cada error.
        // "ahoraMexico" es la fecha y hora actuales de Tulancingo (HoraMexico.Ahora()).
        public static List<(string Campo, string Mensaje)> Validar(EntrevistaFormulario formulario, DateTime ahoraMexico)
        {
            var errores = new List<(string Campo, string Mensaje)>();

            if (formulario.Fecha == null)
            {
                errores.Add((nameof(formulario.Fecha), "Elige la fecha."));
            }

            if (formulario.Hora == null)
            {
                errores.Add((nameof(formulario.Hora), "Elige la hora."));
            }

            if (formulario.Fecha != null && formulario.Hora != null
                && Inicio(formulario.Fecha.Value, formulario.Hora.Value) <= ahoraMexico)
            {
                errores.Add((nameof(formulario.Fecha), "La fecha y hora ya pasaron. Elige un momento futuro (hora de Tulancingo)."));
            }

            if (formulario.DuracionMinutos < DuracionMinima || formulario.DuracionMinutos > DuracionMaxima)
            {
                errores.Add((nameof(formulario.DuracionMinutos), $"La duración debe ser de {DuracionMinima} a {DuracionMaxima} minutos."));
            }

            if (!Enum.IsDefined(formulario.Modalidad))
            {
                errores.Add((nameof(formulario.Modalidad), "Elige una modalidad válida."));
            }

            if (formulario.Modalidad == ModalidadEntrevista.Presencial && string.IsNullOrWhiteSpace(formulario.Lugar))
            {
                errores.Add((nameof(formulario.Lugar), "Escribe el lugar de la entrevista presencial."));
            }

            if (formulario.Modalidad == ModalidadEntrevista.EnLinea)
            {
                if (string.IsNullOrWhiteSpace(formulario.Enlace))
                {
                    errores.Add((nameof(formulario.Enlace), "Escribe el enlace de la reunión en línea."));
                }
                else if (!EnlaceValido(formulario.Enlace))
                {
                    errores.Add((nameof(formulario.Enlace), "El enlace debe empezar con http:// o https://"));
                }
            }

            if (formulario.Notas != null && formulario.Notas.Length > LargoMaximoNotas)
            {
                errores.Add((nameof(formulario.Notas), $"Las notas no deben pasar de {LargoMaximoNotas} caracteres."));
            }

            return errores;
        }

        // Copia el formulario a la entrevista. Solo guarda el lugar o el enlace que corresponde a la modalidad.
        public static void Aplicar(EntrevistaFormulario formulario, Entrevista entrevista)
        {
            entrevista.Fecha = formulario.Fecha!.Value;
            entrevista.Hora = formulario.Hora!.Value;
            entrevista.DuracionMinutos = formulario.DuracionMinutos;
            entrevista.Modalidad = formulario.Modalidad;
            entrevista.Lugar = formulario.Modalidad == ModalidadEntrevista.Presencial
                ? Limpiar(formulario.Lugar)
                : null;
            entrevista.Enlace = formulario.Modalidad == ModalidadEntrevista.EnLinea
                ? Limpiar(formulario.Enlace)
                : null;
            entrevista.Notas = Limpiar(formulario.Notas);
        }

        // Quita espacios y deja null si queda vacío
        public static string? Limpiar(string? texto)
        {
            return string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        }

        // Recorta un motivo al largo máximo
        public static string? Motivo(string? texto)
        {
            var limpio = Limpiar(texto);
            return limpio != null && limpio.Length > LargoMaximoMotivo
                ? limpio[..LargoMaximoMotivo]
                : limpio;
        }
    }
}
