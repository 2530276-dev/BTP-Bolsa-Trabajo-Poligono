using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Controllers
{
    // Perfil del buscador de empleo y descarga protegida del currículum
    [Authorize]
    public class CandidatosController : Controller
    {
        private const long TamanioMaximoCv = 2 * 1024 * 1024; // 2 MB

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly string _carpetaCv;

        public CandidatosController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment entorno,
            IConfiguration configuracion)
        {
            _context = context;
            _userManager = userManager;

            // Los CV se guardan FUERA de wwwroot para que no sean públicos.
            // En el servidor la carpeta se configura con "Archivos:CarpetaPrivada".
            _carpetaCv = Path.Combine(RutasPrivadas.Carpeta(configuracion, entorno.ContentRootPath), "cv");
        }

        // GET: /Candidatos/Perfil
        [Authorize(Roles = Roles.Candidato)]
        public async Task<IActionResult> Perfil()
        {
            var usuarioId = _userManager.GetUserId(User)!;
            var candidato = await _context.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);

            if (candidato == null)
            {
                var usuario = await _userManager.GetUserAsync(User);
                candidato = new Candidato
                {
                    NombreCompleto = usuario?.NombreCompleto ?? string.Empty
                };
            }

            return View(new PerfilCandidatoViewModel { Candidato = candidato });
        }

        // POST: /Candidatos/Perfil
        [HttpPost]
        [Authorize(Roles = Roles.Candidato)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Perfil(PerfilCandidatoViewModel modelo)
        {
            var usuarioId = _userManager.GetUserId(User)!;
            var candidato = await _context.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);

            // Validación del archivo PDF
            if (modelo.ArchivoCv != null)
            {
                var extension = Path.GetExtension(modelo.ArchivoCv.FileName).ToLowerInvariant();

                if (extension != ".pdf")
                {
                    ModelState.AddModelError(nameof(modelo.ArchivoCv), "El currículum debe ser un archivo PDF.");
                }
                else if (modelo.ArchivoCv.Length > TamanioMaximoCv)
                {
                    ModelState.AddModelError(nameof(modelo.ArchivoCv), "El archivo no debe pasar de 2 MB.");
                }
                else if (!await EsPdfAsync(modelo.ArchivoCv))
                {
                    ModelState.AddModelError(nameof(modelo.ArchivoCv), "El archivo no parece ser un PDF válido.");
                }
            }

            if (!ModelState.IsValid)
            {
                modelo.Candidato.CvRuta = candidato?.CvRuta;
                return View(modelo);
            }

            var datos = modelo.Candidato;

            if (candidato == null)
            {
                candidato = new Candidato { UsuarioId = usuarioId };
                _context.Candidatos.Add(candidato);
            }

            candidato.NombreCompleto = datos.NombreCompleto.Trim();
            candidato.Telefono = Comodines.SoloDigitos(datos.Telefono);
            candidato.FechaNacimiento = datos.FechaNacimiento;
            candidato.Colonia = datos.Colonia;
            candidato.Escolaridad = datos.Escolaridad;
            candidato.ExperienciaLaboral = datos.ExperienciaLaboral;
            candidato.Habilidades = datos.Habilidades;

            if (modelo.ArchivoCv != null)
            {
                Directory.CreateDirectory(_carpetaCv);

                // Borra el CV anterior si existía
                if (!string.IsNullOrEmpty(candidato.CvRuta))
                {
                    var anterior = Path.Combine(_carpetaCv, candidato.CvRuta);
                    if (System.IO.File.Exists(anterior))
                    {
                        System.IO.File.Delete(anterior);
                    }
                }

                var nombreArchivo = $"{Guid.NewGuid():N}.pdf";

                await using (var flujo = new FileStream(Path.Combine(_carpetaCv, nombreArchivo), FileMode.Create))
                {
                    await modelo.ArchivoCv.CopyToAsync(flujo);
                }

                candidato.CvRuta = nombreArchivo;
            }

            await _context.SaveChangesAsync();

            TempData["Exito"] = "Tu perfil se guardó correctamente.";
            return RedirectToAction("Index", "Vacantes");
        }

        // GET: /Candidatos/Cv/5
        // Pueden verlo: el propio candidato, una empresa a la que se postuló y el administrador
        public async Task<IActionResult> Cv(int id)
        {
            var candidato = await _context.Candidatos.FirstOrDefaultAsync(c => c.Id == id);

            if (candidato == null || string.IsNullOrEmpty(candidato.CvRuta))
            {
                return NotFound();
            }

            var usuarioId = _userManager.GetUserId(User);
            var permitido = candidato.UsuarioId == usuarioId || User.IsInRole(Roles.Administrador);

            if (!permitido && User.IsInRole(Roles.Empresa))
            {
                permitido = await _context.Postulaciones.AnyAsync(p =>
                    p.CandidatoId == id && p.Vacante!.Empresa!.UsuarioId == usuarioId);
            }

            if (!permitido)
            {
                return Forbid();
            }

            var ruta = Path.Combine(_carpetaCv, candidato.CvRuta);

            if (!System.IO.File.Exists(ruta))
            {
                return NotFound();
            }

            var nombreDescarga = $"CV_{candidato.NombreCompleto.Replace(' ', '_')}.pdf";
            return PhysicalFile(ruta, "application/pdf", nombreDescarga);
        }

        // Revisa que el archivo empiece con la firma %PDF
        private static async Task<bool> EsPdfAsync(IFormFile archivo)
        {
            var encabezado = new byte[4];

            await using var flujo = archivo.OpenReadStream();
            var leidos = await flujo.ReadAsync(encabezado.AsMemory(0, 4));

            return leidos == 4 &&
                   encabezado[0] == 0x25 && // %
                   encabezado[1] == 0x50 && // P
                   encabezado[2] == 0x44 && // D
                   encabezado[3] == 0x46;   // F
        }
    }
}
