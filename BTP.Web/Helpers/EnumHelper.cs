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

        public static string Tema(this EstatusPostulacion estatus) => estatus switch
        {
            EstatusPostulacion.EnRevision => "theme-info",
            EstatusPostulacion.Entrevista => "theme-primary",
            EstatusPostulacion.Contratado => "theme-success",
            EstatusPostulacion.NoSeleccionado => "theme-danger",
            EstatusPostulacion.Retirada => "theme-secondary",
            _ => "theme-warning"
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
