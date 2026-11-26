using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Tests.Controladores
{
    // Módulo de postulaciones: candidato se postula, empresa da seguimiento, avisos por correo
    public class PostulacionesControllerTests : IDisposable
    {
        private readonly Escenario _e = new();

        private PostulacionesController Controlador(ApplicationUser usuario, string rol)
        {
            return _e.Preparar(new PostulacionesController(_e.Db, _e.Usuarios, _e.Correo), usuario, rol);
        }

        // Empresa con una vacante publicada y un candidato con perfil
        private async Task<(ApplicationUser UsuarioEmpresa, Empresa Empresa, Vacante Vacante, ApplicationUser UsuarioCandidato, Candidato Candidato)> PrepararAsync()
        {
            var usuarioEmpresa = await _e.CrearUsuarioAsync("empresa@demo.mx", "Luis Hernández");
            var empresa = await _e.CrearEmpresaAsync(usuarioEmpresa);
            var vacante = await _e.CrearVacanteAsync(empresa, await _e.CrearCategoriaAsync());
            var usuarioCandidato = await _e.CrearUsuarioAsync("rosa@correo.mx", "Rosa Pérez");
            var candidato = await _e.CrearCandidatoAsync(usuarioCandidato);

            return (usuarioEmpresa, empresa, vacante, usuarioCandidato, candidato);
        }

        [Fact]
        public async Task Postular_CreaLaPostulacionYAvisaALaEmpresa()
        {
            var d = await PrepararAsync();

            var resultado = await Controlador(d.UsuarioCandidato, Roles.Candidato).Postular(d.Vacante.Id, "Tomé el taller de barbería");

            Assert.IsType<RedirectToActionResult>(resultado);
            var postulacion = await _e.Db.Postulaciones.SingleAsync();
            Assert.Equal(EstatusPostulacion.Enviada, postulacion.Estatus);
            Assert.Equal("Tomé el taller de barbería", postulacion.Mensaje);

            var correo = Assert.Single(_e.Correo.Enviados);
            Assert.Equal(d.Empresa.CorreoContacto, correo.Para);
            Assert.Contains("Nueva postulación", correo.Asunto);
            Assert.Contains("Rosa Pérez", correo.Html);
        }

        [Fact]
        public async Task Postular_DosVecesALaMismaVacante_SoloGuardaUna()
        {
            var d = await PrepararAsync();
            var controlador = Controlador(d.UsuarioCandidato, Roles.Candidato);

            await controlador.Postular(d.Vacante.Id, null);
            await controlador.Postular(d.Vacante.Id, null);

            Assert.Equal(1, await _e.Db.Postulaciones.CountAsync());
            Assert.Single(_e.Correo.Enviados);
        }

        [Fact]
        public async Task Postular_SinPerfil_RedirigeACompletarPerfil()
        {
            var d = await PrepararAsync();
            var sinPerfil = await _e.CrearUsuarioAsync("nuevo@correo.mx");

            var resultado = await Controlador(sinPerfil, Roles.Candidato).Postular(d.Vacante.Id, null);

            var redireccion = Assert.IsType<RedirectToActionResult>(resultado);
            Assert.Equal("Perfil", redireccion.ActionName);
            Assert.Equal("Candidatos", redireccion.ControllerName);
            Assert.Equal(0, await _e.Db.Postulaciones.CountAsync());
        }

        [Fact]
        public async Task Postular_AVacanteCerrada_NoSeGuarda()
        {
            var d = await PrepararAsync();
            d.Vacante.Estatus = EstatusVacante.Cerrada;
            await _e.Db.SaveChangesAsync();

            await Controlador(d.UsuarioCandidato, Roles.Candidato).Postular(d.Vacante.Id, null);

            Assert.Equal(0, await _e.Db.Postulaciones.CountAsync());
            Assert.Empty(_e.Correo.Enviados);
        }

        [Fact]
        public async Task CambiarEstatus_ActualizaYAvisaAlCandidato()
        {
            var d = await PrepararAsync();
            await Controlador(d.UsuarioCandidato, Roles.Candidato).Postular(d.Vacante.Id, null);
            var postulacion = await _e.Db.Postulaciones.SingleAsync();

            await Controlador(d.UsuarioEmpresa, Roles.Empresa).CambiarEstatus(new CambiarEstatusViewModel
            {
                PostulacionId = postulacion.Id,
                Estatus = EstatusPostulacion.Entrevista,
                NotasEmpresa = "Te esperamos el lunes a las 10:00"
            });

            Assert.Equal(EstatusPostulacion.Entrevista, postulacion.Estatus);
            Assert.Equal("Te esperamos el lunes a las 10:00", postulacion.NotasEmpresa);

            var correo = _e.Correo.Enviados.Last();
            Assert.Equal("rosa@correo.mx", correo.Para);
            Assert.Contains("Entrevista", correo.Asunto);
            Assert.Contains("Te esperamos el lunes", correo.Html);
        }

        [Fact]
        public async Task CambiarEstatus_DeOtraEmpresa_DevuelveNotFound()
        {
            var d = await PrepararAsync();
            await Controlador(d.UsuarioCandidato, Roles.Candidato).Postular(d.Vacante.Id, null);
            var postulacion = await _e.Db.Postulaciones.SingleAsync();
            var otraEmpresa = await _e.CrearUsuarioAsync("unas@demo.mx");
            await _e.CrearEmpresaAsync(otraEmpresa, nombre: "Karla Nails");

            var resultado = await Controlador(otraEmpresa, Roles.Empresa).CambiarEstatus(new CambiarEstatusViewModel
            {
                PostulacionId = postulacion.Id,
                Estatus = EstatusPostulacion.Contratado
            });

            Assert.IsType<NotFoundResult>(resultado);
            Assert.Equal(EstatusPostulacion.Enviada, postulacion.Estatus);
        }

        [Fact]
        public async Task Retirar_PostulacionEnEntrevista_NoSePermite()
        {
            var d = await PrepararAsync();
            await Controlador(d.UsuarioCandidato, Roles.Candidato).Postular(d.Vacante.Id, null);
            var postulacion = await _e.Db.Postulaciones.SingleAsync();
            postulacion.Estatus = EstatusPostulacion.Entrevista;
            await _e.Db.SaveChangesAsync();

            await Controlador(d.UsuarioCandidato, Roles.Candidato).Retirar(postulacion.Id);

            Assert.Equal(EstatusPostulacion.Entrevista, postulacion.Estatus);
        }

        [Fact]
        public async Task Retirar_PostulacionEnviada_QuedaRetirada()
        {
            var d = await PrepararAsync();
            await Controlador(d.UsuarioCandidato, Roles.Candidato).Postular(d.Vacante.Id, null);
            var postulacion = await _e.Db.Postulaciones.SingleAsync();

            await Controlador(d.UsuarioCandidato, Roles.Candidato).Retirar(postulacion.Id);

            Assert.Equal(EstatusPostulacion.Retirada, postulacion.Estatus);
        }

        public void Dispose() => _e.Dispose();
    }
}
