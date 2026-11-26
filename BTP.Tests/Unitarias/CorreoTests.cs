using BTP.Tests.Apoyo;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BTP.Tests.Unitarias
{
    // Plantillas HTML de los correos
    public class PlantillasCorreoTests
    {
        [Fact]
        public void CambioEstatus_IncluyeDatosYBoton()
        {
            var html = PlantillasCorreo.CambioEstatus(
                "Rosa Pérez", "Barbero o barbera", "Barbería Don Chuy",
                EstatusPostulacion.Entrevista, "Te esperamos el lunes", "http://localhost/Postulaciones/MisPostulaciones");

            Assert.Contains("Hola, Rosa Pérez:", html);
            Assert.Contains("Barbería Don Chuy", html);
            Assert.Contains("Entrevista", html);
            Assert.Contains("Te esperamos el lunes", html);
            Assert.Contains("http://localhost/Postulaciones/MisPostulaciones", html);
        }

        [Fact]
        public void CambioEstatus_EscapaElHtmlQueEscribeElUsuario()
        {
            var html = PlantillasCorreo.CambioEstatus(
                "Rosa", "Vacante", "Empresa",
                EstatusPostulacion.Entrevista, "<script>alert('x')</script>", "http://localhost/");

            Assert.DoesNotContain("<script>", html);
            Assert.Contains("&lt;script&gt;", html);
        }

        [Fact]
        public void CambioEstatus_SinComentarios_NoMuestraElRecuadro()
        {
            var html = PlantillasCorreo.CambioEstatus(
                "Rosa", "Vacante", "Empresa", EstatusPostulacion.EnRevision, null, "http://localhost/");

            Assert.DoesNotContain("Mensaje de la empresa", html);
        }

        [Fact]
        public void Bienvenida_CambiaElTextoSegunElTipoDeCuenta()
        {
            var empresa = PlantillasCorreo.Bienvenida("Luis", esEmpresa: true, "http://localhost/");
            var candidato = PlantillasCorreo.Bienvenida("Rosa", esEmpresa: false, "http://localhost/");

            Assert.Contains("Registrar mi empresa", empresa);
            Assert.Contains("Completar mi perfil", candidato);
        }

        [Fact]
        public void RestablecerContrasena_IncluyeElEnlace()
        {
            var html = PlantillasCorreo.RestablecerContrasena("Rosa", "http://localhost/Cuenta/RestablecerContrasena?codigo=abc");

            Assert.Contains("codigo=abc", html);
            Assert.Contains("3 horas", html);
        }
    }

    // Servicio de correo SMTP (modo prueba y manejo de errores)
    public class ServicioCorreoTests : IDisposable
    {
        private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "btp-correo-" + Guid.NewGuid().ToString("N"));

        private ServicioCorreoSmtp Crear(OpcionesCorreo opciones)
        {
            Directory.CreateDirectory(_carpeta);

            return new ServicioCorreoSmtp(
                Options.Create(opciones),
                NullLogger<ServicioCorreoSmtp>.Instance,
                new EntornoFalso(_carpeta));
        }

        private string[] CorreosGuardados()
        {
            var carpeta = Path.Combine(_carpeta, "ArchivosPrivados", "correos");
            return Directory.Exists(carpeta) ? Directory.GetFiles(carpeta) : Array.Empty<string>();
        }

        [Fact]
        public async Task Deshabilitado_GuardaUnaCopiaEnArchivo()
        {
            var servicio = Crear(new OpcionesCorreo { Habilitado = false });

            var enviado = await servicio.EnviarAsync("rosa@correo.mx", "Prueba BTP", "<p>Hola</p>");

            Assert.True(enviado);
            var archivo = Assert.Single(CorreosGuardados());
            Assert.Contains("rosa@correo.mx", File.ReadAllText(archivo));
        }

        [Fact]
        public async Task SinDestinatario_NoEnviaNada()
        {
            var servicio = Crear(new OpcionesCorreo { Habilitado = false });

            var enviado = await servicio.EnviarAsync("", "Prueba", "<p>Hola</p>");

            Assert.False(enviado);
            Assert.Empty(CorreosGuardados());
        }

        [Fact]
        public async Task ServidorSmtpNoDisponible_DevuelveFalsoSinRomperLaApp()
        {
            // Puerto 1 en la propia computadora: la conexión se rechaza
            var servicio = Crear(new OpcionesCorreo
            {
                Habilitado = true,
                Servidor = "127.0.0.1",
                Puerto = 1,
                UsarSsl = false,
                Usuario = "usuario-mailtrap",
                Password = "x"
            });

            var enviado = await servicio.EnviarAsync("rosa@correo.mx", "Prueba", "<p>Hola</p>");

            Assert.False(enviado);
        }

        public void Dispose()
        {
            if (Directory.Exists(_carpeta))
            {
                Directory.Delete(_carpeta, recursive: true);
            }
        }
    }

    // Mensajes de Identity traducidos
    public class IdentityErroresEspanolTests
    {
        private readonly IdentityErroresEspanol _errores = new();

        [Fact]
        public void PasswordTooShort_EstaEnEspanol()
        {
            Assert.Equal("La contraseña debe tener al menos 8 caracteres.", _errores.PasswordTooShort(8).Description);
        }

        [Fact]
        public void DuplicateEmail_IncluyeElCorreo()
        {
            Assert.Equal("El correo rosa@correo.mx ya está registrado.", _errores.DuplicateEmail("rosa@correo.mx").Description);
        }
    }
}
