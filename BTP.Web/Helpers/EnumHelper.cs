using System.ComponentModel.DataAnnotations;
using System.Reflection;
using BTP.Web.Models;

namespace BTP.Web.Helpers
{
    public static class EnumHelper
    {
        // Devuelve el texto de [Display(Name = "...")] de un valor enum
        public static string Nombre(this Enum valor)
        {
            var miembro = valor.GetType().GetMember(valor.ToString()).FirstOrDefault();
            var display = miembro?.GetCustomAttribute<DisplayAttribute>();
            return display?.GetName() ?? valor.ToString();
        }

        // BTP-RN-05 / BTP-RN-10: franjas de horario que no son "Ninguno"
        public static readonly Horario[] FranjasDeHorario =
        {
            Horario.Manana,
            Horario.Tarde,
            Horario.FinesDeSemana
        };

        // Separa un horario combinado (Mañana + Tarde) en sus franjas
        public static List<Horario> Separar(this Horario horario)
        {
            return FranjasDeHorario
                .Where(franja => (horario & franja) == franja)
                .ToList();
        }

        // Une las franjas elegidas en un solo valor para guardarlo
        public static Horario Combinar(IEnumerable<Horario>? franjas)
        {
            var resultado = Horario.Ninguno;

            foreach (var franja in franjas ?? Enumerable.Empty<Horario>())
            {
                if (FranjasDeHorario.Contains(franja))
                {
                    resultado |= franja;
                }
            }

            return resultado;
        }

        // Texto legible: "Mañana, Tarde"
        public static string Texto(this Horario horario)
        {
            var franjas = horario.Separar();
            return franjas.Count == 0
                ? "Sin indicar"
                : string.Join(", ", franjas.Select(f => f.Nombre()));
        }

        // Clase de color de Bootstrap 6 (theme-*) para cada estatus
        public static string Tema(this EstatusEmpresa estatus) => estatus switch
        {
            EstatusEmpresa.Aprobada => "theme-success",
            EstatusEmpresa.Rechazada => "theme-danger",
            _ => "theme-warning"
        };

        public static string Tema(this EstatusVacante estatus) => estatus switch
        {
            EstatusVacante.Publicada => "theme-success",
            EstatusVacante.Rechazada => "theme-danger",
            EstatusVacante.Cerrada => "theme-secondary",
            _ => "theme-warning"
        };

        // BTP-RN-18
        public static string Tema(this EstatusConstancia estatus) => estatus switch
        {
            EstatusConstancia.Verificada => "theme-success",
            EstatusConstancia.Rechazada => "theme-danger",
            _ => "theme-warning"
        };

        public static string Tema(this EstatusPostulacion estatus) => estatus switch
        {
            EstatusPostulacion.EnRevision => "theme-info",
            EstatusPostulacion.Entrevista => "theme-primary",
            EstatusPostulacion.Contratado => "theme-success",
            EstatusPostulacion.NoSeleccionado => "theme-danger",
            EstatusPostulacion.Retirada => "theme-secondary",
            _ => "theme-warning"
        };

        // Módulo de entrevistas
        public static string Tema(this EstadoEntrevista estado) => estado switch
        {
            EstadoEntrevista.Confirmada => "theme-success",
            EstadoEntrevista.CambioSolicitado => "theme-warning",
            EstadoEntrevista.Cancelada => "theme-danger",
            EstadoEntrevista.Realizada => "theme-secondary",
            _ => "theme-info"
        };

        // Ícono de línea (Bootstrap Icons) para cada modalidad de entrevista
        public static string Icono(this ModalidadEntrevista modalidad) => modalidad switch
        {
            ModalidadEntrevista.EnLinea => "bi-camera-video",
            ModalidadEntrevista.Telefonica => "bi-telephone",
            _ => "bi-geo-alt"
        };

        public static string Salario(decimal? minimo, decimal? maximo)
        {
            if (minimo.HasValue && maximo.HasValue)
            {
                return $"{minimo.Value:C0} – {maximo.Value:C0} al mes";
            }

            if (minimo.HasValue)
            {
                return $"Desde {minimo.Value:C0} al mes";
            }

            if (maximo.HasValue)
            {
                return $"Hasta {maximo.Value:C0} al mes";
            }

            return "Salario a convenir";
        }
    }
}
