using BTP.Tests.Apoyo;
using BTP.Web.Helpers;

namespace BTP.Tests.Unitarias
{
    // BTP-RNN-03 / BTP-RI-04: tipo real (por contenido) y tamaño de los archivos
    public class ValidadorArchivosTests
    {
        [Theory]
        [InlineData("constancia.pdf", "pdf")]
        [InlineData("constancia.jpg", "jpg")]
        [InlineData("constancia.png", "png")]
        public async Task Constancia_PdfJpgOPng_EsValida(string nombre, string tipo)
        {
            var firma = tipo == "pdf" ? Archivos.FirmaPdf : tipo == "jpg" ? Archivos.FirmaJpg : Archivos.FirmaPng;

            var resultado = await ValidadorArchivos.ValidarAsync(
                Archivos.Crear(nombre, firma),
                ValidadorArchivos.MaximoConstancia,
                ValidadorArchivos.FormatosConstancia);

            Assert.True(resultado.EsValido);
        }

        // Un programa renombrado como .pdf no pasa: se revisa el contenido, no la extensión
        [Fact]
        public async Task Archivo_ConExtensionPdfPeroOtroContenido_SeRechaza()
        {
            var resultado = await ValidadorArchivos.ValidarAsync(
                Archivos.Crear("constancia.pdf", Archivos.FirmaExe),
                ValidadorArchivos.MaximoConstancia,
                ValidadorArchivos.FormatosConstancia);

            Assert.False(resultado.EsValido);
            Assert.Equal("El contenido del archivo no es PDF, JPG o PNG válido, aunque su nombre termine en .pdf.", resultado.Error);
        }

        // El formato real se detecta aunque la extensión diga otra cosa
        [Fact]
        public async Task Png_ConExtensionJpg_SeDetectaComoPng()
        {
            var resultado = await ValidadorArchivos.ValidarAsync(
                Archivos.Crear("foto.jpg", Archivos.FirmaPng),
                ValidadorArchivos.MaximoFoto,
                ValidadorArchivos.FormatosFoto);

            Assert.True(resultado.EsValido);
            Assert.Equal(FormatoArchivo.Png, resultado.Formato);
        }

        [Fact]
        public async Task Constancia_MayorA2MB_SeRechazaConElTamanio()
        {
            var resultado = await ValidadorArchivos.ValidarAsync(
                Archivos.Crear("constancia.pdf", Archivos.FirmaPdf, (long)(2.5 * ValidadorArchivos.MegaByte)),
                ValidadorArchivos.MaximoConstancia,
                ValidadorArchivos.FormatosConstancia);

            Assert.Equal("El archivo pesa 2.5 MB y el máximo permitido es 2 MB.", resultado.Error);
        }

        [Fact]
        public async Task Foto_EnPdf_SeRechazaPorFormato()
        {
            var resultado = await ValidadorArchivos.ValidarAsync(
                Archivos.Crear("trabajo.pdf", Archivos.FirmaPdf),
                ValidadorArchivos.MaximoFoto,
                ValidadorArchivos.FormatosFoto);

            Assert.Equal("Formato no permitido: el archivo es PDF y aquí solo se acepta JPG o PNG.", resultado.Error);
        }

        [Fact]
        public async Task Foto_De3MBExactos_EsValida()
        {
            var resultado = await ValidadorArchivos.ValidarAsync(
                Archivos.Crear("trabajo.png", Archivos.FirmaPng, ValidadorArchivos.MaximoFoto),
                ValidadorArchivos.MaximoFoto,
                ValidadorArchivos.FormatosFoto);

            Assert.True(resultado.EsValido);
        }

        [Theory]
        [InlineData(2250, "3 KB")]
        [InlineData(1048576, "1 MB")]
        [InlineData(3670016, "3.5 MB")]
        public void Megas_MuestraKbOMb(long bytes, string esperado)
        {
            Assert.Equal(esperado, ValidadorArchivos.Megas(bytes));
        }

        [Fact]
        public async Task SinArchivo_PideElegirUno()
        {
            var resultado = await ValidadorArchivos.ValidarAsync(null, ValidadorArchivos.MaximoFoto, ValidadorArchivos.FormatosFoto);

            Assert.Equal("Selecciona un archivo JPG o PNG.", resultado.Error);
        }
    }
}
