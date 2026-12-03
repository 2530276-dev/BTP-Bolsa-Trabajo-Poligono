using System.Globalization;
using System.Text;
using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Services
{
    // Arma el reporte mensual del administrador con los datos que ya guarda la app:
    // fechas de registro de usuarios y empresas, publicación de vacantes y postulaciones.
    public class ServicioReportes
    {
        private const int MaximoEventos = 300;

        private readonly ApplicationDbContext _db;

        public ServicioReportes(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<ReporteMensualViewModel> GenerarAsync(int anio, int mes)
        {
            var inicio = new DateTime(anio, mes, 1);
            var fin = inicio.AddMonths(1);

            var reporte = new ReporteMensualViewModel
            {
                Anio = anio,
                Mes = mes,
                NombreMes = NombreDelMes(anio, mes),
                Actual = await IndicadoresAsync(inicio, fin),
                Anterior = await IndicadoresAsync(inicio.AddMonths(-1), inicio)
            };

            // Postulaciones del mes (se agrupan en memoria: son pocas por mes)
            var postulaciones = await _db.Postulaciones
                .Include(p => p.Candidato)
                .Include(p => p.Vacante)
                    .ThenInclude(v => v!.Empresa)
                .Include(p => p.Vacante)
                    .ThenInclude(v => v!.Categoria)
                .Where(p => p.FechaPostulacion >= inicio && p.FechaPostulacion < fin)
                .AsNoTracking()
                .ToListAsync();

            var diasDelMes = DateTime.DaysInMonth(anio, mes);
            reporte.PostulacionesPorDia = Enumerable.Range(1, diasDelMes)
                .Select(dia => postulaciones.Count(p => p.FechaPostulacion.Day == dia))
                .ToList();

            reporte.PostulacionesPorCategoria = postulaciones
                .Where(p => p.Vacante?.Categoria != null)
                .GroupBy(p => p.Vacante!.CategoriaId)
                .Select(g => new CategoriaConteo
                {
                    Id = g.Key ?? 0,
                    Nombre = g.First().Vacante!.Categoria!.Nombre,
                    Icono = g.First().Vacante!.Categoria!.Icono,
                    Total = g.Count()
                })
                .OrderByDescending(c => c.Total)
                .ThenBy(c => c.Nombre)
                .ToList();

            reporte.VacantesMasSolicitadas = postulaciones
                .Where(p => p.Vacante != null)
                .GroupBy(p => p.VacanteId)
                .Select(g => new VacanteSolicitada
                {
                    Id = g.Key,
                    Titulo = g.First().Vacante!.Titulo,
                    Empresa = g.First().Vacante!.Empresa?.NombreComercial ?? string.Empty,
                    Postulaciones = g.Count()
                })
                .OrderByDescending(v => v.Postulaciones)
                .ThenBy(v => v.Titulo)
                .Take(5)
                .ToList();

            reporte.Actividad = await ActividadAsync(inicio, fin);

            return reporte;
        }

        // ----- Indicadores de un periodo -----

        private async Task<IndicadoresMes> IndicadoresAsync(DateTime inicio, DateTime fin)
        {
            // El administrador no cuenta como usuario nuevo de la bolsa
            var rolesNuevos = (await RolesDeUsuariosNuevosAsync(inicio, fin))
                .Where(r => r.Rol != Roles.Administrador)
                .ToList();

            return new IndicadoresMes
            {
                UsuariosNuevos = rolesNuevos.Count,
                CandidatosNuevos = rolesNuevos.Count(r => r.Rol == Roles.Candidato),
                EmpresasNuevas = rolesNuevos.Count(r => r.Rol == Roles.Empresa),

                VacantesPublicadas = await _db.Vacantes
                    .CountAsync(v => v.FechaPublicacion >= inicio && v.FechaPublicacion < fin
                        && (v.Estatus == EstatusVacante.Publicada || v.Estatus == EstatusVacante.Cerrada)),

                Postulaciones = await _db.Postulaciones
                    .CountAsync(p => p.FechaPostulacion >= inicio && p.FechaPostulacion < fin),

                // Se cuenta en el mes en que la empresa marcó "Contratado"
                Contrataciones = await _db.Postulaciones
                    .CountAsync(p => p.Estatus == EstatusPostulacion.Contratado
                        && p.FechaActualizacion >= inicio && p.FechaActualizacion < fin)
            };
        }

        private async Task<List<(string Id, string Nombre, string Rol, DateTime Fecha)>> RolesDeUsuariosNuevosAsync(DateTime inicio, DateTime fin)
        {
            var usuarios = await _db.Users
                .Where(u => u.FechaRegistro >= inicio && u.FechaRegistro < fin)
                .Select(u => new { u.Id, u.NombreCompleto, u.FechaRegistro })
                .ToListAsync();

            var ids = usuarios.Select(u => u.Id).ToList();

            var roles = await (
                    from usuarioRol in _db.UserRoles
                    join rol in _db.Roles on usuarioRol.RoleId equals rol.Id
                    where ids.Contains(usuarioRol.UserId)
                    select new { usuarioRol.UserId, rol.Name })
                .ToListAsync();

            return usuarios
                .Select(u => (
                    u.Id,
                    u.NombreCompleto,
                    roles.FirstOrDefault(r => r.UserId == u.Id)?.Name ?? "Sin rol",
                    u.FechaRegistro))
                .ToList();
        }

        // ----- Bitácora de actividad del mes -----

        private async Task<List<EventoActividad>> ActividadAsync(DateTime inicio, DateTime fin)
        {
            var eventos = new List<EventoActividad>();

            // Empresas registradas (con sus datos)
            var empresas = await _db.Empresas
                .Include(e => e.Usuario)
                .Where(e => e.FechaRegistro >= inicio && e.FechaRegistro < fin)
                .AsNoTracking()
                .ToListAsync();

            eventos.AddRange(empresas.Select(e => new EventoActividad
            {
                Fecha = e.FechaRegistro,
                Tipo = "Empresa",
                Icono = "bi-building-add",
                Descripcion = $"{e.Usuario?.NombreCompleto} registró la empresa «{e.NombreComercial}» (estatus actual: {e.Estatus.Nombre()}).",
                Controlador = "Empresas",
                Id = e.Id
            }));

            // Para no repetir: la cuenta de quien ya registró su empresa no se anota aparte
            var usuariosConEmpresa = await _db.Empresas
                .Select(e => e.UsuarioId)
                .ToListAsync();

            // Cuentas nuevas
            foreach (var usuario in await RolesDeUsuariosNuevosAsync(inicio, fin))
            {
                if (usuario.Rol == Roles.Administrador || usuariosConEmpresa.Contains(usuario.Id))
                {
                    continue;
                }

                eventos.Add(new EventoActividad
                {
                    Fecha = usuario.Fecha,
                    Tipo = "Cuenta nueva",
                    Icono = "bi-person-plus",
                    Descripcion = usuario.Rol == Roles.Empresa
                        ? $"{usuario.Nombre} creó una cuenta de empresa (aún no registra los datos de su empresa)."
                        : $"{usuario.Nombre} creó una cuenta de candidato."
                });
            }

            // Vacantes enviadas o publicadas
            var vacantes = await _db.Vacantes
                .Include(v => v.Empresa)
                .Where(v => v.FechaPublicacion >= inicio && v.FechaPublicacion < fin)
                .AsNoTracking()
                .ToListAsync();

            eventos.AddRange(vacantes.Select(v => new EventoActividad
            {
                Fecha = v.FechaPublicacion,
                Tipo = "Vacante",
                Icono = "bi-briefcase",
                Descripcion = $"{v.Empresa?.NombreComercial} envió la vacante «{v.Titulo}» (estatus actual: {v.Estatus.Nombre()}).",
                Controlador = "Vacantes",
                Id = v.Id
            }));

            // Postulaciones y cambios de estatus
            var postulaciones = await _db.Postulaciones
                .Include(p => p.Candidato)
                .Include(p => p.Vacante)
                    .ThenInclude(v => v!.Empresa)
                .Where(p => (p.FechaPostulacion >= inicio && p.FechaPostulacion < fin)
                    || (p.FechaActualizacion >= inicio && p.FechaActualizacion < fin))
                .AsNoTracking()
                .ToListAsync();

            foreach (var p in postulaciones)
            {
                if (p.FechaPostulacion >= inicio && p.FechaPostulacion < fin)
                {
                    eventos.Add(new EventoActividad
                    {
                        Fecha = p.FechaPostulacion,
                        Tipo = "Postulación",
                        Icono = "bi-send",
                        Descripcion = $"{p.Candidato?.NombreCompleto} se postuló a «{p.Vacante?.Titulo}» en {p.Vacante?.Empresa?.NombreComercial}.",
                        Controlador = "Vacantes",
                        Id = p.VacanteId
                    });
                }

                var huboCambio = p.Estatus != EstatusPostulacion.Enviada
                    && p.FechaActualizacion > p.FechaPostulacion.AddSeconds(1)
                    && p.FechaActualizacion >= inicio && p.FechaActualizacion < fin;

                if (huboCambio)
                {
                    var descripcion = p.Estatus == EstatusPostulacion.Retirada
                        ? $"{p.Candidato?.NombreCompleto} retiró su postulación a «{p.Vacante?.Titulo}»."
                        : $"{p.Vacante?.Empresa?.NombreComercial} cambió la postulación de {p.Candidato?.NombreCompleto} a «{p.Estatus.Nombre()}».";

                    eventos.Add(new EventoActividad
                    {
                        Fecha = p.FechaActualizacion,
                        Tipo = p.Estatus == EstatusPostulacion.Contratado ? "Contratación" : "Seguimiento",
                        Icono = p.Estatus == EstatusPostulacion.Contratado ? "bi-trophy" : "bi-arrow-repeat",
                        Descripcion = descripcion,
                        Controlador = "Vacantes",
                        Id = p.VacanteId
                    });
                }
            }

            return eventos
                .OrderByDescending(e => e.Fecha)
                .Take(MaximoEventos)
                .ToList();
        }

        // ===================== Reporte por empresa =====================
        // Cuenta las postulaciones que recibió cada empresa en el periodo
        // y cómo van hoy: sin revisar, en proceso, contratadas (aceptadas), no seleccionadas o retiradas.

        // "2026-11" = noviembre de 2026; vacío o "todo" = todo el historial
        public static PeriodoReporte Periodo(string? periodo)
        {
            if (!string.IsNullOrWhiteSpace(periodo)
                && DateTime.TryParseExact(periodo, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            {
                return Periodo(fecha.Year, fecha.Month);
            }

            return Periodo(null, null);
        }

        public static PeriodoReporte Periodo(int? anio, int? mes)
        {
            var hoy = DateTime.Today;

            if (anio is null || mes is null || mes < 1 || mes > 12 || anio < 2000 || anio > hoy.Year + 1)
            {
                return new PeriodoReporte
                {
                    Todo = true,
                    Anio = hoy.Year,
                    Mes = hoy.Month,
                    Nombre = "Todo el historial"
                };
            }

            var inicio = new DateTime(anio.Value, mes.Value, 1);

            return new PeriodoReporte
            {
                Todo = false,
                Anio = anio.Value,
                Mes = mes.Value,
                Nombre = NombreDelMes(anio.Value, mes.Value),
                Inicio = inicio,
                Fin = inicio.AddMonths(1)
            };
        }

        public async Task<ReporteEmpresasViewModel> EmpresasAsync(PeriodoReporte periodo)
        {
            var empresas = await _db.Empresas
                .Where(e => e.Estatus == EstatusEmpresa.Aprobada || e.Vacantes.Any())
                .AsNoTracking()
                .ToListAsync();

            var vacantes = await _db.Vacantes
                .AsNoTracking()
                .ToListAsync();

            var postulaciones = await PostulacionesDelPeriodoAsync(periodo, empresaId: null);

            var filas = empresas
                .Select(e => ArmarFila(
                    e,
                    vacantes.Where(v => v.EmpresaId == e.Id).ToList(),
                    postulaciones.Where(p => p.Vacante!.EmpresaId == e.Id).ToList()))
                .OrderByDescending(f => f.Contratados)
                .ThenByDescending(f => f.Recibidas)
                .ThenBy(f => f.Nombre)
                .ToList();

            return new ReporteEmpresasViewModel
            {
                Periodo = periodo,
                Empresas = filas
            };
        }

        public async Task<ReporteEmpresaViewModel?> EmpresaAsync(int empresaId, PeriodoReporte periodo)
        {
            var empresa = await _db.Empresas
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == empresaId);

            if (empresa == null)
            {
                return null;
            }

            var vacantes = await _db.Vacantes
                .Where(v => v.EmpresaId == empresaId)
                .OrderByDescending(v => v.FechaPublicacion)
                .AsNoTracking()
                .ToListAsync();

            var postulaciones = await PostulacionesDelPeriodoAsync(periodo, empresaId);
            var hoy = DateTime.Today;

            var reporte = new ReporteEmpresaViewModel
            {
                Periodo = periodo,
                Resumen = ArmarFila(empresa, vacantes, postulaciones),
                PersonaContacto = empresa.PersonaContacto,
                Telefono = empresa.Telefono,
                CorreoContacto = empresa.CorreoContacto,
                FechaRegistro = empresa.FechaRegistro,

                Vacantes = vacantes
                    .Select(v =>
                    {
                        var deLaVacante = postulaciones.Where(p => p.VacanteId == v.Id).ToList();

                        return new FilaVacanteReporte
                        {
                            Id = v.Id,
                            Titulo = v.Titulo,
                            Estatus = v.Estatus,
                            Plazas = v.Plazas,
                            Recibidas = deLaVacante.Count,
                            EnProceso = deLaVacante.Count(p => EstaEnProceso(p.Estatus) || p.Estatus == EstatusPostulacion.Enviada),
                            Contratados = deLaVacante.Count(p => p.Estatus == EstatusPostulacion.Contratado)
                        };
                    })
                    .ToList(),

                Aceptados = postulaciones
                    .Where(p => p.Estatus == EstatusPostulacion.Contratado)
                    .OrderByDescending(p => p.FechaActualizacion)
                    .Select(p => new PersonaAceptada
                    {
                        CandidatoId = p.CandidatoId,
                        Nombre = p.Candidato?.NombreCompleto ?? "Participante",
                        Vacante = p.Vacante?.Titulo ?? string.Empty,
                        FechaPostulacion = p.FechaPostulacion,
                        FechaContratacion = p.FechaActualizacion
                    })
                    .ToList(),

                Pendientes = postulaciones
                    .Where(p => p.Estatus == EstatusPostulacion.Enviada)
                    .OrderBy(p => p.FechaPostulacion)
                    .Select(p => new PostulacionPendiente
                    {
                        Nombre = p.Candidato?.NombreCompleto ?? "Participante",
                        Vacante = p.Vacante?.Titulo ?? string.Empty,
                        Fecha = p.FechaPostulacion,
                        Dias = (hoy - p.FechaPostulacion.Date).Days
                    })
                    .ToList()
            };

            // Tendencia de los últimos 6 meses (sin importar el periodo elegido)
            var inicioTendencia = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-5);

            var historial = await _db.Postulaciones
                .Where(p => p.Vacante!.EmpresaId == empresaId
                    && (p.FechaPostulacion >= inicioTendencia || p.FechaActualizacion >= inicioTendencia))
                .Select(p => new { p.FechaPostulacion, p.FechaActualizacion, p.Estatus })
                .ToListAsync();

            for (var i = 0; i < 6; i++)
            {
                var inicioMes = inicioTendencia.AddMonths(i);
                var finMes = inicioMes.AddMonths(1);
                var nombre = inicioMes.ToString("MMM yyyy", new CultureInfo("es-MX")).Replace(".", "");

                reporte.Tendencia.Add(new MesTendencia
                {
                    Nombre = char.ToUpper(nombre[0]) + nombre[1..],
                    Postulaciones = historial.Count(p => p.FechaPostulacion >= inicioMes && p.FechaPostulacion < finMes),
                    Contrataciones = historial.Count(p => p.Estatus == EstatusPostulacion.Contratado
                        && p.FechaActualizacion >= inicioMes && p.FechaActualizacion < finMes)
                });
            }

            return reporte;
        }

        public static byte[] ExportarEmpresasCsv(ReporteEmpresasViewModel reporte)
        {
            var csv = new StringBuilder();

            csv.AppendLine($"Reporte por empresa BTP;{Celda(reporte.Periodo.Nombre)}");
            csv.AppendLine("Se cuentan las postulaciones recibidas en el periodo según su estatus actual");
            csv.AppendLine();
            csv.AppendLine("Empresa;Giro;Estatus de la empresa;Vacantes activas;Postulaciones recibidas;Sin revisar;En proceso;Contratados;No seleccionados;Retiradas;% de contratación;Última contratación;Situación");

            foreach (var fila in reporte.Empresas)
            {
                csv.AppendLine(string.Join(";",
                    Celda(fila.Nombre),
                    Celda(fila.Giro),
                    Celda(fila.Estatus.Nombre()),
                    fila.VacantesActivas,
                    fila.Recibidas,
                    fila.SinRevisar,
                    fila.EnProceso,
                    fila.Contratados,
                    fila.NoSeleccionados,
                    fila.Retiradas,
                    $"{fila.Tasa}%",
                    fila.UltimaContratacion?.ToString("dd/MM/yyyy") ?? "",
                    Celda(fila.Situacion)));
            }

            csv.AppendLine(string.Join(";",
                "Total",
                "",
                "",
                reporte.Empresas.Sum(e => e.VacantesActivas),
                reporte.TotalRecibidas,
                reporte.TotalSinRevisar,
                reporte.Empresas.Sum(e => e.EnProceso),
                reporte.TotalContratados,
                reporte.Empresas.Sum(e => e.NoSeleccionados),
                reporte.Empresas.Sum(e => e.Retiradas),
                $"{reporte.TasaGlobal}%",
                "",
                ""));

            // Con BOM para que Excel muestre bien los acentos
            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        }

        private async Task<List<Postulacion>> PostulacionesDelPeriodoAsync(PeriodoReporte periodo, int? empresaId)
        {
            var consulta = _db.Postulaciones
                .Include(p => p.Candidato)
                .Include(p => p.Vacante)
                .AsNoTracking()
                .AsQueryable();

            if (empresaId != null)
            {
                consulta = consulta.Where(p => p.Vacante!.EmpresaId == empresaId);
            }

            if (!periodo.Todo && periodo.Inicio != null && periodo.Fin != null)
            {
                consulta = consulta.Where(p => p.FechaPostulacion >= periodo.Inicio && p.FechaPostulacion < periodo.Fin);
            }

            return await consulta.ToListAsync();
        }

        private static FilaEmpresaReporte ArmarFila(Empresa empresa, List<Vacante> vacantes, List<Postulacion> postulaciones)
        {
            var hoy = DateTime.Today;
            var sinRevisar = postulaciones.Where(p => p.Estatus == EstatusPostulacion.Enviada).ToList();
            var contratadas = postulaciones.Where(p => p.Estatus == EstatusPostulacion.Contratado).ToList();

            return new FilaEmpresaReporte
            {
                Id = empresa.Id,
                Nombre = empresa.NombreComercial,
                Giro = empresa.Giro,
                Estatus = empresa.Estatus,
                VacantesActivas = vacantes.Count(v => v.Estatus == EstatusVacante.Publicada),
                VacantesTotales = vacantes.Count,
                Recibidas = postulaciones.Count,
                SinRevisar = sinRevisar.Count,
                EnProceso = postulaciones.Count(p => EstaEnProceso(p.Estatus)),
                Contratados = contratadas.Count,
                NoSeleccionados = postulaciones.Count(p => p.Estatus == EstatusPostulacion.NoSeleccionado),
                Retiradas = postulaciones.Count(p => p.Estatus == EstatusPostulacion.Retirada),
                UltimaContratacion = contratadas.Count == 0 ? null : contratadas.Max(p => p.FechaActualizacion),
                DiasSinRevisarMaximo = sinRevisar.Count == 0 ? null : sinRevisar.Max(p => (hoy - p.FechaPostulacion.Date).Days)
            };
        }

        private static bool EstaEnProceso(EstatusPostulacion estatus)
        {
            return estatus == EstatusPostulacion.EnRevision || estatus == EstatusPostulacion.Entrevista;
        }

        // ----- Exportar a CSV (se abre en Excel) -----

        public static byte[] ExportarCsv(ReporteMensualViewModel reporte)
        {
            var csv = new StringBuilder();

            csv.AppendLine($"Reporte mensual BTP;{reporte.NombreMes}");
            csv.AppendLine();
            csv.AppendLine("Indicador;Este mes;Mes anterior");
            csv.AppendLine($"Usuarios nuevos;{reporte.Actual.UsuariosNuevos};{reporte.Anterior.UsuariosNuevos}");
            csv.AppendLine($"Candidatos nuevos;{reporte.Actual.CandidatosNuevos};{reporte.Anterior.CandidatosNuevos}");
            csv.AppendLine($"Empresas nuevas;{reporte.Actual.EmpresasNuevas};{reporte.Anterior.EmpresasNuevas}");
            csv.AppendLine($"Vacantes publicadas;{reporte.Actual.VacantesPublicadas};{reporte.Anterior.VacantesPublicadas}");
            csv.AppendLine($"Postulaciones;{reporte.Actual.Postulaciones};{reporte.Anterior.Postulaciones}");
            csv.AppendLine($"Contrataciones;{reporte.Actual.Contrataciones};{reporte.Anterior.Contrataciones}");
            csv.AppendLine();
            csv.AppendLine("Fecha;Hora;Tipo;Descripción");

            foreach (var evento in reporte.Actividad.OrderBy(e => e.Fecha))
            {
                csv.AppendLine(string.Join(";",
                    evento.Fecha.ToString("dd/MM/yyyy"),
                    evento.Fecha.ToString("HH:mm"),
                    Celda(evento.Tipo),
                    Celda(evento.Descripcion)));
            }

            // Con BOM para que Excel muestre bien los acentos
            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        }

        private static string Celda(string texto)
        {
            var limpio = texto.Replace("\"", "\"\"");
            return limpio.Contains(';') || limpio.Contains('"') ? $"\"{limpio}\"" : limpio;
        }

        public static string NombreDelMes(int anio, int mes)
        {
            var nombre = new DateTime(anio, mes, 1).ToString("MMMM yyyy", new CultureInfo("es-MX"));
            return char.ToUpper(nombre[0]) + nombre[1..];
        }
    }
}
