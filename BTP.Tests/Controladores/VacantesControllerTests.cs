using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Tests.Controladores
{
    // Módulo de vacantes: búsqueda pública y publicación por empresas
    public class VacantesControllerTests : IDisposable
    {
        private readonly Escenario _e = new();

        private VacantesController Controlador(ApplicationUser? usuario = null, params string[] roles)
        {
            return _e.Preparar(new VacantesController(_e.Db, _e.Usuarios), usuario, roles);
        }

        private async Task<BuscarVacantesViewModel> BuscarAsync(BuscarVacantesViewModel filtro)
        {
            var resultado = await Controlador().Index(filtro);
            var vista = Assert.IsType<ViewResult>(resultado);
            return Assert.IsType<BuscarVacantesViewModel>(vista.Model);
        }

        [Fact]
        public async Task Index_SoloMuestraVacantesPublicadasYVigentes()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("empresa@demo.mx"));
            var categoria = await _e.CrearCategoriaAsync();

            await _e.CrearVacanteAsync(empresa, categoria, "Vigente");
            await _e.CrearVacanteAsync(empresa, categoria, "Vencida", fechaCierre: DateTime.Today.AddDays(-1));
            await _e.CrearVacanteAsync(empresa, categoria, "En revisión", EstatusVacante.EnRevision);
            await _e.CrearVacanteAsync(empresa, categoria, "Cerrada", EstatusVacante.Cerrada);

            var modelo = await BuscarAsync(new BuscarVacantesViewModel());

            var vacante = Assert.Single(modelo.Resultados);
            Assert.Equal("Vigente", vacante.Titulo);
        }

        [Fact]
        public async Task Index_FiltraPorCategoria()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("empresa@demo.mx"));
            var barberia = await _e.CrearCategoriaAsync("Barbería");
            var unas = await _e.CrearCategoriaAsync("Uñas y belleza");

            await _e.CrearVacanteAsync(empresa, barberia, "Barbero");
            await _e.CrearVacanteAsync(empresa, unas, "Aplicadora de uñas");

            var modelo = await BuscarAsync(new BuscarVacantesViewModel { CategoriaId = unas.Id });

            Assert.Equal("Aplicadora de uñas", Assert.Single(modelo.Resultados).Titulo);
        }

        [Fact]
        public async Task Index_BuscaPorPalabraYModalidad()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("empresa@demo.mx"));
            var categoria = await _e.CrearCategoriaAsync();

            await _e.CrearVacanteAsync(empresa, categoria, "Elaboración de velas", modalidad: Modalidad.Remoto);
            await _e.CrearVacanteAsync(empresa, categoria, "Barbero", modalidad: Modalidad.Presencial);

            var porTexto = await BuscarAsync(new BuscarVacantesViewModel { Q = "velas" });
            var porModalidad = await BuscarAsync(new BuscarVacantesViewModel { Modalidad = Modalidad.Presencial });

            Assert.Equal("Elaboración de velas", Assert.Single(porTexto.Resultados).Titulo);
            Assert.Equal("Barbero", Assert.Single(porModalidad.Resultados).Titulo);
        }

        [Fact]
        public async Task Index_PaginaDeNueveEnNueve()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("empresa@demo.mx"));
            var categoria = await _e.CrearCategoriaAsync();

            for (var i = 1; i <= 12; i++)
            {
                await _e.CrearVacanteAsync(empresa, categoria, $"Vacante {i}");
            }

            var pagina2 = await BuscarAsync(new BuscarVacantesViewModel { Pagina = 2 });

            Assert.Equal(12, pagina2.TotalResultados);
            Assert.Equal(2, pagina2.TotalPaginas);
            Assert.Equal(3, pagina2.Resultados.Count);
        }

        [Fact]
        public async Task Crear_EmpresaPendiente_NoPuedePublicar()
        {
            var usuario = await _e.CrearUsuarioAsync("velas@demo.mx");
            await _e.CrearEmpresaAsync(usuario, EstatusEmpresa.Pendiente);
            var categoria = await _e.CrearCategoriaAsync();

            var resultado = await Controlador(usuario, Roles.Empresa).Crear(new Vacante
            {
                CategoriaId = categoria.Id,
                Titulo = "Elaboración de velas",
                Descripcion = "x",
                Requisitos = "x"
            });

            var redireccion = Assert.IsType<RedirectToActionResult>(resultado);
            Assert.Equal(nameof(VacantesController.MisVacantes), redireccion.ActionName);
            Assert.Equal(0, await _e.Db.Vacantes.CountAsync());
        }

        [Fact]
        public async Task Crear_EmpresaAprobada_QuedaEnRevision()
        {
            var usuario = await _e.CrearUsuarioAsync("empresa@demo.mx");
            var empresa = await _e.CrearEmpresaAsync(usuario);
            var categoria = await _e.CrearCategoriaAsync();

            await Controlador(usuario, Roles.Empresa).Crear(new Vacante
            {
                CategoriaId = categoria.Id,
                Titulo = "Barbero o barbera",
                Descripcion = "Cortes",
                Requisitos = "Taller",
                Estatus = EstatusVacante.Publicada // la empresa no puede publicarla directo
            });

            var vacante = await _e.Db.Vacantes.SingleAsync();
            Assert.Equal(empresa.Id, vacante.EmpresaId);
            Assert.Equal(EstatusVacante.EnRevision, vacante.Estatus);
        }

        [Fact]
        public async Task Editar_VacanteDeOtraEmpresa_DevuelveNotFound()
        {
            var duenio = await _e.CrearUsuarioAsync("empresa@demo.mx");
            var otro = await _e.CrearUsuarioAsync("unas@demo.mx");
            await _e.CrearEmpresaAsync(otro, nombre: "Karla Nails");
            var vacante = await _e.CrearVacanteAsync(await _e.CrearEmpresaAsync(duenio), await _e.CrearCategoriaAsync());

            var resultado = await Controlador(otro, Roles.Empresa).Editar(vacante.Id);

            Assert.IsType<NotFoundResult>(resultado);
        }

        [Fact]
        public async Task Cerrar_CambiaElEstatusACerrada()
        {
            var usuario = await _e.CrearUsuarioAsync("empresa@demo.mx");
            var vacante = await _e.CrearVacanteAsync(await _e.CrearEmpresaAsync(usuario), await _e.CrearCategoriaAsync());

            await Controlador(usuario, Roles.Empresa).Cerrar(vacante.Id);

            Assert.Equal(EstatusVacante.Cerrada, (await _e.Db.Vacantes.SingleAsync()).Estatus);
        }

        [Fact]
        public async Task MisVacantes_SoloMuestraLasDeSuEmpresa()
        {
            var usuarioBarberia = await _e.CrearUsuarioAsync("empresa@demo.mx");
            var usuarioUnas = await _e.CrearUsuarioAsync("unas@demo.mx");
            var barberia = await _e.CrearEmpresaAsync(usuarioBarberia, nombre: "Barbería Don Chuy");
            var unas = await _e.CrearEmpresaAsync(usuarioUnas, nombre: "Karla Nails Studio");
            var categoria = await _e.CrearCategoriaAsync();

            await _e.CrearVacanteAsync(barberia, categoria, "Barbero o barbera");
            await _e.CrearVacanteAsync(unas, categoria, "Aplicadora de uñas");
            await _e.CrearVacanteAsync(unas, categoria, "Recepcionista con LSM", EstatusVacante.EnRevision);

            var resultado = await Controlador(usuarioBarberia, Roles.Empresa).MisVacantes();

            var vista = Assert.IsType<ViewResult>(resultado);
            var vacantes = Assert.IsType<List<Vacante>>(vista.Model);
            Assert.Equal("Barbero o barbera", Assert.Single(vacantes).Titulo);
        }

        public void Dispose() => _e.Dispose();
    }
}
