using System.Text;
using BTP.Tests.Apoyo;
using BTP.Web.Models;
using BTP.Web.Services;
using Microsoft.AspNetCore.Mvc;
using AdminExportaciones = BTP.Web.Areas.Admin.Controllers.ExportacionesController;

namespace BTP.Tests.Unitarias
{
    // BTP-RI-05: exportaciones de participantes, negocios, ofertas y postulaciones
    public class ExportacionesTests : IDisposable
    {
        private readonly Escenario _e = new();
        private ServicioExportaciones Servicio => new(_e.Db);

        [Fact]
        public async Task Participantes_FiltraPorEstatusDelPerfil()
        {
            var visible = await _e.CrearCandidatoAsync(await _e.CrearUsuarioAsync("jose@correo.mx", "José Ángel Ramírez"));
            visible.MostrarPerfilANegocios = true;
            await _e.CrearCandidatoAsync(await _e.CrearUsuarioAsync("daniela@correo.mx", "Daniela Cruz"));
            await _e.Db.SaveChangesAsync();

            var tabla = await Servicio.GenerarAsync(new FiltroExportacion
            {
                Tipo = TipoExportacion.Participantes,
                Estatus = ServicioExportaciones.PerfilVisible
            });

            var fila = Assert.Single(tabla.Filas);
            Assert.Equal("Participantes", tabla.Titulo);
            Assert.Contains("jose@correo.mx", fila);
            Assert.Equal("Visible", fila[tabla.Columnas.IndexOf("Perfil")]);
        }

        [Fact]
        public async Task Negocios_FiltraPorEstatusYMuestraPersonaDeContacto()
        {
            await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("chuy@demo.mx"), EstatusEmpresa.Aprobada, "Barbería Don Chuy");
            await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("velas@demo.mx"), EstatusEmpresa.Pendiente, "Velas Luz");

            var tabla = await Servicio.GenerarAsync(new FiltroExportacion
            {
                Tipo = TipoExportacion.Negocios,
                Estatus = nameof(EstatusEmpresa.Pendiente)
            });

            var fila = Assert.Single(tabla.Filas);
            Assert.Equal("Velas Luz", fila[0]);
            Assert.Equal("Luis Hernández", fila[tabla.Columnas.IndexOf("Persona de contacto")]);
            Assert.Equal("Pendiente de validación", tabla.Estatus);
        }

        // El periodo se cuenta por fecha de publicación y "Hasta" incluye todo ese día
        [Fact]
        public async Task Ofertas_FiltraPorPeriodoIncluyendoElDiaFinal()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("chuy@demo.mx"));
            var taller = await _e.CrearCategoriaAsync("Barbería");
            var dentro = await _e.CrearVacanteAsync(empresa, taller, "Aprendiz de barbería");
            dentro.FechaPublicacion = new DateTime(2026, 11, 30, 18, 45, 0);
            dentro.TipoPuesto = TipoPuesto.Aprendiz;
            var fuera = await _e.CrearVacanteAsync(empresa, taller, "Barbero o barbera");
            fuera.FechaPublicacion = new DateTime(2026, 12, 1, 9, 0, 0);
            await _e.Db.SaveChangesAsync();

            var tabla = await Servicio.GenerarAsync(new FiltroExportacion
            {
                Tipo = TipoExportacion.Ofertas,
                Desde = new DateTime(2026, 11, 1),
                Hasta = new DateTime(2026, 11, 30)
            });

            var fila = Assert.Single(tabla.Filas);
            Assert.Equal("Aprendiz de barbería", fila[0]);
            Assert.Equal("Aprendiz", fila[tabla.Columnas.IndexOf("Tipo de puesto")]);
            Assert.Equal("Del 01/11/2026 al 30/11/2026", tabla.Periodo);
        }

        [Fact]
        public async Task Postulaciones_FiltraPorEstatus()
        {
            var vacante = await _e.CrearVacanteAsync(
                await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("chuy@demo.mx")),
                await _e.CrearCategoriaAsync());
            var maria = await _e.CrearCandidatoAsync(await _e.CrearUsuarioAsync("maria@correo.mx", "María Fernanda López"));
            var jose = await _e.CrearCandidatoAsync(await _e.CrearUsuarioAsync("jose@correo.mx", "José Ángel Ramírez"));
            _e.Db.Postulaciones.Add(new Postulacion { VacanteId = vacante.Id, CandidatoId = maria.Id, Estatus = EstatusPostulacion.Contratado });
            _e.Db.Postulaciones.Add(new Postulacion { VacanteId = vacante.Id, CandidatoId = jose.Id, Estatus = EstatusPostulacion.Enviada });
            await _e.Db.SaveChangesAsync();

            var tabla = await Servicio.GenerarAsync(new FiltroExportacion
            {
                Tipo = TipoExportacion.Postulaciones,
                Estatus = nameof(EstatusPostulacion.Contratado)
            });

            Assert.Equal("María Fernanda López", Assert.Single(tabla.Filas)[1]);
        }

        // Excel: BOM para acentos, encabezados, total y protección contra fórmulas
        [Fact]
        public void ExportarCsv_TieneBomEncabezadosTotalYEscapaFormulas()
        {
            var tabla = new TablaExportacion
            {
                Titulo = "Negocios",
                Periodo = "Todo el periodo",
                Columnas = new() { "Negocio", "Giro" },
                Filas = new() { new() { "=HYPERLINK(\"x\")", "Barbería; estética" } }
            };

            var bytes = ServicioExportaciones.ExportarCsv(tabla);
            var texto = Encoding.UTF8.GetString(bytes);

            Assert.Equal(0xEF, bytes[0]);
            Assert.Contains("Negocio;Giro", texto);
            Assert.Contains("\"'=HYPERLINK(\"\"x\"\")\"", texto);
            Assert.Contains("\"Barbería; estética\"", texto);
            Assert.Contains("Total;1", texto);
        }

        [Fact]
        public void Validar_DesdePosteriorAHasta_DevuelveError()
        {
            var error = AdminExportaciones.Validar(new FiltroExportacion
            {
                Tipo = TipoExportacion.Ofertas,
                Desde = new DateTime(2026, 12, 1),
                Hasta = new DateTime(2026, 11, 1)
            });

            Assert.Equal("La fecha «Desde» no puede ser posterior a «Hasta».", error);
        }

        [Fact]
        public async Task Excel_DevuelveArchivoCsv()
        {
            var controlador = _e.Preparar(new AdminExportaciones(Servicio), null);

            var resultado = await controlador.Excel(new FiltroExportacion { Tipo = TipoExportacion.Negocios });

            var archivo = Assert.IsType<FileContentResult>(resultado);
            Assert.Equal("text/csv", archivo.ContentType);
            Assert.StartsWith("BTP_Negocios_", archivo.FileDownloadName);
        }

        public void Dispose() => _e.Dispose();
    }
}
