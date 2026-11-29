using BTP.Tests.Apoyo;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using AdminUsuarios = BTP.Web.Areas.Admin.Controllers.UsuariosController;

namespace BTP.Tests.Controladores
{
    // BTP-RN-19, BTP-RN-20 y BTP-RNN-08: suspensión de cuentas y retiro de perfiles
    public class ModeracionControllerTests : IDisposable
    {
        private readonly Escenario _e = new();

        private async Task<AdminUsuarios> ControladorAsync()
        {
            var admin = await _e.CrearUsuarioAsync("admin@btp.mx", "Administración");
            await _e.AsignarRolAsync(admin, Roles.Administrador);
            return _e.Preparar(new AdminUsuarios(_e.Db, _e.Usuarios), admin, Roles.Administrador);
        }

        // BTP-RN-19: sin motivo no se suspende
        [Fact]
        public async Task Suspender_SinMotivo_NoSuspende()
        {
            var controlador = await ControladorAsync();
            var usuario = await _e.CrearUsuarioAsync("jose@correo.mx");

            var resultado = await controlador.Suspender(new ModeracionViewModel { Id = usuario.Id, Motivo = "  " });

            Assert.IsType<ViewResult>(resultado);
            Assert.Null((await _e.Usuarios.FindByIdAsync(usuario.Id))!.MotivoSuspension);
            Assert.False(await _e.Usuarios.IsLockedOutAsync(usuario));
        }

        // BTP-RN-19: con motivo, la cuenta queda suspendida y guarda el motivo
        [Fact]
        public async Task Suspender_ConMotivo_GuardaElMotivoYBloqueaLaCuenta()
        {
            var controlador = await ControladorAsync();
            var usuario = await _e.CrearUsuarioAsync("jose@correo.mx");

            await controlador.Suspender(new ModeracionViewModel { Id = usuario.Id, Motivo = "Publicó contenido ofensivo en su perfil" });

            var guardado = (await _e.Usuarios.FindByIdAsync(usuario.Id))!;
            Assert.Equal("Publicó contenido ofensivo en su perfil", guardado.MotivoSuspension);
            Assert.True(await _e.Usuarios.IsLockedOutAsync(guardado));
            Assert.Contains("Tu cuenta está suspendida", Seguridad.MensajeAcceso(
                new ApplicationUserEstado(guardado.MotivoSuspension, guardado.LockoutEnd), DateTimeOffset.Now));
        }

        // Una cuenta de administración no se puede suspender
        [Fact]
        public async Task Suspender_Administrador_NoSePermite()
        {
            var controlador = await ControladorAsync();
            var otroAdmin = await _e.CrearUsuarioAsync("otro@btp.mx");
            await _e.AsignarRolAsync(otroAdmin, Roles.Administrador);

            await controlador.Suspender(new ModeracionViewModel { Id = otroAdmin.Id, Motivo = "Motivo de prueba suficiente" });

            Assert.Null((await _e.Usuarios.FindByIdAsync(otroAdmin.Id))!.MotivoSuspension);
        }

        // BTP-RN-19: reactivar quita la suspensión
        [Fact]
        public async Task Reactivar_QuitaLaSuspension()
        {
            var controlador = await ControladorAsync();
            var usuario = await _e.CrearUsuarioAsync("jose@correo.mx");
            await controlador.Suspender(new ModeracionViewModel { Id = usuario.Id, Motivo = "Publicó contenido ofensivo" });

            await controlador.Reactivar(usuario.Id);

            var guardado = (await _e.Usuarios.FindByIdAsync(usuario.Id))!;
            Assert.Null(guardado.MotivoSuspension);
            Assert.False(await _e.Usuarios.IsLockedOutAsync(guardado));
        }

        // BTP-RN-20: retirar perfil guarda el motivo y lo oculta del buscador
        [Fact]
        public async Task RetirarPerfil_ConMotivo_LoOcultaDelBuscador()
        {
            var controlador = await ControladorAsync();
            var usuario = await _e.CrearUsuarioAsync("jose@correo.mx");
            var candidato = await _e.CrearCandidatoAsync(usuario);
            candidato.MostrarPerfilANegocios = true;
            await _e.Db.SaveChangesAsync();

            await controlador.RetirarPerfil(new ModeracionViewModel { Id = usuario.Id, Motivo = "Fotos que no son de sus trabajos" });

            var guardado = (await _e.Db.Candidatos.FindAsync(candidato.Id))!;
            Assert.True(guardado.PerfilRetirado);
            Assert.Equal("Fotos que no son de sus trabajos", guardado.MotivoRetiro);
            Assert.Empty(Privacidad.VisiblesEnBuscador(_e.Db.Candidatos).ToList());
        }

        // BTP-RN-20: restaurar lo vuelve a mostrar
        [Fact]
        public async Task RestaurarPerfil_LoVuelveAMostrar()
        {
            var controlador = await ControladorAsync();
            var usuario = await _e.CrearUsuarioAsync("jose@correo.mx");
            var candidato = await _e.CrearCandidatoAsync(usuario);
            candidato.MostrarPerfilANegocios = true;
            candidato.PerfilRetirado = true;
            candidato.MotivoRetiro = "Prueba";
            await _e.Db.SaveChangesAsync();

            await controlador.RestaurarPerfil(usuario.Id);

            Assert.Single(Privacidad.VisiblesEnBuscador(_e.Db.Candidatos).ToList());
        }

        public void Dispose() => _e.Dispose();
    }
}
