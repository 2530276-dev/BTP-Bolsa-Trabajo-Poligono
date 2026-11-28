using System.Text;
using BTP.Tests.Apoyo;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Mvc;
using AdminReportes = BTP.Web.Areas.Admin.Controllers.ReportesController;

namespace BTP.Tests.Unitarias
{
    // Reporte mensual del administrador (octubre de 2026 como mes de prueba)
    public class ReportesTests : IDisposable
    {
        private static readonly DateTime Octubre = new(2026, 10, 1);

        private readonly Escenario _e = new();
        private ServicioReportes Servicio => new(_e.Db);

        // Crea una postulación con fechas controladas
        private async Task<Postulacion> PostularAsync(Vacante vacante, string correo, DateTime fecha,
            EstatusPostulacion estatus = EstatusPostulacion.Enviada, DateTime? actualizacion = null)
        {
            var candidato = await _e.CrearCandidatoAsync(await _e.CrearUsuarioAsync(correo, "Candidato " + correo[..4]));
            var postulacion = new Postulacion
            {
                VacanteId = vacante.Id,
                CandidatoId = candidato.Id,
                FechaPostulacion = fecha,
                FechaActualizacion = actualizacion ?? fecha,
                Estatus = estatus
            };

            _e.Db.Postulaciones.Add(postulacion);
            await _e.Db.SaveChangesAsync();
            return postulacion;
        }

        private async Task<Vacante> VacanteAsync(string titulo = "Barbero o barbera", string categoria = "Barbería")
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync($"empresa{Guid.NewGuid():N}@demo.mx"));
            return await _e.CrearVacanteAsync(empresa, await _e.CrearCategoriaAsync(categoria), titulo);
        }

        [Fact]
        public async Task Indicadores_SoloCuentanLasPostulacionesDelMes()
        {
            var vacante = await VacanteAsync();
            await PostularAsync(vacante, "rosa@correo.mx", Octubre.AddDays(4));
            await PostularAsync(vacante, "luis@correo.mx", Octubre.AddDays(20));
            await PostularAsync(vacante, "ana1@correo.mx", Octubre.AddDays(-3));   // septiembre
            await PostularAsync(vacante, "beto@correo.mx", Octubre.AddMonths(1));  // noviembre

            var reporte = await Servicio.GenerarAsync(2026, 10);

            Assert.Equal(2, reporte.Actual.Postulaciones);
            Assert.Equal(1, reporte.Anterior.Postulaciones);
            Assert.Equal("Octubre 2026", reporte.NombreMes);
        }

        [Fact]
        public async Task PostulacionesPorDia_TieneUnValorPorCadaDiaDelMes()
        {
            var vacante = await VacanteAsync();
            await PostularAsync(vacante, "rosa@correo.mx", Octubre.AddDays(4).AddHours(10));
            await PostularAsync(vacante, "luis@correo.mx", Octubre.AddDays(4).AddHours(16));
            await PostularAsync(vacante, "ana1@correo.mx", Octubre.AddDays(30));

            var reporte = await Servicio.GenerarAsync(2026, 10);

            Assert.Equal(31, reporte.PostulacionesPorDia.Count);
            Assert.Equal(2, reporte.PostulacionesPorDia[4]);   // día 5
            Assert.Equal(1, reporte.PostulacionesPorDia[30]);  // día 31
            Assert.Equal(3, reporte.PostulacionesPorDia.Sum());
        }

        [Fact]
        public async Task Contrataciones_SeCuentanEnElMesEnQueSeMarcaron()
        {
            var vacante = await VacanteAsync();
            await PostularAsync(vacante, "rosa@correo.mx", Octubre.AddDays(-10), EstatusPostulacion.Contratado, Octubre.AddDays(2));
            await PostularAsync(vacante, "luis@correo.mx", Octubre.AddDays(5), EstatusPostulacion.Contratado, Octubre.AddDays(8));
            await PostularAsync(vacante, "ana1@correo.mx", Octubre.AddDays(6), EstatusPostulacion.Entrevista, Octubre.AddDays(9));

            var reporte = await Servicio.GenerarAsync(2026, 10);

            Assert.Equal(2, reporte.Actual.Contrataciones);
            Assert.Equal(2, reporte.Actual.Postulaciones);
            Assert.Equal(100, reporte.Actual.TasaContratacion);
        }

        [Fact]
        public async Task UsuariosNuevos_SeSeparanPorRol()
        {
            var candidato = await _e.CrearUsuarioAsync("rosa@correo.mx", "Rosa Pérez", Octubre.AddDays(3));
            var empresa = await _e.CrearUsuarioAsync("velas@demo.mx", "Martín Castillo", Octubre.AddDays(7));
            var anterior = await _e.CrearUsuarioAsync("viejo@correo.mx", "Usuario Viejo", Octubre.AddDays(-5));
            await _e.AsignarRolAsync(candidato, Roles.Candidato);
            await _e.AsignarRolAsync(empresa, Roles.Empresa);
            await _e.AsignarRolAsync(anterior, Roles.Candidato);

            var reporte = await Servicio.GenerarAsync(2026, 10);

            Assert.Equal(2, reporte.Actual.UsuariosNuevos);
            Assert.Equal(1, reporte.Actual.CandidatosNuevos);
            Assert.Equal(1, reporte.Actual.EmpresasNuevas);
            Assert.Equal(1, reporte.Anterior.CandidatosNuevos);
        }

        [Fact]
        public async Task Actividad_IncluyePostulacionesYCambiosDeEstatusDelMasRecienteAlMasAntiguo()
        {
            var vacante = await VacanteAsync();
            await PostularAsync(vacante, "rosa@correo.mx", Octubre.AddDays(2), EstatusPostulacion.Entrevista, Octubre.AddDays(6));

            var reporte = await Servicio.GenerarAsync(2026, 10);
            var eventos = reporte.Actividad.Where(e => e.Tipo is "Postulación" or "Seguimiento").ToList();

            Assert.Equal(2, eventos.Count);
            Assert.Equal("Seguimiento", eventos[0].Tipo);
            Assert.Contains("Entrevista", eventos[0].Descripcion);
            Assert.Equal("Postulación", eventos[1].Tipo);
            Assert.True(eventos[0].Fecha > eventos[1].Fecha);
        }

        [Fact]
        public async Task Actividad_LaEmpresaNoSeRepiteComoCuentaNueva()
        {
            var hoy = DateTime.Today;
            var duena = await _e.CrearUsuarioAsync("velas@demo.mx", "Martín Castillo", hoy);
            var sinDatos = await _e.CrearUsuarioAsync("nueva@demo.mx", "Laura Ramos", hoy);
            await _e.AsignarRolAsync(duena, Roles.Empresa);
            await _e.AsignarRolAsync(sinDatos, Roles.Empresa);
            await _e.CrearEmpresaAsync(duena);

            var reporte = await Servicio.GenerarAsync(hoy.Year, hoy.Month);

            var empresa = Assert.Single(reporte.Actividad, e => e.Tipo == "Empresa");
            var cuenta = Assert.Single(reporte.Actividad, e => e.Tipo == "Cuenta nueva");
            Assert.Contains("Martín Castillo registró la empresa", empresa.Descripcion);
            Assert.Contains("Laura Ramos", cuenta.Descripcion);
        }

        [Fact]
        public async Task VacantesMasSolicitadas_OrdenadasPorPostulaciones()
        {
            var barbero = await VacanteAsync("Barbero o barbera", "Barbería");
            var unas = await VacanteAsync("Aplicadora de uñas", "Uñas y belleza");
            await PostularAsync(unas, "rosa@correo.mx", Octubre.AddDays(1));
            await PostularAsync(unas, "luis@correo.mx", Octubre.AddDays(2));
            await PostularAsync(barbero, "ana1@correo.mx", Octubre.AddDays(3));

            var reporte = await Servicio.GenerarAsync(2026, 10);

            Assert.Equal("Aplicadora de uñas", reporte.VacantesMasSolicitadas[0].Titulo);
            Assert.Equal(2, reporte.VacantesMasSolicitadas[0].Postulaciones);
            Assert.Equal("Uñas y belleza", reporte.PostulacionesPorCategoria[0].Nombre);
        }

        [Fact]
        public void ExportarCsv_TieneBomEncabezadosYEscapaPuntoYComa()
        {
            var reporte = new ReporteMensualViewModel
            {
                NombreMes = "Octubre 2026",
                Actividad = new List<EventoActividad>
                {
                    new() { Fecha = Octubre.AddDays(1), Tipo = "Vacante", Descripcion = "Barbería; Don Chuy publicó" }
                }
            };

            var bytes = ServicioReportes.ExportarCsv(reporte);
            var texto = Encoding.UTF8.GetString(bytes);

            Assert.Equal(0xEF, bytes[0]);
            Assert.Contains("Reporte mensual BTP;Octubre 2026", texto);
            Assert.Contains("Fecha;Hora;Tipo;Descripción", texto);
            Assert.Contains("\"Barbería; Don Chuy publicó\"", texto);
        }

        [Fact]
        public async Task Controlador_MesInvalido_UsaElMesActual()
        {
            var admin = await _e.CrearUsuarioAsync("admin@btp.mx");
            var controlador = _e.Preparar(new AdminReportes(Servicio), admin, Roles.Administrador);

            var resultado = await controlador.Index(2026, 13);

            var modelo = Assert.IsType<ReporteMensualViewModel>(Assert.IsType<ViewResult>(resultado).Model);
            Assert.Equal(DateTime.Today.Month, modelo.Mes);
            Assert.Equal(DateTime.Today.Year, modelo.Anio);
        }

        public void Dispose() => _e.Dispose();
    }
}
