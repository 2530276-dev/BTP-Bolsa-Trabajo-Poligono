using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using AdminConstancias = BTP.Web.Areas.Admin.Controllers.ConstanciasController;

namespace BTP.Tests.Controladores
{
    // BTP-RN-06, BTP-RN-07 y BTP-RN-18: constancias, portafolio y su revisión por el Centro
    public class ConstanciasControllerTests : IDisposable
    {
        private readonly Escenario _e = new();
        private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "BTP_Constancias_" + Guid.NewGuid().ToString("N"));

        private CandidatosController Candidatos(ApplicationUser? usuario, params string[] roles)
        {
            var configuracion = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Archivos:CarpetaPrivada"] = _carpeta })
                .Build();

            return _e.Preparar(
                new CandidatosController(_e.Db, _e.Usuarios, new EntornoFalso(_carpeta), configuracion),
                usuario,
                roles);
        }

        private async Task<(ApplicationUser Usuario, Candidato Candidato, Categoria Taller)> ParticipanteAsync()
        {
            var taller = await _e.CrearCategoriaAsync("Uñas y belleza");
            var usuario = await _e.CrearUsuarioAsync("maria@correo.mx", "María Fernanda López");
            var candidato = await _e.CrearCandidatoAsync(usuario);
            return (usuario, candidato, taller);
        }

        private async Task<Constancia> ConstanciaAsync(Candidato candidato, Categoria taller, EstatusConstancia estatus = EstatusConstancia.Pendiente)
        {
            Directory.CreateDirectory(Path.Combine(_carpeta, "constancias"));
            File.WriteAllBytes(Path.Combine(_carpeta, "constancias", "c1.pdf"), Archivos.FirmaPdf);

            var constancia = new Constancia
            {
                CandidatoId = candidato.Id,
                CategoriaId = taller.Id,
                ArchivoRuta = "c1.pdf",
                NombreOriginal = "constancia.pdf",
                TipoContenido = "application/pdf",
                Estatus = estatus
            };

            _e.Db.Constancias.Add(constancia);
            await _e.Db.SaveChangesAsync();
            return constancia;
        }

        // BTP-RN-06: la constancia nueva queda pendiente y el archivo se guarda fuera de wwwroot
        [Fact]
        public async Task SubirConstancia_Valida_QuedaPendienteYSeGuardaElArchivo()
        {
            var (usuario, candidato, taller) = await ParticipanteAsync();

            var resultado = await Candidatos(usuario, Roles.Candidato).SubirConstancia(new SubirConstanciaViewModel
            {
                CategoriaId = taller.Id,
                Archivo = Archivos.Crear("constancia-unas.pdf", Archivos.FirmaPdf)
            });

            Assert.IsType<RedirectToActionResult>(resultado);
            var guardada = Assert.Single(await _e.Db.Constancias.ToListAsync());
            Assert.Equal(EstatusConstancia.Pendiente, guardada.Estatus);
            Assert.Equal(candidato.Id, guardada.CandidatoId);
            Assert.True(File.Exists(Path.Combine(_carpeta, "constancias", guardada.ArchivoRuta)));
            Assert.EndsWith(".pdf", guardada.ArchivoRuta);
        }

        // BTP-RNN-03: el motivo exacto aparece en el formulario y no se guarda nada
        [Fact]
        public async Task SubirConstancia_ArchivoFalso_MuestraElMotivo()
        {
            var (usuario, _, taller) = await ParticipanteAsync();
            var controlador = Candidatos(usuario, Roles.Candidato);

            var resultado = await controlador.SubirConstancia(new SubirConstanciaViewModel
            {
                CategoriaId = taller.Id,
                Archivo = Archivos.Crear("constancia.pdf", Archivos.FirmaExe)
            });

            Assert.IsType<ViewResult>(resultado);
            var error = controlador.ModelState["NuevaConstancia.Archivo"]!.Errors[0].ErrorMessage;
            Assert.Contains("no es PDF, JPG o PNG válido", error);
            Assert.Empty(await _e.Db.Constancias.ToListAsync());
        }

        // BTP-RN-07: máximo 8 fotos
        [Fact]
        public async Task SubirFoto_ConOchoFotos_NoPermiteOtra()
        {
            var (usuario, candidato, _) = await ParticipanteAsync();

            for (var i = 0; i < ValidadorArchivos.MaximoFotos; i++)
            {
                _e.Db.FotosPortafolio.Add(new FotoPortafolio { CandidatoId = candidato.Id, ArchivoRuta = $"f{i}.png", Descripcion = "Trabajo" });
            }

            await _e.Db.SaveChangesAsync();
            var controlador = Candidatos(usuario, Roles.Candidato);

            await controlador.SubirFoto(new SubirFotoViewModel
            {
                Descripcion = "Uñas con diseño floral",
                Archivo = Archivos.Crear("unas.png", Archivos.FirmaPng)
            });

            Assert.Contains("máximo", controlador.ModelState["NuevaFoto.Archivo"]!.Errors[0].ErrorMessage);
            Assert.Equal(ValidadorArchivos.MaximoFotos, await _e.Db.FotosPortafolio.CountAsync());
        }

        // BTP-RN-07: el participante agrega y borra fotos
        [Fact]
        public async Task SubirYEliminarFoto_FuncionaParaSuDueno()
        {
            var (usuario, _, _) = await ParticipanteAsync();

            await Candidatos(usuario, Roles.Candidato).SubirFoto(new SubirFotoViewModel
            {
                Descripcion = "Uñas con diseño floral",
                Archivo = Archivos.Crear("unas.jpg", Archivos.FirmaJpg)
            });

            var foto = Assert.Single(await _e.Db.FotosPortafolio.ToListAsync());
            Assert.Equal("image/jpeg", foto.TipoContenido);

            await Candidatos(usuario, Roles.Candidato).EliminarFoto(foto.Id);

            Assert.Empty(await _e.Db.FotosPortafolio.ToListAsync());
            Assert.False(File.Exists(Path.Combine(_carpeta, "portafolio", foto.ArchivoRuta)));
        }

        // Nadie más puede borrar las fotos de otra persona
        [Fact]
        public async Task EliminarFoto_DeOtroParticipante_DevuelveNotFound()
        {
            var (_, candidato, _) = await ParticipanteAsync();
            _e.Db.FotosPortafolio.Add(new FotoPortafolio { CandidatoId = candidato.Id, ArchivoRuta = "x.png", Descripcion = "Trabajo" });
            await _e.Db.SaveChangesAsync();

            var otro = await _e.CrearUsuarioAsync("otro@correo.mx");
            await _e.CrearCandidatoAsync(otro);

            var resultado = await Candidatos(otro, Roles.Candidato).EliminarFoto(1);

            Assert.IsType<NotFoundResult>(resultado);
            Assert.Single(await _e.Db.FotosPortafolio.ToListAsync());
        }

        // BTP-RN-18: verificar avisa al participante por correo
        [Fact]
        public async Task Verificar_MarcaVerificadaYEnviaCorreo()
        {
            var (_, candidato, taller) = await ParticipanteAsync();
            var constancia = await ConstanciaAsync(candidato, taller);
            var controlador = _e.Preparar(new AdminConstancias(_e.Db, _e.Correo), null, Roles.Administrador);

            await controlador.Verificar(constancia.Id);

            Assert.Equal(EstatusConstancia.Verificada, (await _e.Db.Constancias.FindAsync(constancia.Id))!.Estatus);
            var correo = Assert.Single(_e.Correo.Enviados);
            Assert.Equal("maria@correo.mx", correo.Para);
            Assert.Contains("Verificada por el Centro", correo.Html);
        }

        // BTP-RN-18: rechazar sin motivo no hace nada
        [Fact]
        public async Task Rechazar_SinMotivo_NoCambiaNiEnviaCorreo()
        {
            var (_, candidato, taller) = await ParticipanteAsync();
            var constancia = await ConstanciaAsync(candidato, taller);
            var controlador = _e.Preparar(new AdminConstancias(_e.Db, _e.Correo), null, Roles.Administrador);

            await controlador.Rechazar(new RechazoViewModel { Id = constancia.Id, Motivo = "   " });

            Assert.Equal(EstatusConstancia.Pendiente, (await _e.Db.Constancias.FindAsync(constancia.Id))!.Estatus);
            Assert.Empty(_e.Correo.Enviados);
        }

        // BTP-RN-18: rechazar con motivo guarda el motivo y lo manda por correo
        [Fact]
        public async Task Rechazar_ConMotivo_GuardaElMotivoYAvisa()
        {
            var (_, candidato, taller) = await ParticipanteAsync();
            var constancia = await ConstanciaAsync(candidato, taller);
            var controlador = _e.Preparar(new AdminConstancias(_e.Db, _e.Correo), null, Roles.Administrador);

            await controlador.Rechazar(new RechazoViewModel { Id = constancia.Id, Motivo = "La imagen no se lee." });

            var guardada = (await _e.Db.Constancias.FindAsync(constancia.Id))!;
            Assert.Equal(EstatusConstancia.Rechazada, guardada.Estatus);
            Assert.Equal("La imagen no se lee.", guardada.MotivoRechazo);
            Assert.Contains("La imagen no se lee.", Assert.Single(_e.Correo.Enviados).Html);
        }

        // Un negocio no ve constancias pendientes, aunque el perfil sea visible
        [Fact]
        public async Task VerConstancia_NegocioYConstanciaPendiente_SeNiega()
        {
            var (_, candidato, taller) = await ParticipanteAsync();
            candidato.MostrarPerfilANegocios = true;
            var constancia = await ConstanciaAsync(candidato, taller);

            var negocio = await _e.CrearUsuarioAsync("negocio@correo.mx");
            await _e.CrearEmpresaAsync(negocio);

            var resultado = await Candidatos(negocio, Roles.Empresa).Constancia(constancia.Id);

            Assert.IsType<ForbidResult>(resultado);
        }

        // ...pero sí la ve cuando el Centro ya la verificó
        [Fact]
        public async Task VerConstancia_NegocioYConstanciaVerificada_SePermite()
        {
            var (_, candidato, taller) = await ParticipanteAsync();
            candidato.MostrarPerfilANegocios = true;
            var constancia = await ConstanciaAsync(candidato, taller, EstatusConstancia.Verificada);

            var negocio = await _e.CrearUsuarioAsync("negocio@correo.mx");
            await _e.CrearEmpresaAsync(negocio);

            var resultado = await Candidatos(negocio, Roles.Empresa).Constancia(constancia.Id);

            // El archivo se entrega desde el almacén (disco o base de datos)
            var archivo = Assert.IsType<FileContentResult>(resultado);
            Assert.Equal("application/pdf", archivo.ContentType);
            Assert.Equal(Archivos.FirmaPdf, archivo.FileContents);
        }

        public void Dispose()
        {
            _e.Dispose();

            if (Directory.Exists(_carpeta))
            {
                Directory.Delete(_carpeta, recursive: true);
            }
        }
    }
}
