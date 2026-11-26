using BTP.Tests.Apoyo;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AdminCategorias = BTP.Web.Areas.Admin.Controllers.CategoriasController;
using AdminEmpresas = BTP.Web.Areas.Admin.Controllers.EmpresasController;
using AdminVacantes = BTP.Web.Areas.Admin.Controllers.VacantesController;

namespace BTP.Tests.Controladores
{
    // Panel del Centro: validación de empresas, moderación de vacantes y categorías
    public class AdminControllersTests : IDisposable
    {
        private readonly Escenario _e = new();
        private ApplicationUser _admin = null!;

        private async Task<ApplicationUser> AdminAsync()
        {
            return _admin ??= await _e.CrearUsuarioAsync("admin@btp.mx", "Administración");
        }

        [Fact]
        public async Task AprobarEmpresa_CambiaEstatusYEnviaCorreo()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("velas@demo.mx"), EstatusEmpresa.Pendiente, "Velas Luz");
            var controlador = _e.Preparar(new AdminEmpresas(_e.Db, _e.Correo), await AdminAsync(), Roles.Administrador);

            await controlador.Aprobar(empresa.Id);

            Assert.Equal(EstatusEmpresa.Aprobada, empresa.Estatus);
            var correo = Assert.Single(_e.Correo.Enviados);
            Assert.Equal(empresa.CorreoContacto, correo.Para);
            Assert.Contains("aprobada", correo.Asunto);
        }

        [Fact]
        public async Task RechazarEmpresa_SinMotivo_NoCambiaNada()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("velas@demo.mx"), EstatusEmpresa.Pendiente);
            var controlador = _e.Preparar(new AdminEmpresas(_e.Db, _e.Correo), await AdminAsync(), Roles.Administrador);
            controlador.ModelState.AddModelError(nameof(RechazoViewModel.Motivo), "Escribe el motivo.");

            await controlador.Rechazar(new RechazoViewModel { Id = empresa.Id, Motivo = "" });

            Assert.Equal(EstatusEmpresa.Pendiente, empresa.Estatus);
            Assert.Empty(_e.Correo.Enviados);
        }

        [Fact]
        public async Task RechazarEmpresa_OcultaSusVacantesPublicadas()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("empresa@demo.mx"));
            var vacante = await _e.CrearVacanteAsync(empresa, await _e.CrearCategoriaAsync());
            var controlador = _e.Preparar(new AdminEmpresas(_e.Db, _e.Correo), await AdminAsync(), Roles.Administrador);

            await controlador.Rechazar(new RechazoViewModel { Id = empresa.Id, Motivo = "No se pudo verificar el domicilio." });

            Assert.Equal(EstatusEmpresa.Rechazada, empresa.Estatus);
            Assert.Equal("No se pudo verificar el domicilio.", empresa.MotivoRechazo);
            Assert.Equal(EstatusVacante.EnRevision, vacante.Estatus);
            Assert.Contains("No se pudo verificar el domicilio.", Assert.Single(_e.Correo.Enviados).Html);
        }

        [Fact]
        public async Task PublicarVacante_DeEmpresaAprobada_LaPublicaYAvisa()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("empresa@demo.mx"));
            var vacante = await _e.CrearVacanteAsync(empresa, await _e.CrearCategoriaAsync(), estatus: EstatusVacante.EnRevision);
            var controlador = _e.Preparar(new AdminVacantes(_e.Db, _e.Correo), await AdminAsync(), Roles.Administrador);

            await controlador.Publicar(vacante.Id);

            Assert.Equal(EstatusVacante.Publicada, vacante.Estatus);
            Assert.Contains("Vacante publicada", Assert.Single(_e.Correo.Enviados).Asunto);
        }

        [Fact]
        public async Task PublicarVacante_DeEmpresaPendiente_NoSePublica()
        {
            var empresa = await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("velas@demo.mx"), EstatusEmpresa.Pendiente);
            var vacante = await _e.CrearVacanteAsync(empresa, await _e.CrearCategoriaAsync(), estatus: EstatusVacante.EnRevision);
            var controlador = _e.Preparar(new AdminVacantes(_e.Db, _e.Correo), await AdminAsync(), Roles.Administrador);

            await controlador.Publicar(vacante.Id);

            Assert.Equal(EstatusVacante.EnRevision, vacante.Estatus);
            Assert.Empty(_e.Correo.Enviados);
        }

        [Fact]
        public async Task EliminarCategoria_ConVacantes_NoSeElimina()
        {
            var categoria = await _e.CrearCategoriaAsync();
            await _e.CrearVacanteAsync(await _e.CrearEmpresaAsync(await _e.CrearUsuarioAsync("empresa@demo.mx")), categoria);
            var controlador = _e.Preparar(new AdminCategorias(_e.Db), await AdminAsync(), Roles.Administrador);

            await controlador.EliminarConfirmado(categoria.Id);

            Assert.Equal(1, await _e.Db.Categorias.CountAsync());
        }

        [Fact]
        public async Task CrearCategoria_NombreRepetido_MuestraError()
        {
            await _e.CrearCategoriaAsync("Barbería");
            var controlador = _e.Preparar(new AdminCategorias(_e.Db), await AdminAsync(), Roles.Administrador);

            var resultado = await controlador.Crear(new Categoria { Nombre = "Barbería", Icono = "bi-scissors" });

            Assert.IsType<ViewResult>(resultado);
            Assert.False(controlador.ModelState.IsValid);
            Assert.Equal(1, await _e.Db.Categorias.CountAsync());
        }

        public void Dispose() => _e.Dispose();
    }
}
