using System.Net;
using System.Text.Json;
using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Tests.Unitarias
{
    // Envío de entrevistas a COP: cola en la base, PUT/DELETE con la clave y reintentos.
    // COP se simula con un HttpMessageHandler falso (Apoyo/CopFalso.cs).
    public class IntegracionCopTests : IDisposable
    {
        private readonly Escenario _e = new();
        private readonly CopFalso _cop = new();

        private sealed record Datos(ApplicationUser UsuarioEmpresa, ApplicationUser UsuarioCandidato, Candidato Candidato, Postulacion Postulacion);

        private async Task<Datos> PrepararAsync(bool permiso)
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

            return new Datos(usuarioEmpresa, usuarioCandidato, candidato, postulacion);
        }

        private EntrevistasController Controlador(ApplicationUser usuario, string rol)
        {
            return _e.Preparar(new EntrevistasController(_e.Db, _e.Usuarios, _e.Correo), usuario, rol);
        }

        private async Task<Entrevista> AgendarAsync(Datos d, ModalidadEntrevista modalidad = ModalidadEntrevista.EnLinea)
        {
            var formulario = new EntrevistaFormulario
            {
                PostulacionId = d.Postulacion.Id,
                Fecha = new DateOnly(2099, 3, 4),
                Hora = new TimeOnly(9, 5),
                DuracionMinutos = 45,
                Modalidad = modalidad,
                Lugar = "Calle Hidalgo 120, Tulancingo",
                Enlace = "https://meet.google.com/abc-defg-hij",
                Notas = "Ten tu cámara encendida."
            };

            await Controlador(d.UsuarioEmpresa, Roles.Empresa).Agendar(formulario);
            return await _e.Db.Entrevistas.SingleAsync();
        }

        // ----- Sin permiso -----

        [Fact]
        public async Task SinPermiso_NoSeEncolaNiSeEnviaNada()
        {
            var d = await PrepararAsync(permiso: false);
            var entrevista = await AgendarAsync(d);
            await Controlador(d.UsuarioCandidato, Roles.Candidato).PedirCambio(entrevista.Id, "Ese día trabajo");
            await Controlador(d.UsuarioEmpresa, Roles.Empresa).Cancelar(entrevista.Id, "Ya no se necesita");

            Assert.Equal(0, await _e.Db.EnviosCopPendientes.CountAsync());

            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();
            Assert.Empty(_cop.Recibidas);
        }

        // ----- Con permiso -----

        [Fact]
        public async Task ConPermiso_ElAgendarNoEsperaACop_SoloEncola()
        {
            var d = await PrepararAsync(permiso: true);

            await AgendarAsync(d);

            // La acción de la empresa terminó sin llamar a COP; el envío quedó en la cola
            Assert.Empty(_cop.Recibidas);
            var envio = await _e.Db.EnviosCopPendientes.SingleAsync();
            Assert.Equal(OperacionCop.Guardar, envio.Operacion);
        }

        [Fact]
        public async Task ConPermiso_MandaPutConLaClaveYElJsonDelContrato()
        {
            var d = await PrepararAsync(permiso: true);
            var entrevista = await AgendarAsync(d);

            var enviados = await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            Assert.Equal(1, enviados);
            var peticion = Assert.Single(_cop.Recibidas);
            Assert.Equal(HttpMethod.Put, peticion.Metodo);
            Assert.Equal($"{CopFalso.UrlBase}/integracion/btp/entrevistas/{entrevista.Id}", peticion.Url);
            Assert.Equal(CopFalso.Clave, peticion.Clave);

            using var json = JsonDocument.Parse(peticion.Cuerpo);
            var raiz = json.RootElement;
            Assert.Equal("rosa@correo.mx", raiz.GetProperty("correoCandidato").GetString());
            Assert.Equal("Barbería Don Chuy", raiz.GetProperty("empresa").GetString());
            Assert.Equal("Barbero o barbera", raiz.GetProperty("puesto").GetString());
            Assert.Equal("2099-03-04", raiz.GetProperty("fecha").GetString());
            Assert.Equal("09:05", raiz.GetProperty("hora").GetString());
            Assert.Equal(45, raiz.GetProperty("duracionMinutos").GetInt32());
            Assert.Equal("En línea", raiz.GetProperty("modalidad").GetString());
            Assert.Equal(JsonValueKind.Null, raiz.GetProperty("lugar").ValueKind);
            Assert.Equal("https://meet.google.com/abc-defg-hij", raiz.GetProperty("enlace").GetString());
            Assert.Equal("Ten tu cámara encendida.", raiz.GetProperty("notas").GetString());
            Assert.Equal("Programada", raiz.GetProperty("estado").GetString());
            Assert.Equal($"{CopFalso.UrlPublicaBtp}/Postulaciones/Entrevista/{entrevista.Id}", raiz.GetProperty("urlBtp").GetString());

            // Enviado bien: sale de la cola
            Assert.Equal(0, await _e.Db.EnviosCopPendientes.CountAsync());
        }

        [Fact]
        public async Task ConPermiso_CambioSolicitado_SeMandaConElTextoDelContrato()
        {
            var d = await PrepararAsync(permiso: true);
            var entrevista = await AgendarAsync(d, ModalidadEntrevista.Telefonica);
            await Controlador(d.UsuarioCandidato, Roles.Candidato).PedirCambio(entrevista.Id, "Ese día trabajo");

            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            // Los dos cambios se juntaron en un solo PUT con el estado más reciente
            var peticion = Assert.Single(_cop.Recibidas);
            using var json = JsonDocument.Parse(peticion.Cuerpo);
            Assert.Equal("Cambio solicitado", json.RootElement.GetProperty("estado").GetString());
            Assert.Equal("Telefónica", json.RootElement.GetProperty("modalidad").GetString());
        }

        [Fact]
        public async Task Cancelar_MandaDelete()
        {
            var d = await PrepararAsync(permiso: true);
            var entrevista = await AgendarAsync(d);
            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();
            _cop.Recibidas.Clear();

            await Controlador(d.UsuarioEmpresa, Roles.Empresa).Cancelar(entrevista.Id, "La vacante ya se cubrió");
            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            var peticion = Assert.Single(_cop.Recibidas);
            Assert.Equal(HttpMethod.Delete, peticion.Metodo);
            Assert.Equal($"{CopFalso.UrlBase}/integracion/btp/entrevistas/{entrevista.Id}", peticion.Url);
            Assert.Equal(CopFalso.Clave, peticion.Clave);
        }

        [Fact]
        public async Task QuitarElPermiso_MandaDelete()
        {
            var d = await PrepararAsync(permiso: true);
            var entrevista = await AgendarAsync(d);
            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();
            _cop.Recibidas.Clear();

            d.Candidato.MostrarEntrevistasEnCop = false;
            await _e.Db.SaveChangesAsync();
            await ColaCop.SincronizarPermisoAsync(_e.Db, d.Candidato.Id, permiso: false);
            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            var peticion = Assert.Single(_cop.Recibidas);
            Assert.Equal(HttpMethod.Delete, peticion.Metodo);
            Assert.EndsWith($"/integracion/btp/entrevistas/{entrevista.Id}", peticion.Url);
        }

        [Fact]
        public async Task ActivarElPermiso_MandaSusEntrevistasActivas()
        {
            var d = await PrepararAsync(permiso: false);
            var entrevista = await AgendarAsync(d);
            Assert.Equal(0, await _e.Db.EnviosCopPendientes.CountAsync());

            d.Candidato.MostrarEntrevistasEnCop = true;
            await _e.Db.SaveChangesAsync();
            await ColaCop.SincronizarPermisoAsync(_e.Db, d.Candidato.Id, permiso: true);
            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            var peticion = Assert.Single(_cop.Recibidas);
            Assert.Equal(HttpMethod.Put, peticion.Metodo);
            Assert.EndsWith($"/integracion/btp/entrevistas/{entrevista.Id}", peticion.Url);
        }

        [Fact]
        public async Task SiElCandidatoQuitaElPermisoAntesDelEnvio_SeMandaDeleteYNoSusDatos()
        {
            var d = await PrepararAsync(permiso: true);
            await AgendarAsync(d);

            // Quita el permiso directamente en la base, sin pasar por la cola
            d.Candidato.MostrarEntrevistasEnCop = false;
            await _e.Db.SaveChangesAsync();

            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            var peticion = Assert.Single(_cop.Recibidas);
            Assert.Equal(HttpMethod.Delete, peticion.Metodo);
            Assert.Equal(string.Empty, peticion.Cuerpo);
        }

        // ----- Fallos y reintentos -----

        [Fact]
        public async Task SiCopFalla_QuedaPendienteYSeReintenta()
        {
            var d = await PrepararAsync(permiso: true);
            await AgendarAsync(d);

            // 1) COP está despertando: responde 503
            _cop.Respuesta = HttpStatusCode.ServiceUnavailable;
            var enviados = await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            Assert.Equal(0, enviados);
            var envio = await _e.Db.EnviosCopPendientes.AsNoTracking().SingleAsync();
            Assert.Equal(1, envio.Intentos);
            Assert.False(envio.Abandonado);
            Assert.Contains("503", envio.UltimoError);
            Assert.True(envio.ProximoIntentoUtc > DateTime.UtcNow);

            // 2) Antes de su hora no se vuelve a intentar
            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();
            Assert.Single(_cop.Recibidas);

            // 3) Llega la hora del reintento y COP ya respondió
            var guardado = await _e.Db.EnviosCopPendientes.SingleAsync();
            guardado.ProximoIntentoUtc = DateTime.UtcNow.AddSeconds(-1);
            await _e.Db.SaveChangesAsync();
            _cop.Respuesta = HttpStatusCode.OK;

            enviados = await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            Assert.Equal(1, enviados);
            Assert.Equal(2, _cop.Recibidas.Count);
            Assert.Equal(0, await _e.Db.EnviosCopPendientes.CountAsync());
        }

        [Fact]
        public async Task SiCopNoContesta_QuedaPendienteConElError()
        {
            var d = await PrepararAsync(permiso: true);
            await AgendarAsync(d);
            _cop.SinConexion = true;

            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            var envio = await _e.Db.EnviosCopPendientes.AsNoTracking().SingleAsync();
            Assert.Equal(1, envio.Intentos);
            Assert.Equal("No se pudo conectar con COP.", envio.UltimoError);
        }

        [Fact]
        public void RegistrarFallo_EsperaCrecienteYSeDejaTras24Horas()
        {
            var inicio = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
            var envio = new EnvioCopPendiente
            {
                FechaCreacionUtc = inicio,
                LimiteUtc = inicio.AddHours(ProcesadorEnviosCop.HorasMaximasDeReintento)
            };

            ProcesadorEnviosCop.RegistrarFallo(envio, "HTTP 503", inicio);
            Assert.Equal(inicio.AddMinutes(1), envio.ProximoIntentoUtc);

            ProcesadorEnviosCop.RegistrarFallo(envio, "HTTP 503", inicio);
            Assert.Equal(inicio.AddMinutes(2), envio.ProximoIntentoUtc);

            ProcesadorEnviosCop.RegistrarFallo(envio, "HTTP 503", inicio);
            Assert.Equal(inicio.AddMinutes(4), envio.ProximoIntentoUtc);
            Assert.False(envio.Abandonado);

            // Pasadas las 24 horas se deja de intentar solo
            ProcesadorEnviosCop.RegistrarFallo(envio, "HTTP 503", inicio.AddHours(24));
            Assert.True(envio.Abandonado);
        }

        [Fact]
        public async Task ReintentarAhora_VuelveAActivarLosAbandonados()
        {
            var d = await PrepararAsync(permiso: true);
            await AgendarAsync(d);
            var envio = await _e.Db.EnviosCopPendientes.SingleAsync();
            envio.Abandonado = true;
            envio.ProximoIntentoUtc = DateTime.UtcNow.AddHours(1);
            await _e.Db.SaveChangesAsync();

            var total = await ProcesadorEnviosCop.ReprogramarTodosAsync(_e.Db);
            await _cop.Procesador(_e.Db).ProcesarPendientesAsync();

            Assert.Equal(1, total);
            Assert.Single(_cop.Recibidas);
            Assert.Equal(0, await _e.Db.EnviosCopPendientes.CountAsync());
        }

        [Fact]
        public async Task SinClaveConfigurada_NoSeIntentaYQuedaEnLaCola()
        {
            var d = await PrepararAsync(permiso: true);
            await AgendarAsync(d);

            var sinClave = new ClienteCop(
                new HttpClient(_cop),
                Microsoft.Extensions.Options.Options.Create(new OpcionesCop { UrlBase = CopFalso.UrlBase }));
            var procesador = new ProcesadorEnviosCop(_e.Db, sinClave, Microsoft.Extensions.Logging.Abstractions.NullLogger<ProcesadorEnviosCop>.Instance);

            await procesador.ProcesarPendientesAsync();

            Assert.Empty(_cop.Recibidas);
            Assert.Equal(1, await _e.Db.EnviosCopPendientes.CountAsync());
        }

        // ----- Enlaces de BTP hacia COP -----

        [Fact]
        public void PaginaAppCop_SeMuestraEnSuDireccionPublica()
        {
            var controlador = new HomeController(_e.Db);

            var resultado = controlador.AppCop();

            Assert.IsType<ViewResult>(resultado);

            // Dirección corta para compartir: /app-cop (sin iniciar sesión)
            var ruta = typeof(HomeController)
                .GetMethod(nameof(HomeController.AppCop))!
                .GetCustomAttributes(typeof(HttpGetAttribute), false)
                .Cast<HttpGetAttribute>()
                .Single();
            Assert.Equal("/app-cop", ruta.Template);
            Assert.Empty(typeof(HomeController).GetMethod(nameof(HomeController.AppCop))!
                .GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true));
        }

        public void Dispose()
        {
            _e.Dispose();
        }
    }
}
