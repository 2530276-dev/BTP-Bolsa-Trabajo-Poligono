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
