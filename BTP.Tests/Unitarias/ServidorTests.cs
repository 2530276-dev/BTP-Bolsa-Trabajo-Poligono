using BTP.Tests.Apoyo;
using BTP.Web.Helpers;
using BTP.Web.Services;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace BTP.Tests.Unitarias
{
    // Publicación en Render + Neon: cadena de conexión de PostgreSQL y archivos guardados en la base
    public class ServidorTests : IDisposable
    {
        private readonly Escenario _e = new();

        [Fact]
        public void CadenaConexion_DireccionDeNeon_SeConvierteAlFormatoDeNpgsql()
        {
            var cadena = CadenaConexion.Normalizar(
                "postgresql://btp_owner:Cl%40ve123@ep-ejemplo-123.us-east-2.aws.neon.tech/neondb?sslmode=require&channel_binding=require");

            var datos = new NpgsqlConnectionStringBuilder(cadena);
            Assert.Equal("ep-ejemplo-123.us-east-2.aws.neon.tech", datos.Host);
            Assert.Equal(5432, datos.Port);
            Assert.Equal("neondb", datos.Database);
            Assert.Equal("btp_owner", datos.Username);
            Assert.Equal("Cl@ve123", datos.Password);
            Assert.Equal(SslMode.Require, datos.SslMode);
        }

        [Fact]
        public void CadenaConexion_ConPuerto_LoConserva()
        {
            var datos = new NpgsqlConnectionStringBuilder(
                CadenaConexion.Normalizar("postgres://usuario:clave@localhost:6543/btp?sslmode=disable"));

            Assert.Equal(6543, datos.Port);
            Assert.Equal(SslMode.Disable, datos.SslMode);
        }

        [Fact]
        public void CadenaConexion_FormatoNormal_NoSeModifica()
        {
            const string cadena = "Host=localhost;Port=5432;Database=btp;Username=postgres;Password=postgres";

            Assert.Equal(cadena, CadenaConexion.Normalizar(cadena));
        }

        [Fact]
        public async Task AlmacenBaseDatos_GuardaLeeYBorra()
        {
            IAlmacenArchivos almacen = new AlmacenBaseDatos(_e.Db);

            var nombre = await almacen.GuardarAsync(AlmacenArchivos.Constancias, Archivos.FirmaPdf, ".pdf");

            Assert.EndsWith(".pdf", nombre);
            Assert.Equal(Archivos.FirmaPdf, await almacen.LeerAsync(AlmacenArchivos.Constancias, nombre));

            // Otra carpeta con el mismo nombre no lo encuentra
            Assert.Null(await almacen.LeerAsync(AlmacenArchivos.Cv, nombre));

            await almacen.BorrarAsync(AlmacenArchivos.Constancias, nombre);
            Assert.Null(await almacen.LeerAsync(AlmacenArchivos.Constancias, nombre));
        }

        [Theory]
        [InlineData("BaseDatos", typeof(AlmacenBaseDatos))]
        [InlineData("basedatos", typeof(AlmacenBaseDatos))]
        [InlineData("Disco", typeof(AlmacenDisco))]
        [InlineData(null, typeof(AlmacenDisco))]
        public void Almacen_SeEligeConLaConfiguracion(string? valor, Type esperado)
        {
            var carpeta = Path.Combine(Path.GetTempPath(), "BTP_Almacen_" + Guid.NewGuid().ToString("N"));
            var configuracion = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Archivos:Almacen"] = valor,
                    ["Archivos:CarpetaPrivada"] = carpeta
                })
                .Build();

            var almacen = AlmacenArchivos.Crear(configuracion, _e.Db, carpeta);

            Assert.IsType(esperado, almacen);
        }

        public void Dispose()
        {
            _e.Dispose();
        }
    }
}
