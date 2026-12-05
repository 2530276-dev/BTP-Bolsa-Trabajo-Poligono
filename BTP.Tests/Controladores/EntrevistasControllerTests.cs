using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Tests.Controladores
{
    // Módulo de entrevistas: la empresa agenda, reprograma y cancela; el candidato pide otro horario
    // (la asistencia se confirma solo desde COP)
    public class EntrevistasControllerTests : IDisposable
    {
        private readonly Escenario _e = new();

        // Datos de cada prueba: empresa con vacante, candidato con postulación "En revisión",
        // y otra empresa y otro candidato que no tienen nada que ver
        private sealed record Datos(
            ApplicationUser UsuarioEmpresa,
            Empresa Empresa,
            ApplicationUser UsuarioCandidato,
            Candidato Candidato,
            Postulacion Postulacion,
            ApplicationUser OtraEmpresa,
            ApplicationUser OtroCandidato);

        private async Task<Datos> PrepararAsync()
        {
            var usuarioEmpresa = await _e.CrearUsuarioAsync("empresa@demo.mx", "Luis Hernández");
            var empresa = await _e.CrearEmpresaAsync(usuarioEmpresa);
            var vacante = await _e.CrearVacanteAsync(empresa, await _e.CrearCategoriaAsync());

            var usuarioCandidato = await _e.CrearUsuarioAsync("rosa@correo.mx", "Rosa Pérez");
            var candidato = await _e.CrearCandidatoAsync(usuarioCandidato);

            var postulacion = new Postulacion
            {
                VacanteId = vacante.Id,
                CandidatoId = candidato.Id,
                Estatus = EstatusPostulacion.EnRevision
            };
            _e.Db.Postulaciones.Add(postulacion);
            await _e.Db.SaveChangesAsync();

            var otraEmpresaUsuario = await _e.CrearUsuarioAsync("otra@empresa.mx", "Otra Empresa");
            await _e.CrearEmpresaAsync(otraEmpresaUsuario, nombre: "Karla Nails Studio");

            var otroCandidatoUsuario = await _e.CrearUsuarioAsync("jose@correo.mx", "José López");
            await _e.CrearCandidatoAsync(otroCandidatoUsuario);

            return new Datos(usuarioEmpresa, empresa, usuarioCandidato, candidato, postulacion, otraEmpresaUsuario, otroCandidatoUsuario);
        }

        private EntrevistasController Controlador(ApplicationUser usuario, string rol)
        {
            return _e.Preparar(new EntrevistasController(_e.Db, _e.Usuarios, _e.Correo), usuario, rol);
        }

        private static EntrevistaFormulario Formulario(int postulacionId) => new()
        {
            PostulacionId = postulacionId,
            Fecha = HoraMexico.Hoy().AddDays(5),
            Hora = new TimeOnly(10, 30),
            DuracionMinutos = 30,
            Modalidad = ModalidadEntrevista.Presencial,
            Lugar = "Calle Hidalgo 120, Tulancingo",
            Notas = "Pregunta por Luis."
        };

        // Agenda una entrevista como la empresa y la devuelve
        private async Task<Entrevista> AgendarAsync(Datos d)
        {
            await Controlador(d.UsuarioEmpresa, Roles.Empresa).Agendar(Formulario(d.Postulacion.Id));
            return await _e.Db.Entrevistas.SingleAsync();
        }

        // ----- Agendar -----

        [Fact]
        public async Task Agendar_Valida_GuardaLaEntrevistaYAvisaAlCandidato()
        {
            var d = await PrepararAsync();

            var resultado = await Controlador(d.UsuarioEmpresa, Roles.Empresa).Agendar(Formulario(d.Postulacion.Id));

            var redireccion = Assert.IsType<RedirectToActionResult>(resultado);
            Assert.Equal("Revisar", redireccion.ActionName);

            var entrevista = await _e.Db.Entrevistas.SingleAsync();
            Assert.Equal(EstadoEntrevista.Programada, entrevista.Estado);
            Assert.Equal(new TimeOnly(10, 30), entrevista.Hora);
            Assert.Equal("Calle Hidalgo 120, Tulancingo", entrevista.Lugar);

            // La postulación pasa de "En revisión" a "Entrevista"
            var postulacion = await _e.Db.Postulaciones.SingleAsync();
            Assert.Equal(EstatusPostulacion.Entrevista, postulacion.Estatus);

            var correo = Assert.Single(_e.Correo.Enviados);
            Assert.Equal("rosa@correo.mx", correo.Para);
            Assert.Contains("entrevista", correo.Asunto, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Agendar_FechaPasada_RegresaElFormularioConError()
        {
            var d = await PrepararAsync();
            var formulario = Formulario(d.Postulacion.Id);
            formulario.Fecha = HoraMexico.Hoy().AddDays(-1);
            var controlador = Controlador(d.UsuarioEmpresa, Roles.Empresa);

            var resultado = await controlador.Agendar(formulario);

            var vista = Assert.IsType<ViewResult>(resultado);
            Assert.Equal("Formulario", vista.ViewName);
            Assert.False(controlador.ModelState.IsValid);
            Assert.True(controlador.ModelState.ContainsKey("Formulario.Fecha"));
            Assert.Equal(0, await _e.Db.Entrevistas.CountAsync());
            Assert.Empty(_e.Correo.Enviados);
        }

        [Fact]
        public async Task Agendar_EnLineaSinEnlace_NoSeGuarda()
        {
            var d = await PrepararAsync();
            var formulario = Formulario(d.Postulacion.Id);
            formulario.Modalidad = ModalidadEntrevista.EnLinea;
            formulario.Enlace = null;
            var controlador = Controlador(d.UsuarioEmpresa, Roles.Empresa);

            await controlador.Agendar(formulario);

            Assert.True(controlador.ModelState.ContainsKey("Formulario.Enlace"));
            Assert.Equal(0, await _e.Db.Entrevistas.CountAsync());
        }

        [Fact]
        public async Task Agendar_DosEntrevistasActivas_NoSePermite()
        {
            var d = await PrepararAsync();
            var controlador = Controlador(d.UsuarioEmpresa, Roles.Empresa);

            await controlador.Agendar(Formulario(d.Postulacion.Id));
            var segundo = await controlador.Agendar(Formulario(d.Postulacion.Id));

            Assert.IsType<RedirectToActionResult>(segundo);
            Assert.Equal(1, await _e.Db.Entrevistas.CountAsync());
        }

        [Fact]
        public async Task Agendar_DespuesDeCancelar_SiSePermite()
        {
            var d = await PrepararAsync();
            var entrevista = await AgendarAsync(d);
            await Controlador(d.UsuarioEmpresa, Roles.Empresa).Cancelar(entrevista.Id, "Se cruzó con otro compromiso");

            await Controlador(d.UsuarioEmpresa, Roles.Empresa).Agendar(Formulario(d.Postulacion.Id));

            Assert.Equal(2, await _e.Db.Entrevistas.CountAsync());
        }

        [Fact]
        public async Task Agendar_PostulacionEnviada_NoSePermite()
        {
            var d = await PrepararAsync();
            d.Postulacion.Estatus = EstatusPostulacion.Enviada;
            await _e.Db.SaveChangesAsync();

            await Controlador(d.UsuarioEmpresa, Roles.Empresa).Agendar(Formulario(d.Postulacion.Id));

            Assert.Equal(0, await _e.Db.Entrevistas.CountAsync());
        }

        // ----- Permisos: empresa ajena y candidato ajeno -----

        [Fact]
        public async Task EmpresaAjena_NoPuedeAgendarEnPostulacionDeOtra()
        {
            var d = await PrepararAsync();

            var resultado = await Controlador(d.OtraEmpresa, Roles.Empresa).Agendar(Formulario(d.Postulacion.Id));

            Assert.IsType<NotFoundResult>(resultado);
            Assert.Equal(0, await _e.Db.Entrevistas.CountAsync());
        }

        [Fact]
        public async Task EmpresaAjena_NoPuedeVerReprogramarNiCancelar()
        {
            var d = await PrepararAsync();
            var entrevista = await AgendarAsync(d);
            var ajena = Controlador(d.OtraEmpresa, Roles.Empresa);

            Assert.IsType<NotFoundResult>(await ajena.Ver(entrevista.Id));
            Assert.IsType<NotFoundResult>(await ajena.Reprogramar(entrevista.Id));

            var formulario = Formulario(d.Postulacion.Id);
            formulario.EntrevistaId = entrevista.Id;
            Assert.IsType<NotFoundResult>(await ajena.Reprogramar(formulario));

            Assert.IsType<NotFoundResult>(await ajena.Cancelar(entrevista.Id, "No"));

            var sinCambios = await _e.Db.Entrevistas.AsNoTracking().SingleAsync();
            Assert.Equal(EstadoEntrevista.Programada, sinCambios.Estado);
        }

        [Fact]
        public async Task CandidatoAjeno_NoPuedeVerNiPedirCambio()
        {
            var d = await PrepararAsync();
            var entrevista = await AgendarAsync(d);
            var ajeno = Controlador(d.OtroCandidato, Roles.Candidato);

            Assert.IsType<NotFoundResult>(await ajeno.Ver(entrevista.Id));
            Assert.IsType<NotFoundResult>(await ajeno.PedirCambio(entrevista.Id, "No puedo"));

            var sinCambios = await _e.Db.Entrevistas.AsNoTracking().SingleAsync();
            Assert.Equal(EstadoEntrevista.Programada, sinCambios.Estado);
        }

        [Fact]
        public async Task Ver_ElCandidatoYLaEmpresaDeLaEntrevista_SiLaVen()
        {
            var d = await PrepararAsync();
            var entrevista = await AgendarAsync(d);

            var comoCandidato = Assert.IsType<ViewResult>(await Controlador(d.UsuarioCandidato, Roles.Candidato).Ver(entrevista.Id));
            var comoEmpresa = Assert.IsType<ViewResult>(await Controlador(d.UsuarioEmpresa, Roles.Empresa).Ver(entrevista.Id));

            Assert.True(Assert.IsType<EntrevistaDetalleViewModel>(comoCandidato.Model).EsCandidato);
            Assert.True(Assert.IsType<EntrevistaDetalleViewModel>(comoEmpresa.Model).EsEmpresa);
        }

        [Fact]
        public async Task Ver_ElAdministradorDelCentro_NoLaVe()
        {
            var d = await PrepararAsync();
            var entrevista = await AgendarAsync(d);
            var admin = await _e.CrearUsuarioAsync("admin@btp.mx", "Administración");

            var resultado = await Controlador(admin, Roles.Administrador).Ver(entrevista.Id);

            Assert.IsType<NotFoundResult>(resultado);
        }

        // ----- Respuesta del candidato -----

        // La confirmación de asistencia solo llega desde COP: ver Unitarias/RetornoCopTests.cs
        [Fact]
        public void EnBtp_ElCandidatoNoTieneBotonParaConfirmar()
        {
            var accion = typeof(EntrevistasController).GetMethod("Confirmar");

            Assert.Null(accion);
        }

        [Fact]
        public async Task PedirCambio_GuardaElMotivoYAvisaALaEmpresa()
        {
            var d = await PrepararAsync();
            var entrevista = await AgendarAsync(d);
            _e.Correo.Enviados.Clear();

            await Controlador(d.UsuarioCandidato, Roles.Candidato).PedirCambio(entrevista.Id, "Ese día tengo clase");

            var guardada = await _e.Db.Entrevistas.AsNoTracking().SingleAsync();
            Assert.Equal(EstadoEntrevista.CambioSolicitado, guardada.Estado);
            Assert.Equal("Ese día tengo clase", guardada.MotivoCambio);
            Assert.Equal(d.Empresa.CorreoContacto, Assert.Single(_e.Correo.Enviados).Para);
        }

        [Fact]
        public async Task PedirCambio_SinMotivo_NoCambiaNada()
        {
            var d = await PrepararAsync();
            var entrevista = await AgendarAsync(d);

            await Controlador(d.UsuarioCandidato, Roles.Candidato).PedirCambio(entrevista.Id, "   ");

            var guardada = await _e.Db.Entrevistas.AsNoTracking().SingleAsync();
            Assert.Equal(EstadoEntrevista.Programada, guardada.Estado);
        }

        // ----- Reprogramar y cancelar -----

        [Fact]
        public async Task Reprogramar_CambiaLosDatosYVuelveAProgramada()
        {
            var d = await PrepararAsync();
            var entrevista = await AgendarAsync(d);
            await Controlador(d.UsuarioCandidato, Roles.Candidato).PedirCambio(entrevista.Id, "Mejor por la tarde");
            _e.Correo.Enviados.Clear();

            var formulario = Formulario(d.Postulacion.Id);
            formulario.EntrevistaId = entrevista.Id;
            formulario.Hora = new TimeOnly(17, 0);
            formulario.MotivoCambio = "A petición del candidato";

            await Controlador(d.UsuarioEmpresa, Roles.Empresa).Reprogramar(formulario);

            var guardada = await _e.Db.Entrevistas.AsNoTracking().SingleAsync();
            Assert.Equal(EstadoEntrevista.Programada, guardada.Estado);
            Assert.Equal(new TimeOnly(17, 0), guardada.Hora);
            Assert.Equal("rosa@correo.mx", Assert.Single(_e.Correo.Enviados).Para);
        }

        [Fact]
        public async Task Cancelar_SinMotivo_NoCancela()
        {
            var d = await PrepararAsync();
            var entrevista = await AgendarAsync(d);

            await Controlador(d.UsuarioEmpresa, Roles.Empresa).Cancelar(entrevista.Id, "");

            var guardada = await _e.Db.Entrevistas.AsNoTracking().SingleAsync();
            Assert.Equal(EstadoEntrevista.Programada, guardada.Estado);
        }

        [Fact]
        public async Task Cancelar_ConMotivo_CancelaYAvisaAlCandidato()
        {
            var d = await PrepararAsync();
            var entrevista = await AgendarAsync(d);
            _e.Correo.Enviados.Clear();

            await Controlador(d.UsuarioEmpresa, Roles.Empresa).Cancelar(entrevista.Id, "La vacante ya se cubrió");

            var guardada = await _e.Db.Entrevistas.AsNoTracking().SingleAsync();
            Assert.Equal(EstadoEntrevista.Cancelada, guardada.Estado);
            Assert.Equal("La vacante ya se cubrió", guardada.MotivoCambio);

            var correo = Assert.Single(_e.Correo.Enviados);
            Assert.Equal("rosa@correo.mx", correo.Para);
            Assert.Contains("La vacante ya se cubrió", correo.Html);
        }

        public void Dispose()
        {
            _e.Dispose();
        }
    }
}
