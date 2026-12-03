namespace BTP.Web.Models.ViewModels
{
    // Reporte de lo que pasó en la bolsa de trabajo durante un mes
    public class ReporteMensualViewModel
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string NombreMes { get; set; } = string.Empty;

        public IndicadoresMes Actual { get; set; } = new();
        public IndicadoresMes Anterior { get; set; } = new();

        // Postulaciones recibidas cada día del mes (índice 0 = día 1)
        public List<int> PostulacionesPorDia { get; set; } = new();

        public List<CategoriaConteo> PostulacionesPorCategoria { get; set; } = new();
        public List<VacanteSolicitada> VacantesMasSolicitadas { get; set; } = new();
        public List<EventoActividad> Actividad { get; set; } = new();
    }

    public class IndicadoresMes
    {
        public int UsuariosNuevos { get; set; }
        public int CandidatosNuevos { get; set; }
        public int EmpresasNuevas { get; set; }
        public int VacantesPublicadas { get; set; }
        public int Postulaciones { get; set; }
        public int Contrataciones { get; set; }

        // Porcentaje de postulaciones del mes que terminaron en contratación
        public int TasaContratacion => Postulaciones == 0 ? 0 : (int)Math.Round(Contrataciones * 100.0 / Postulaciones);
    }

    public class VacanteSolicitada
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Empresa { get; set; } = string.Empty;
        public int Postulaciones { get; set; }
    }

    public class EventoActividad
    {
        public DateTime Fecha { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string Icono { get; set; } = "bi-dot";
        public string Descripcion { get; set; } = string.Empty;

        // Dirección del panel para ver el detalle (opcional)
        public string? Controlador { get; set; }
        public int? Id { get; set; }
    }

    // ===================== Reporte por empresa =====================

    // Periodo que se consulta: todo el historial o un mes
    public class PeriodoReporte
    {
        public bool Todo { get; set; } = true;
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string Nombre { get; set; } = "Todo el historial";

        // Valor para la dirección: "todo" o "2026-11"
        public string Clave => Todo ? "todo" : $"{Anio}-{Mes:00}";

        // Límites del periodo (nulos cuando es todo el historial)
        public DateTime? Inicio { get; set; }
        public DateTime? Fin { get; set; }
    }

    // Una empresa en la tabla del reporte (cuenta las postulaciones recibidas en el periodo
    // según cómo van hoy)
    public class FilaEmpresaReporte
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Giro { get; set; } = string.Empty;
        public EstatusEmpresa Estatus { get; set; }

        public int VacantesActivas { get; set; }
        public int VacantesTotales { get; set; }

        public int Recibidas { get; set; }
        public int SinRevisar { get; set; }
        public int EnProceso { get; set; }
        public int Contratados { get; set; }
        public int NoSeleccionados { get; set; }
        public int Retiradas { get; set; }

        public DateTime? UltimaContratacion { get; set; }

        // Días que lleva esperando la postulación más antigua sin revisar
        public int? DiasSinRevisarMaximo { get; set; }

        // Porcentaje de postulaciones que terminaron en contratación
        public int Tasa => Porcentaje(Contratados);

        public int Porcentaje(int cantidad)
        {
            return Recibidas == 0 ? 0 : (int)Math.Round(cantidad * 100.0 / Recibidas);
        }

        // Texto corto de cómo va la empresa (siempre con texto, no solo color)
        public string Situacion =>
            Recibidas == 0 ? "Sin postulaciones"
            : Contratados > 0 ? "Está contratando"
            : SinRevisar + EnProceso > 0 ? "En proceso"
            : "Sin contrataciones";
    }

    public class ReporteEmpresasViewModel
    {
        public PeriodoReporte Periodo { get; set; } = new();
        public List<FilaEmpresaReporte> Empresas { get; set; } = new();

        public int TotalRecibidas => Empresas.Sum(e => e.Recibidas);
        public int TotalContratados => Empresas.Sum(e => e.Contratados);
        public int TotalSinRevisar => Empresas.Sum(e => e.SinRevisar);
        public int EmpresasQueContratan => Empresas.Count(e => e.Contratados > 0);
        public int EmpresasConPendientes => Empresas.Count(e => e.SinRevisar > 0);
        public int TasaGlobal => TotalRecibidas == 0 ? 0 : (int)Math.Round(TotalContratados * 100.0 / TotalRecibidas);
    }

    // Detalle de una empresa
    public class ReporteEmpresaViewModel
    {
        public PeriodoReporte Periodo { get; set; } = new();
        public FilaEmpresaReporte Resumen { get; set; } = new();

        public string PersonaContacto { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string CorreoContacto { get; set; } = string.Empty;
        public DateTime FechaRegistro { get; set; }

        public List<FilaVacanteReporte> Vacantes { get; set; } = new();
        public List<PersonaAceptada> Aceptados { get; set; } = new();
        public List<PostulacionPendiente> Pendientes { get; set; } = new();

        // Últimos 6 meses: postulaciones recibidas y contrataciones
        public List<MesTendencia> Tendencia { get; set; } = new();
    }

    public class FilaVacanteReporte
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public EstatusVacante Estatus { get; set; }
        public int Plazas { get; set; }
        public int Recibidas { get; set; }
        public int EnProceso { get; set; }
        public int Contratados { get; set; }
    }

    public class PersonaAceptada
    {
        public int CandidatoId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Vacante { get; set; } = string.Empty;
        public DateTime FechaPostulacion { get; set; }
        public DateTime FechaContratacion { get; set; }
    }

    public class PostulacionPendiente
    {
        public string Nombre { get; set; } = string.Empty;
        public string Vacante { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public int Dias { get; set; }
    }

    public class MesTendencia
    {
        public string Nombre { get; set; } = string.Empty;
        public int Postulaciones { get; set; }
        public int Contrataciones { get; set; }
    }
}
