using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Tests.Controladores
{
    // BTP-RN-08 (tipo de puesto y habilidades), BTP-RN-09 (pausar) y BTP-RN-10 (filtros)
    public class OfertasControllerTests : IDisposable
    {
        private readonly Escenario _e = new();

        private VacantesController Controlador(ApplicationUser? usuario = null, params string[] roles)
        {
            return _e.Preparar(new VacantesController(_e.Db, _e.Usuarios), usuario, roles);
        }

        private async Task<List<Vacante>> BuscarAsync(BuscarVacantesViewModel filtro)
        {
            var resultado = await Controlador().Index(filtro);
            return Assert.IsType<BuscarVacantesViewModel>(Assert.IsType<ViewResult>(resultado).Model).Resultados;
        }

        private async Task<(Vacante Empleo, Vacante Aprendiz)> DosVacantesAsync()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("empresa@demo.mx"));
            var taller = await _e.CrearCategoriaAsync("Barbería");

            var empleo = await _e.CrearVacanteAsync(empresa, taller, "Barbero o barbera");
            empleo.Horario = Horario.Manana | Horario.Tarde;
            empleo.HabilidadesSolicitadas = "Corte clásico, fade";

            var aprendiz = await _e.CrearVacanteAsync(empresa, taller, "Aprendiz de barbería");
            aprendiz.TipoPuesto = TipoPuesto.Aprendiz;
            aprendiz.Horario = Horario.Tarde | Horario.FinesDeSemana;

            await _e.Db.SaveChangesAsync();
            return (empleo, aprendiz);
        }

        // BTP-RN-10
        [Fact]
        public async Task Buscar_PorTipoDePuestoAprendiz_SoloDevuelveAprendices()
        {
            await DosVacantesAsync();

            var resultados = await BuscarAsync(new BuscarVacantesViewModel { TipoPuesto = TipoPuesto.Aprendiz });

            Assert.Equal("Aprendiz de barbería", Assert.Single(resultados).Titulo);
        }

        // BTP-RN-10: una vacante con varias franjas aparece al filtrar por cualquiera de ellas
        [Theory]
        [InlineData(Horario.Manana, 1)]
        [InlineData(Horario.Tarde, 2)]
        [InlineData(Horario.FinesDeSemana, 1)]
        public async Task Buscar_PorHorario_IncluyeLasVacantesConEsaFranja(Horario franja, int esperadas)
        {
            await DosVacantesAsync();

            var resultados = await BuscarAsync(new BuscarVacantesViewModel { Horario = franja });

            Assert.Equal(esperadas, resultados.Count);
        }

        // BTP-RN-10: la palabra clave también busca en las habilidades solicitadas
        [Fact]
        public async Task Buscar_PorHabilidad_EncuentraLaVacante()
        {
            await DosVacantesAsync();

            var resultados = await BuscarAsync(new BuscarVacantesViewModel { Q = "fade" });

            Assert.Equal("Barbero o barbera", Assert.Single(resultados).Titulo);
        }

        // BTP-RNN-06: sin resultados el modelo queda vacío (la vista muestra el aviso)
        [Fact]
        public async Task Buscar_SinCoincidencias_DevuelveCeroResultados()
        {
            await DosVacantesAsync();

            var resultado = await Controlador().Index(new BuscarVacantesViewModel { Q = "repostería" });
            var modelo = Assert.IsType<BuscarVacantesViewModel>(Assert.IsType<ViewResult>(resultado).Model);

            Assert.Equal(0, modelo.TotalResultados);
            Assert.Empty(modelo.Resultados);
        }

        // BTP-RN-08: se guardan el tipo de puesto, las habilidades y el horario combinado
        [Fact]
        public async Task Crear_GuardaTipoDePuestoHabilidadesYHorario()
        {
            var usuario = await _e.CrearUsuarioAsync("empresa@demo.mx");
            await _e.CrearEmpresaAsync(usuario);
            var taller = await _e.CrearCategoriaAsync("Barbería");

            await Controlador(usuario, Roles.Empresa).Crear(
                new Vacante
                {
                    CategoriaId = taller.Id,
                    Titulo = "Aprendiz de barbería",
                    Descripcion = "Aprender el oficio.",
                    Requisitos = "Ganas de aprender.",
                    Ubicacion = "Tulancingo",
                    TipoPuesto = TipoPuesto.Aprendiz,
                    HabilidadesSolicitadas = "Puntualidad"
                },
                new List<Horario> { Horario.Tarde, Horario.FinesDeSemana });

            var guardada = await _e.Db.Vacantes.SingleAsync();
            Assert.Equal(TipoPuesto.Aprendiz, guardada.TipoPuesto);
            Assert.Equal("Puntualidad", guardada.HabilidadesSolicitadas);
            Assert.Equal(Horario.Tarde | Horario.FinesDeSemana, guardada.Horario);
        }

        // BTP-RN-09: pausada no se ve en el listado, pero conserva sus postulaciones
        [Fact]
        public async Task Pausar_OcultaDelListadoYConservaPostulaciones()
        {
            var usuario = await _e.CrearUsuarioAsync("empresa@demo.mx");
            var vacante = await _e.CrearVacanteAsync(await _e.CrearEmpresaAsync(usuario), await _e.CrearCategoriaAsync());
            var candidato = await _e.CrearCandidatoAsync(await _e.CrearUsuarioAsync("maria@correo.mx"));
            _e.Db.Postulaciones.Add(new Postulacion { VacanteId = vacante.Id, CandidatoId = candidato.Id });
            await _e.Db.SaveChangesAsync();

            await Controlador(usuario, Roles.Empresa).Cerrar(vacante.Id);

            Assert.Equal(EstatusVacante.Cerrada, (await _e.Db.Vacantes.SingleAsync()).Estatus);
            Assert.Equal("Pausada", EstatusVacante.Cerrada.Nombre());
            Assert.Empty(await BuscarAsync(new BuscarVacantesViewModel()));
            Assert.Equal(1, await _e.Db.Postulaciones.CountAsync());
        }

        // BTP-RN-09: solo se pausa una vacante publicada
        [Fact]
        public async Task Pausar_VacanteEnRevision_NoCambia()
        {
            var usuario = await _e.CrearUsuarioAsync("empresa@demo.mx");
            await _e.CrearVacanteAsync(await _e.CrearEmpresaAsync(usuario), await _e.CrearCategoriaAsync(), estatus: EstatusVacante.EnRevision);

            var controlador = Controlador(usuario, Roles.Empresa);
            await controlador.Cerrar(1);

            Assert.Equal(EstatusVacante.EnRevision, (await _e.Db.Vacantes.SingleAsync()).Estatus);
            Assert.Equal("Solo puedes pausar una vacante publicada.", controlador.TempData["Error"]);
        }

        // BTP-RN-09: al reanudar vuelve a publicarse
        [Fact]
        public async Task Reanudar_VacantePausada_VuelveAPublicarse()
        {
            var usuario = await _e.CrearUsuarioAsync("empresa@demo.mx");
            await _e.CrearVacanteAsync(await _e.CrearEmpresaAsync(usuario), await _e.CrearCategoriaAsync(), estatus: EstatusVacante.Cerrada);

            await Controlador(usuario, Roles.Empresa).Reabrir(1);

            Assert.Equal(EstatusVacante.Publicada, (await _e.Db.Vacantes.SingleAsync()).Estatus);
            Assert.Single(await BuscarAsync(new BuscarVacantesViewModel()));
        }

        public void Dispose() => _e.Dispose();
    }
}
