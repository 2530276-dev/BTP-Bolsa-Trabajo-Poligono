using System.Text;
using BTP.Tests.Apoyo;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;

namespace BTP.Tests.Unitarias
{
    // Reporte por empresa: postulaciones recibidas y personas aceptadas (Contratado)
    public class ReporteEmpresasTests : IDisposable
    {
        private readonly Escenario _e = new();
        private ServicioReportes Servicio => new(_e.Db);

        private async Task PostularAsync(Vacante vacante, string correo, string nombre, EstatusPostulacion estatus, DateTime fecha)
        {
            var candidato = await _e.CrearCandidatoAsync(await _e.CrearUsuarioAsync(correo, nombre));

            _e.Db.Postulaciones.Add(new Postulacion
            {
                VacanteId = vacante.Id,
                CandidatoId = candidato.Id,
                Estatus = estatus,
                FechaPostulacion = fecha,
                FechaActualizacion = fecha.AddDays(2)
            });

            await _e.Db.SaveChangesAsync();
        }

        // Barbería con 3 postulaciones (1 aceptada, 1 sin revisar, 1 no seleccionada) y otra empresa sin postulaciones
        private async Task<(Empresa Barberia, Vacante Vacante, Empresa Velas)> PrepararAsync()
        {
            var taller = await _e.CrearCategoriaAsync();
            var barberia = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("empresa@demo.mx"), nombre: "Barbería Don Chuy");
            var vacante = await _e.CrearVacanteAsync(barberia, taller);
            var velas = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("velas@demo.mx"), nombre: "Velas Luz");

            var octubre = new DateTime(2026, 10, 10);
            await PostularAsync(vacante, "rosa@correo.mx", "Rosa Pérez", EstatusPostulacion.Contratado, octubre);
            await PostularAsync(vacante, "jose@correo.mx", "José Ángel", EstatusPostulacion.Enviada, octubre);
            await PostularAsync(vacante, "dani@correo.mx", "Daniela Ruiz", EstatusPostulacion.NoSeleccionado, new DateTime(2026, 11, 3));

            return (barberia, vacante, velas);
        }

        [Fact]
        public async Task Empresas_TodoElHistorial_CuentaAceptadosYPendientes()
        {
            await PrepararAsync();

            var reporte = await Servicio.EmpresasAsync(ServicioReportes.Periodo(null));

            // La empresa que sí contrata va primero
            var barberia = reporte.Empresas[0];
            Assert.Equal("Barbería Don Chuy", barberia.Nombre);
            Assert.Equal(3, barberia.Recibidas);
            Assert.Equal(1, barberia.Contratados);
            Assert.Equal(1, barberia.SinRevisar);
            Assert.Equal(1, barberia.NoSeleccionados);
            Assert.Equal(33, barberia.Tasa);
            Assert.Equal("Está contratando", barberia.Situacion);

            var velas = Assert.Single(reporte.Empresas, e => e.Nombre == "Velas Luz");
            Assert.Equal(0, velas.Recibidas);
            Assert.Equal("Sin postulaciones", velas.Situacion);

            Assert.Equal(1, reporte.TotalContratados);
            Assert.Equal(1, reporte.EmpresasQueContratan);
            Assert.Equal(33, reporte.TasaGlobal);
        }

        [Fact]
        public async Task Empresas_UnMes_SoloCuentaLasPostulacionesDeEseMes()
        {
            await PrepararAsync();

            var reporte = await Servicio.EmpresasAsync(ServicioReportes.Periodo("2026-11"));

            var barberia = reporte.Empresas.Single(e => e.Nombre == "Barbería Don Chuy");
            Assert.Equal(1, barberia.Recibidas);
            Assert.Equal(0, barberia.Contratados);
            Assert.Equal("Noviembre 2026", reporte.Periodo.Nombre);
        }

        [Fact]
        public async Task Empresa_Detalle_ListaPersonasAceptadasYPendientes()
        {
            var (barberia, vacante, _) = await PrepararAsync();

            var reporte = await Servicio.EmpresaAsync(barberia.Id, ServicioReportes.Periodo(null));

            Assert.NotNull(reporte);
            var aceptada = Assert.Single(reporte!.Aceptados);
            Assert.Equal("Rosa Pérez", aceptada.Nombre);
            Assert.Equal(vacante.Titulo, aceptada.Vacante);

            var pendiente = Assert.Single(reporte.Pendientes);
            Assert.Equal("José Ángel", pendiente.Nombre);

            var fila = Assert.Single(reporte.Vacantes);
            Assert.Equal(3, fila.Recibidas);
            Assert.Equal(1, fila.Contratados);
            Assert.Equal(6, reporte.Tendencia.Count);
        }

        [Fact]
        public async Task Empresa_QueNoExiste_RegresaNulo()
        {
            Assert.Null(await Servicio.EmpresaAsync(999, ServicioReportes.Periodo(null)));
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData("", true)]
        [InlineData("todo", true)]
        [InlineData("2026-13", true)]
        [InlineData("2026-11", false)]
        public void Periodo_TextoDeLaDireccion(string? texto, bool esTodo)
        {
            var periodo = ServicioReportes.Periodo(texto);

            Assert.Equal(esTodo, periodo.Todo);
        }

        [Fact]
        public async Task ExportarCsv_IncluyeAceptadosYTotales()
        {
            await PrepararAsync();
            var reporte = await Servicio.EmpresasAsync(ServicioReportes.Periodo(null));

            var texto = Encoding.UTF8.GetString(ServicioReportes.ExportarEmpresasCsv(reporte));

            Assert.Contains("Barbería Don Chuy", texto);
            Assert.Contains("Contratados", texto);
            Assert.Contains("Total;", texto);
            Assert.Contains("33%", texto);
        }

        public void Dispose()
        {
            _e.Dispose();
        }
    }
}
