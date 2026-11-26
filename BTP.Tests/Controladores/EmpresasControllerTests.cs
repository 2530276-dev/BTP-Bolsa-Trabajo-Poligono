using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BTP.Tests.Controladores
{
    // Perfil de la empresa: la máscara del teléfono no se guarda en la base de datos
    public class EmpresasControllerTests : IDisposable
    {
        private readonly Escenario _e = new();

        [Fact]
        public async Task Perfil_GuardaElTelefonoSoloConDigitos()
        {
            var usuario = await _e.CrearUsuarioAsync("velas@demo.mx");
            var controlador = _e.Preparar(new EmpresasController(_e.Db, _e.Usuarios), usuario, Roles.Empresa);

            await controlador.Perfil(new Empresa
            {
                NombreComercial = "Velas Luz de Tulancingo",
                Giro = "Velas y artesanías",
                Rfc = "vlt0501019a3",
                Telefono = "775-987-6543",
                CorreoContacto = "ventas@velasluz.mx",
                Direccion = "Calle Morelos 18"
            });

            var empresa = await _e.Db.Empresas.SingleAsync();
            Assert.Equal("7759876543", empresa.Telefono);
            Assert.Equal("VLT0501019A3", empresa.Rfc);
            Assert.Equal(EstatusEmpresa.Pendiente, empresa.Estatus);
        }

        public void Dispose() => _e.Dispose();
    }
}
