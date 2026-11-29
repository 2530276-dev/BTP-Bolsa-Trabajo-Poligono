using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace BTP.Tests.Controladores
{
    // BTP-RN-13, BTP-RN-14, BTP-RN-15 y BTP-RI-06: buscador de participantes y contacto
    public class ParticipantesControllerTests : IDisposable
    {
        private readonly Escenario _e = new();

        private ParticipantesController Controlador(ApplicationUser negocio)
        {
            return _e.Preparar(new ParticipantesController(_e.Db, _e.Usuarios, _e.Correo), negocio, Roles.Empresa);
        }

        private async Task<ApplicationUser> NegocioAsync(EstatusEmpresa estatus = EstatusEmpresa.Aprobada)
        {
            var usuario = await _e.CrearUsuarioAsync("negocio@demo.mx", "Luis Hernández");
            await _e.CrearEmpresaAsync(usuario, estatus);
            return usuario;
        }

        private async Task<Candidato> ParticipanteAsync(string correo, string nombre, bool visible, Categoria? taller = null, string? habilidades = null)
        {
            var candidato = await _e.CrearCandidatoAsync(await _e.CrearUsuarioAsync(correo, nombre));
            candidato.NombreCompleto = nombre;
            candidato.MostrarPerfilANegocios = visible;
            candidato.Habilidades = habilidades;

            if (taller != null)
            {
                _e.Db.TalleresCursados.Add(new TallerCursado { CandidatoId = candidato.Id, CategoriaId = taller.Id });
            }

            await _e.Db.SaveChangesAsync();
            return candidato;
        }

        private static BuscarParticipantesViewModel Modelo(IActionResult resultado) =>
            Assert.IsType<BuscarParticipantesViewModel>(Assert.IsType<ViewResult>(resultado).Model);

        // BTP-RN-13: privacidad, solo aparecen quienes lo autorizaron
        [Fact]
        public async Task Buscar_SoloMuestraPerfilesAutorizados()
        {
            var negocio = await NegocioAsync();
            await ParticipanteAsync("jose@correo.mx", "José Ángel Ramírez", visible: true);
            await ParticipanteAsync("daniela@correo.mx", "Daniela Cruz", visible: false);

            var modelo = Modelo(await Controlador(negocio).Index(new BuscarParticipantesViewModel()));

            Assert.Equal("José Ángel Ramírez", Assert.Single(modelo.Resultados).NombreCompleto);
        }

        // BTP-RN-20 / BTP-RN-19: retirados o suspendidos no aparecen
        [Fact]
        public async Task Buscar_NoMuestraPerfilesRetiradosNiSuspendidos()
        {
            var negocio = await NegocioAsync();
            var retirado = await ParticipanteAsync("retirado@correo.mx", "Perfil Retirado", visible: true);
            retirado.PerfilRetirado = true;
            var suspendido = await ParticipanteAsync("suspendido@correo.mx", "Cuenta Suspendida", visible: true);
            (await _e.Usuarios.FindByIdAsync(suspendido.UsuarioId))!.MotivoSuspension = "Contenido inapropiado";
            await _e.Db.SaveChangesAsync();

            var modelo = Modelo(await Controlador(negocio).Index(new BuscarParticipantesViewModel()));

            Assert.Empty(modelo.Resultados);
        }

        // BTP-RN-13: filtro por taller cursado
        [Fact]
        public async Task Buscar_PorTaller_FiltraLosResultados()
        {
            var negocio = await NegocioAsync();
            var barberia = await _e.CrearCategoriaAsync("Barbería");
            var unas = await _e.CrearCategoriaAsync("Uñas y belleza");
            await ParticipanteAsync("jose@correo.mx", "José Ángel Ramírez", true, barberia);
            await ParticipanteAsync("maria@correo.mx", "María Fernanda López", true, unas);

            var modelo = Modelo(await Controlador(negocio).Index(new BuscarParticipantesViewModel { TallerId = unas.Id }));

            var resultado = Assert.Single(modelo.Resultados);
            Assert.Equal("María Fernanda López", resultado.NombreCompleto);
            Assert.Contains("Uñas y belleza", resultado.Talleres);
        }

        // BTP-RN-13: filtro por habilidad
        [Fact]
        public async Task Buscar_PorHabilidad_FiltraLosResultados()
        {
            var negocio = await NegocioAsync();
            await ParticipanteAsync("jose@correo.mx", "José Ángel Ramírez", true, habilidades: "Corte clásico, fade");
            await ParticipanteAsync("maria@correo.mx", "María Fernanda López", true, habilidades: "Uñas acrílicas, gel");

            var modelo = Modelo(await Controlador(negocio).Index(new BuscarParticipantesViewModel { Habilidad = "gel" }));

            Assert.Equal("María Fernanda López", Assert.Single(modelo.Resultados).NombreCompleto);
        }

        // BTP-RN-13: paginación de 10 en 10
        [Fact]
        public async Task Buscar_ConDoceParticipantes_LaSegundaPaginaTieneDos()
        {
            var negocio = await NegocioAsync();

            for (var i = 1; i <= 12; i++)
            {
                await ParticipanteAsync($"p{i}@correo.mx", $"Participante {i:00}", visible: true);
            }

            var modelo = Modelo(await Controlador(negocio).Index(new BuscarParticipantesViewModel { Pagina = 2 }));

            Assert.Equal(12, modelo.TotalResultados);
            Assert.Equal(2, modelo.TotalPaginas);
            Assert.Equal(2, modelo.Resultados.Count);
        }

        // Un negocio que el Centro no ha aprobado no puede buscar
        [Fact]
        public async Task Buscar_NegocioPendiente_SeRedirigeAlPerfil()
        {
            var negocio = await NegocioAsync(EstatusEmpresa.Pendiente);

            var resultado = await Controlador(negocio).Index(new BuscarParticipantesViewModel());

            Assert.Equal("Perfil", Assert.IsType<RedirectToActionResult>(resultado).ActionName);
        }

        // BTP-RN-14: un perfil privado no se puede abrir escribiendo su número
        [Fact]
        public async Task Perfil_Privado_DevuelveNotFound()
        {
            var negocio = await NegocioAsync();
            var privado = await ParticipanteAsync("daniela@correo.mx", "Daniela Cruz", visible: false);

            Assert.IsType<NotFoundResult>(await Controlador(negocio).Perfil(privado.Id));
        }

        // BTP-RI-06: solo se muestran los datos de contacto autorizados
        [Fact]
        public async Task Perfil_MuestraSoloLosDatosDeContactoAutorizados()
        {
            var negocio = await NegocioAsync();
            var participante = await ParticipanteAsync("jose@correo.mx", "José Ángel Ramírez", visible: true);
            participante.MostrarCorreo = true;
            participante.MostrarTelefono = false;
            await _e.Db.SaveChangesAsync();

            var resultado = await Controlador(negocio).Perfil(participante.Id);
            var modelo = Assert.IsType<PerfilParticipanteViewModel>(Assert.IsType<ViewResult>(resultado).Model);

            Assert.Equal("jose@correo.mx", modelo.Correo);
            Assert.Null(modelo.Telefono);
        }

        // BTP-RN-15: el mensaje llega por correo al participante con los datos del negocio
        [Fact]
        public async Task Contactar_EnviaCorreoAlParticipanteSinRevelarSuCorreo()
        {
            var negocio = await NegocioAsync();
            var participante = await ParticipanteAsync("jose@correo.mx", "José Ángel Ramírez", visible: true);
            var controlador = Controlador(negocio);

            var resultado = await controlador.Contactar(new ContactarParticipanteViewModel
            {
                CandidatoId = participante.Id,
                Mensaje = "Hola, buscamos barbero para fines de semana. ¿Te interesa?"
            });

            Assert.IsType<RedirectToActionResult>(resultado);
            var correo = Assert.Single(_e.Correo.Enviados);
            Assert.Equal("jose@correo.mx", correo.Para);
            Assert.Contains("Barbería Don Chuy", correo.Html);
            Assert.Contains("Luis Hernández", correo.Html);
            Assert.DoesNotContain("jose@correo.mx", controlador.TempData["Exito"]!.ToString()!);
        }

        // BTP-RN-15: no se puede contactar a alguien con perfil privado
        [Fact]
        public async Task Contactar_PerfilPrivado_NoEnviaNada()
        {
            var negocio = await NegocioAsync();
            var privado = await ParticipanteAsync("daniela@correo.mx", "Daniela Cruz", visible: false);

            var resultado = await Controlador(negocio).Contactar(new ContactarParticipanteViewModel
            {
                CandidatoId = privado.Id,
                Mensaje = "Hola, ¿te interesa trabajar con nosotros?"
            });

            Assert.IsType<NotFoundResult>(resultado);
            Assert.Empty(_e.Correo.Enviados);
        }

        public void Dispose() => _e.Dispose();
    }
}
