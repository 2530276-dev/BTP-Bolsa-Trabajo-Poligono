using System.Net;
using System.Text.Json;
using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BTP.Tests.Unitarias
{
    // Camino de regreso COP -> BTP: el candidato confirma su asistencia desde la app COP.
    // COP solo lo pide; BTP revisa la clave, el correo y las reglas, y después manda el PUT con el estado nuevo.
    public class RetornoCopTests : IDisposable
    {
        private const string ClaveRetorno = "clave-de-retorno";

        private readonly Escenario _e = new();
        private readonly CopFalso _cop = new();

        private sealed record Datos(ApplicationUser UsuarioEmpresa, Empresa Empresa, Candidato Candidato, Entrevista Entrevista);

        // Empresa, candidato con permiso para COP y una entrevista programada para dentro de 5 días
        private async Task<Datos> PrepararAsync(bool permiso = true)
        {
            var usuarioEmpresa = await _e.CrearUsuarioAsync("empresa@demo.mx", "Luis Hernández");
            var empresa = await _e.CrearEmpresaAsync(usuarioEmpresa);
            var vacante = await _e.CrearVacanteAsync(empresa, await _e.CrearCategoriaAsync());

            var usuarioCandidato = await _e.CrearUsuarioAsync("rosa@correo.mx", "Rosa Pérez");
            var candidato = await _e.CrearCandidatoAsync(usuarioCandidato);
            candidato.MostrarEntrevistasEnCop = permiso;

            var postulacion = new Postulacion
            {
                VacanteId = vacante.Id,
                CandidatoId = candidato.Id,
                Estatus = EstatusPostulacion.EnRevision
            };
            _e.Db.Postulaciones.Add(postulacion);
            await _e.Db.SaveChangesAsync();

            var formulario = new EntrevistaFormulario
            {
                PostulacionId = postulacion.Id,
                Fecha = HoraMexico.Hoy().AddDays(5),
                Hora = new TimeOnly(10, 30),
                Modalidad = ModalidadEntrevista.Presencial,
                Lugar = "Calle Hidalgo 120, col. Centro, Tulancingo"
            };

            var web = _e.Preparar(new EntrevistasController(_e.Db, _e.Usuarios, _e.Correo), usuarioEmpresa, Roles.Empresa);
            await web.Agendar(formulario);

            // Se vacía lo que dejó el agendar (correo al candidato y envío a COP)
            _e.Correo.Enviados.Clear();
            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();
            _cop.Recibidas.Clear();

            var entrevista = await _e.Db.Entrevistas.SingleAsync();
            return new Datos(usuarioEmpresa, empresa, candidato, entrevista);
        }

        // Controlador de la API como lo llamaría COP, con la clave indicada en el encabezado
        private IntegracionCopApiController Api(string? claveEnviada, string claveConfigurada = ClaveRetorno)
        {
            var opciones = Options.Create(new OpcionesCop
            {
                UrlBase = CopFalso.UrlBase,
                ClaveIntegracion = CopFalso.Clave,
                ClaveRetorno = claveConfigurada,
                UrlPublicaBtp = CopFalso.UrlPublicaBtp
            });

            var controlador = new IntegracionCopApiController(
                _e.Db,
                _e.Correo,
                opciones,
                NullLogger<IntegracionCopApiController>.Instance);

            var contextoHttp = new DefaultHttpContext();

            if (claveEnviada != null)
            {
                contextoHttp.Request.Headers[IntegracionCopApiController.EncabezadoClave] = claveEnviada;
            }

            controlador.ControllerContext = new ControllerContext { HttpContext = contextoHttp };
            controlador.Url = new UrlFalsa();

            return controlador;
        }

        private static SolicitudConfirmacionCop Solicitud(string correo) => new() { CorreoCandidato = correo };

        private async Task<EstadoEntrevista> EstadoGuardadoAsync()
        {
            return (await _e.Db.Entrevistas.AsNoTracking().SingleAsync()).Estado;
        }

        [Fact]
        public async Task ConClaveYCorreoCorrectos_ConfirmaAvisaALaEmpresaYDevuelveElEstado()
        {
            var d = await PrepararAsync();

            var resultado = await Api(ClaveRetorno).Confirmar(d.Entrevista.Id, Solicitud("rosa@correo.mx"));

            var ok = Assert.IsType<OkObjectResult>(resultado);
            Assert.Equal("Confirmada", Assert.IsType<RespuestaRetornoCop>(ok.Value).Estado);

            var guardada = await _e.Db.Entrevistas.AsNoTracking().SingleAsync();
            Assert.Equal(EstadoEntrevista.Confirmada, guardada.Estado);
            Assert.True(guardada.ConfirmadaDesdeCop);

            var correo = Assert.Single(_e.Correo.Enviados);
            Assert.Equal(d.Empresa.CorreoContacto, correo.Para);
            Assert.Contains("confirmó", correo.Asunto);
        }

        [Fact]
        public async Task DespuesDeConfirmar_BtpLeMandaACopElPutConfirmada()
        {
            var d = await PrepararAsync();

            await Api(ClaveRetorno).Confirmar(d.Entrevista.Id, Solicitud("rosa@correo.mx"));
            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            var peticion = Assert.Single(_cop.Recibidas);
            Assert.Equal(HttpMethod.Put, peticion.Metodo);
            using var json = JsonDocument.Parse(peticion.Cuerpo);
            Assert.Equal("Confirmada", json.RootElement.GetProperty("estado").GetString());
        }

        [Fact]
        public async Task ElCorreoNoDistingueMayusculas()
        {
            var d = await PrepararAsync();

            var resultado = await Api(ClaveRetorno).Confirmar(d.Entrevista.Id, Solicitud("  Rosa@Correo.MX "));

            Assert.IsType<OkObjectResult>(resultado);
            Assert.Equal(EstadoEntrevista.Confirmada, await EstadoGuardadoAsync());
        }

        [Fact]
        public async Task SinClave_RespondeNoAutorizadoYNoCambiaNada()
        {
            var d = await PrepararAsync();

            var resultado = await Api(null).Confirmar(d.Entrevista.Id, Solicitud("rosa@correo.mx"));

            Assert.IsType<UnauthorizedObjectResult>(resultado);
            Assert.Equal(EstadoEntrevista.Programada, await EstadoGuardadoAsync());
            Assert.Empty(_e.Correo.Enviados);
        }

        [Fact]
        public async Task ConLaClaveDeIda_NoSePuedeConfirmar()
        {
            // La clave con la que BTP manda a COP no sirve para el regreso
            var d = await PrepararAsync();

            var resultado = await Api(CopFalso.Clave).Confirmar(d.Entrevista.Id, Solicitud("rosa@correo.mx"));

            Assert.IsType<UnauthorizedObjectResult>(resultado);
            Assert.Equal(EstadoEntrevista.Programada, await EstadoGuardadoAsync());
        }

        [Fact]
        public async Task ConElCorreoDeOtraPersona_RespondeNoEncontrada()
        {
            var d = await PrepararAsync();

            var resultado = await Api(ClaveRetorno).Confirmar(d.Entrevista.Id, Solicitud("jose@correo.mx"));

            Assert.IsType<NotFoundObjectResult>(resultado);
            Assert.Equal(EstadoEntrevista.Programada, await EstadoGuardadoAsync());
        }

        [Fact]
        public async Task SiElCandidatoNoDioPermiso_RespondeNoEncontrada()
        {
            var d = await PrepararAsync(permiso: false);

            var resultado = await Api(ClaveRetorno).Confirmar(d.Entrevista.Id, Solicitud("rosa@correo.mx"));

            Assert.IsType<NotFoundObjectResult>(resultado);
            Assert.Equal(EstadoEntrevista.Programada, await EstadoGuardadoAsync());
        }

        [Fact]
        public async Task EntrevistaCancelada_RespondeConflictoConSuEstado()
        {
            var d = await PrepararAsync();
            d.Entrevista.Estado = EstadoEntrevista.Cancelada;
            await _e.Db.SaveChangesAsync();

            var resultado = await Api(ClaveRetorno).Confirmar(d.Entrevista.Id, Solicitud("rosa@correo.mx"));

            var conflicto = Assert.IsType<ConflictObjectResult>(resultado);
            Assert.Equal("Cancelada", Assert.IsType<RespuestaRetornoCop>(conflicto.Value).Estado);
            Assert.Equal(EstadoEntrevista.Cancelada, await EstadoGuardadoAsync());
        }

        [Fact]
        public async Task YaConfirmada_RespondeBienSinRepetirElAviso()
        {
            var d = await PrepararAsync();
            var api = Api(ClaveRetorno);

            await api.Confirmar(d.Entrevista.Id, Solicitud("rosa@correo.mx"));
            var segunda = await api.Confirmar(d.Entrevista.Id, Solicitud("rosa@correo.mx"));

            Assert.IsType<OkObjectResult>(segunda);
            Assert.Single(_e.Correo.Enviados);
        }

        [Fact]
        public async Task SinClaveDeRetornoConfigurada_NoAceptaPeticiones()
        {
            var d = await PrepararAsync();

            var resultado = await Api(string.Empty, claveConfigurada: string.Empty).Confirmar(d.Entrevista.Id, Solicitud("rosa@correo.mx"));

            var objeto = Assert.IsType<ObjectResult>(resultado);
            Assert.Equal((int)HttpStatusCode.ServiceUnavailable, objeto.StatusCode);
            Assert.Equal(EstadoEntrevista.Programada, await EstadoGuardadoAsync());
        }

        public void Dispose()
        {
            _e.Dispose();
        }
    }
}
