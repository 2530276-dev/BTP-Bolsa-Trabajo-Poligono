using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Tests.Controladores
{
    // Campanita de notificaciones: se crean con las novedades y la persona las abre o marca como leídas
    public class NotificacionesTests : IDisposable
    {
        private readonly Escenario _e = new();

        private NotificacionesController Controlador(ApplicationUser usuario)
        {
            return _e.Preparar(new NotificacionesController(_e.Db, _e.Usuarios), usuario);
        }

        private async Task<Notificacion> AvisoAsync(ApplicationUser usuario, string url = "/Postulaciones/MisPostulaciones", bool leida = false)
        {
            var notificacion = new Notificacion
            {
                UsuarioId = usuario.Id,
                Titulo = "Aviso de prueba",
                Mensaje = "Mensaje de prueba",
                Url = url,
                Leida = leida
            };

            _e.Db.Notificaciones.Add(notificacion);
            await _e.Db.SaveChangesAsync();
            return notificacion;
        }

        [Fact]
        public async Task Postular_AvisaALaEmpresaEnLaCampanita()
        {
            var usuarioEmpresa = await _e.CrearUsuarioAsync("empresa@demo.mx", "Luis Hernández");
            var empresa = await _e.CrearEmpresaAsync(usuarioEmpresa);
            var vacante = await _e.CrearVacanteAsync(empresa, await _e.CrearCategoriaAsync());
            var usuarioCandidato = await _e.CrearUsuarioAsync("rosa@correo.mx", "Rosa Pérez");
            await _e.CrearCandidatoAsync(usuarioCandidato);

            var postulaciones = _e.Preparar(new PostulacionesController(_e.Db, _e.Usuarios, _e.Correo), usuarioCandidato, Roles.Candidato);
            await postulaciones.Postular(vacante.Id, null);

            var postulacion = await _e.Db.Postulaciones.SingleAsync();
            var aviso = await _e.Db.Notificaciones.SingleAsync();
            Assert.Equal(usuarioEmpresa.Id, aviso.UsuarioId);
            Assert.Equal("Nueva postulación", aviso.Titulo);
            Assert.Contains("Rosa Pérez", aviso.Mensaje);
            Assert.Equal($"/Postulaciones/Revisar/{postulacion.Id}", aviso.Url);
            Assert.False(aviso.Leida);
        }

        [Fact]
        public async Task AvisarAdministradores_SoloLlegaALosAdministradores()
        {
            var admin = await _e.CrearUsuarioAsync("admin@btp.mx", "Administración");
            await _e.AsignarRolAsync(admin, Roles.Administrador);
            var candidato = await _e.CrearUsuarioAsync("rosa@correo.mx", "Rosa Pérez");
            await _e.AsignarRolAsync(candidato, Roles.Candidato);

            await Notificador.AvisarAdministradoresAsync(_e.Db, "Empresa por validar", "Revisa sus datos", "/Admin/Empresas");

            var aviso = await _e.Db.Notificaciones.SingleAsync();
            Assert.Equal(admin.Id, aviso.UsuarioId);
        }

        [Fact]
        public async Task Avisar_DireccionExterna_NoSeGuardaComoEnlace()
        {
            var usuario = await _e.CrearUsuarioAsync("rosa@correo.mx");

            await Notificador.AvisarAsync(_e.Db, usuario.Id, "Aviso", "Mensaje", "https://otro-sitio.com");

            var aviso = await _e.Db.Notificaciones.SingleAsync();
            Assert.Null(aviso.Url);
        }

        [Fact]
        public async Task Abrir_MarcaComoLeidaYLlevaALaPagina()
        {
            var usuario = await _e.CrearUsuarioAsync("rosa@correo.mx");
            var aviso = await AvisoAsync(usuario);

            var resultado = await Controlador(usuario).Abrir(aviso.Id);

            var redireccion = Assert.IsType<LocalRedirectResult>(resultado);
            Assert.Equal("/Postulaciones/MisPostulaciones", redireccion.Url);
            Assert.True((await _e.Db.Notificaciones.SingleAsync()).Leida);
        }

        [Fact]
        public async Task Abrir_AvisoDeOtraPersona_NoSeEncuentra()
        {
            var duena = await _e.CrearUsuarioAsync("rosa@correo.mx");
            var otra = await _e.CrearUsuarioAsync("jose@correo.mx");
            var aviso = await AvisoAsync(duena);

            var resultado = await Controlador(otra).Abrir(aviso.Id);

            Assert.IsType<NotFoundResult>(resultado);
            Assert.False((await _e.Db.Notificaciones.SingleAsync()).Leida);
        }

        [Fact]
        public async Task MarcarTodas_SoloMarcaLasDeLaPersona()
        {
            var rosa = await _e.CrearUsuarioAsync("rosa@correo.mx");
            var jose = await _e.CrearUsuarioAsync("jose@correo.mx");
            await AvisoAsync(rosa);
            await AvisoAsync(rosa);
            await AvisoAsync(jose);

            await Controlador(rosa).MarcarTodas();

            Assert.Equal(0, await Notificador.ContarNoLeidasAsync(_e.Db, rosa.Id));
            Assert.Equal(1, await Notificador.ContarNoLeidasAsync(_e.Db, jose.Id));
        }

        [Fact]
        public async Task Index_MuestraLasMasRecientesYCuentaLasNoLeidas()
        {
            var usuario = await _e.CrearUsuarioAsync("rosa@correo.mx");
            await AvisoAsync(usuario, leida: true);
            await AvisoAsync(usuario);

            var vista = Assert.IsType<ViewResult>(await Controlador(usuario).Index());

            var modelo = Assert.IsType<CampanitaViewModel>(vista.Model);
            Assert.Equal(1, modelo.NoLeidas);
            Assert.Equal(2, modelo.Recientes.Count);
        }

        public void Dispose()
        {
            _e.Dispose();
        }
    }
}
