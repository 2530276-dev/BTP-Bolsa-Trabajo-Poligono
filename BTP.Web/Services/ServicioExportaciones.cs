using System.ComponentModel.DataAnnotations;
using System.Text;
using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Services
{
    // BTP-RI-05: qué se puede exportar
    public enum TipoExportacion
    {
        [Display(Name = "Participantes")]
        Participantes = 0,

        [Display(Name = "Negocios")]
        Negocios = 1,

        [Display(Name = "Ofertas")]
        Ofertas = 2,

        [Display(Name = "Postulaciones")]
        Postulaciones = 3
    }

    // BTP-RI-05: filtros de periodo y estatus
    public class FiltroExportacion
    {
        public TipoExportacion Tipo { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Desde")]
        public DateTime? Desde { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Hasta")]
        public DateTime? Hasta { get; set; }

        [Display(Name = "Estatus")]
        public string? Estatus { get; set; }
    }

    // Tabla lista para Excel (CSV) o PDF
    public class TablaExportacion
    {
        public string Titulo { get; set; } = string.Empty;
        public string Periodo { get; set; } = string.Empty;
        public string Estatus { get; set; } = "Todos";
        public List<string> Columnas { get; set; } = new();
        public List<List<string>> Filas { get; set; } = new();

        public string NombreArchivo(string extension) =>
            $"BTP_{Titulo.Replace(' ', '_')}_{DateTime.Now:yyyy-MM-dd}{extension}";
    }

    // BTP-RI-05: exportaciones del panel de administración en Excel (CSV) y PDF
    public class ServicioExportaciones
    {
        // Estatus de participante (no es un enum guardado: se calcula)
        public const string PerfilVisible = "Visible";
        public const string PerfilPrivado = "Privado";
        public const string PerfilRetirado = "Retirado";
        public const string CuentaSuspendida = "Suspendida";

        private readonly ApplicationDbContext _db;

        public ServicioExportaciones(ApplicationDbContext db)
        {
            _db = db;
        }

        // Opciones de estatus de cada tipo (valor que viaja en el formulario, texto que se ve)
        public static List<(string Valor, string Texto)> OpcionesEstatus(TipoExportacion tipo) => tipo switch
        {
            TipoExportacion.Participantes => new()
            {
                (PerfilVisible, "Perfil visible para negocios"),
                (PerfilPrivado, "Perfil privado"),
                (PerfilRetirado, "Perfil retirado por el Centro"),
                (CuentaSuspendida, "Cuenta suspendida")
            },
            TipoExportacion.Negocios => Opciones<EstatusEmpresa>(),
            TipoExportacion.Ofertas => Opciones<EstatusVacante>(),
            _ => Opciones<EstatusPostulacion>()
        };

        public async Task<TablaExportacion> GenerarAsync(FiltroExportacion filtro)
        {
            var tabla = filtro.Tipo switch
            {
                TipoExportacion.Participantes => await ParticipantesAsync(filtro),
                TipoExportacion.Negocios => await NegociosAsync(filtro),
                TipoExportacion.Ofertas => await OfertasAsync(filtro),
                _ => await PostulacionesAsync(filtro)
            };

            tabla.Titulo = ((Enum)filtro.Tipo).Nombre();
            tabla.Periodo = TextoPeriodo(filtro);
            tabla.Estatus = OpcionesEstatus(filtro.Tipo)
                .Where(o => o.Valor == filtro.Estatus)
                .Select(o => o.Texto)
                .FirstOrDefault() ?? "Todos";

            return tabla;
        }

        // ----- Participantes -----
        private async Task<TablaExportacion> ParticipantesAsync(FiltroExportacion filtro)
        {
            var (desde, hasta) = Rango(filtro);

            var participantes = await _db.Candidatos
                .Include(c => c.Usuario)
                .Include(c => c.TalleresCursados)
                    .ThenInclude(t => t.Categoria)
                .Include(c => c.Constancias)
                .Where(c => c.Usuario!.FechaRegistro >= desde && c.Usuario.FechaRegistro < hasta)
                .AsNoTracking()
                .ToListAsync();

            var filas = participantes
                .Select(c => new { Candidato = c, Estatus = EstatusParticipante(c) })
                .Where(x => string.IsNullOrEmpty(filtro.Estatus) || x.Estatus == filtro.Estatus)
                .OrderBy(x => x.Candidato.NombreCompleto)
                .Select(x => new List<string>
                {
                    x.Candidato.NombreCompleto,
                    x.Candidato.Usuario?.Email ?? string.Empty,
                    Comodines.FormatoTelefono(x.Candidato.Telefono),
                    x.Candidato.Colonia,
                    string.Join(", ", x.Candidato.TalleresCursados.Select(t => t.Categoria?.Nombre).OrderBy(n => n)),
                    x.Candidato.Disponibilidad.Texto(),
                    x.Candidato.Constancias.Count(k => k.Estatus == EstatusConstancia.Verificada).ToString(),
                    x.Estatus,
                    x.Candidato.Usuario?.FechaRegistro.ToString("dd/MM/yyyy") ?? string.Empty
                })
                .ToList();

            return new TablaExportacion
            {
                Columnas = new() { "Nombre", "Correo", "Teléfono", "Colonia", "Talleres", "Disponibilidad", "Constancias verificadas", "Perfil", "Registro" },
                Filas = filas
            };
        }

        public static string EstatusParticipante(Candidato candidato)
        {
            if (candidato.Usuario?.MotivoSuspension != null)
            {
                return CuentaSuspendida;
            }

            if (candidato.PerfilRetirado)
            {
                return PerfilRetirado;
            }

            return candidato.MostrarPerfilANegocios ? PerfilVisible : PerfilPrivado;
        }

        // ----- Negocios -----
        private async Task<TablaExportacion> NegociosAsync(FiltroExportacion filtro)
        {
            var (desde, hasta) = Rango(filtro);
            var consulta = _db.Empresas
                .Include(e => e.Vacantes)
                .Where(e => e.FechaRegistro >= desde && e.FechaRegistro < hasta)
                .AsNoTracking();

            if (Enum.TryParse<EstatusEmpresa>(filtro.Estatus, out var estatus))
            {
                consulta = consulta.Where(e => e.Estatus == estatus);
            }

            var negocios = await consulta.OrderBy(e => e.NombreComercial).ToListAsync();

            return new TablaExportacion
            {
                Columnas = new() { "Negocio", "Giro", "Persona de contacto", "Teléfono", "Correo", "Dirección", "Estatus", "Vacantes", "Registro" },
                Filas = negocios.Select(e => new List<string>
                {
                    e.NombreComercial,
                    e.Giro,
                    e.PersonaContacto,
                    Comodines.FormatoTelefono(e.Telefono),
                    e.CorreoContacto,
                    e.Direccion,
                    e.Estatus.Nombre(),
                    e.Vacantes.Count.ToString(),
                    e.FechaRegistro.ToString("dd/MM/yyyy")
                }).ToList()
            };
        }

        // ----- Ofertas -----
        private async Task<TablaExportacion> OfertasAsync(FiltroExportacion filtro)
        {
            var (desde, hasta) = Rango(filtro);
            var consulta = _db.Vacantes
                .Include(v => v.Empresa)
                .Include(v => v.Categoria)
                .Include(v => v.Postulaciones)
                .Where(v => v.FechaPublicacion >= desde && v.FechaPublicacion < hasta)
                .AsNoTracking();

            if (Enum.TryParse<EstatusVacante>(filtro.Estatus, out var estatus))
            {
                consulta = consulta.Where(v => v.Estatus == estatus);
            }

            var ofertas = await consulta.OrderByDescending(v => v.FechaPublicacion).ToListAsync();

            return new TablaExportacion
            {
                Columnas = new() { "Puesto", "Negocio", "Taller", "Tipo de puesto", "Horario", "Estatus", "Postulaciones", "Publicada", "Cierre" },
                Filas = ofertas.Select(v => new List<string>
                {
                    v.Titulo,
                    v.Empresa?.NombreComercial ?? string.Empty,
                    v.Categoria?.Nombre ?? string.Empty,
                    v.TipoPuesto.Nombre(),
                    v.Horario.Texto(),
                    v.Estatus.Nombre(),
                    v.Postulaciones.Count.ToString(),
                    v.FechaPublicacion.ToString("dd/MM/yyyy"),
                    v.FechaCierre?.ToString("dd/MM/yyyy") ?? "Sin fecha"
                }).ToList()
            };
        }

        // ----- Postulaciones -----
        private async Task<TablaExportacion> PostulacionesAsync(FiltroExportacion filtro)
        {
            var (desde, hasta) = Rango(filtro);
            var consulta = _db.Postulaciones
                .Include(p => p.Candidato)
                .Include(p => p.Vacante)
                    .ThenInclude(v => v!.Empresa)
                .Where(p => p.FechaPostulacion >= desde && p.FechaPostulacion < hasta)
                .AsNoTracking();

            if (Enum.TryParse<EstatusPostulacion>(filtro.Estatus, out var estatus))
            {
                consulta = consulta.Where(p => p.Estatus == estatus);
            }

            var postulaciones = await consulta.OrderByDescending(p => p.FechaPostulacion).ToListAsync();

            return new TablaExportacion
            {
                Columnas = new() { "Fecha", "Participante", "Puesto", "Negocio", "Estatus", "Última actualización" },
                Filas = postulaciones.Select(p => new List<string>
                {
                    p.FechaPostulacion.ToString("dd/MM/yyyy"),
                    p.Candidato?.NombreCompleto ?? string.Empty,
                    p.Vacante?.Titulo ?? string.Empty,
                    p.Vacante?.Empresa?.NombreComercial ?? string.Empty,
                    p.Estatus.Nombre(),
                    p.FechaActualizacion.ToString("dd/MM/yyyy")
                }).ToList()
            };
        }

        // ----- Excel (CSV con acentos, igual que el reporte mensual) -----
        public static byte[] ExportarCsv(TablaExportacion tabla)
        {
            var csv = new StringBuilder();

            csv.AppendLine($"{Celda("BTP · " + tabla.Titulo)};{Celda(tabla.Periodo)};{Celda("Estatus: " + tabla.Estatus)}");
            csv.AppendLine();
            csv.AppendLine(string.Join(";", tabla.Columnas.Select(Celda)));

            foreach (var fila in tabla.Filas)
            {
                csv.AppendLine(string.Join(";", fila.Select(Celda)));
            }

            csv.AppendLine();
            csv.AppendLine($"Total;{tabla.Filas.Count}");

            // Con BOM para que Excel muestre bien los acentos
            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        }

        private static string Celda(string? texto)
        {
            var limpio = (texto ?? string.Empty).Replace("\"", "\"\"");

            // Evita que Excel interprete el texto como fórmula
            if (limpio.Length > 0 && "=+-@".Contains(limpio[0]))
            {
                limpio = "'" + limpio;
            }

            return limpio.Contains(';') || limpio.Contains('"') || limpio.Contains('\n') ? $"\"{limpio}\"" : limpio;
        }

        private static (DateTime Desde, DateTime Hasta) Rango(FiltroExportacion filtro)
        {
            var desde = filtro.Desde?.Date ?? DateTime.MinValue;
            var hasta = filtro.Hasta?.Date.AddDays(1) ?? DateTime.MaxValue;
            return (desde, hasta);
        }

        private static string TextoPeriodo(FiltroExportacion filtro)
        {
            if (filtro.Desde == null && filtro.Hasta == null)
            {
                return "Todo el periodo";
            }

            var desde = filtro.Desde?.ToString("dd/MM/yyyy") ?? "el inicio";
            var hasta = filtro.Hasta?.ToString("dd/MM/yyyy") ?? "hoy";
            return $"Del {desde} al {hasta}";
        }

        private static List<(string Valor, string Texto)> Opciones<T>() where T : struct, Enum =>
            Enum.GetValues<T>().Select(e => (e.ToString(), ((Enum)e).Nombre())).ToList();
    }
}
