using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Services;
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
        private readonly string _carpetaConstancias;
        private readonly string _carpetaPortafolio;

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
            var carpetaPrivada = RutasPrivadas.Carpeta(configuracion, entorno.ContentRootPath);
            _carpetaCv = Path.Combine(carpetaPrivada, "cv");

            // BTP-RN-06 / BTP-RN-07: constancias y fotos también fuera de wwwroot
            _carpetaConstancias = Path.Combine(carpetaPrivada, "constancias");
            _carpetaPortafolio = Path.Combine(carpetaPrivada, "portafolio");
        }

        // GET: /Candidatos/Perfil
        [Authorize(Roles = Roles.Candidato)]
        public async Task<IActionResult> Perfil()
        {
            var usuarioId = _userManager.GetUserId(User)!;
            var candidato = await _context.Candidatos
                .Include(c => c.TalleresCursados)
                .FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);

            if (candidato == null)
            {
                var usuario = await _userManager.GetUserAsync(User);
                candidato = new Candidato
                {
                    NombreCompleto = usuario?.NombreCompleto ?? string.Empty
                };
            }

            var modelo = new PerfilCandidatoViewModel
            {
                Candidato = candidato,
                TalleresSeleccionados = candidato.TalleresCursados.Select(t => t.CategoriaId).ToList(),
                HorariosSeleccionados = candidato.Disponibilidad.Separar()
            };

            await CargarTalleresAsync(modelo);
            return View(modelo);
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

            // BTP-RN-05: solo talleres que existen y están activos (o que ya tenía guardados)
            var talleresAnteriores = candidato == null
                ? new List<int>()
                : await _context.TalleresCursados
                    .Where(t => t.CandidatoId == candidato.Id)
                    .Select(t => t.CategoriaId)
                    .ToListAsync();

            var talleresValidos = await _context.Categorias
                .Where(c => !c.Inactivo || talleresAnteriores.Contains(c.Id))
                .Select(c => c.Id)
                .ToListAsync();

            modelo.TalleresSeleccionados = modelo.TalleresSeleccionados.Distinct().ToList();

            if (modelo.TalleresSeleccionados.Any(id => !talleresValidos.Contains(id)))
            {
                ModelState.AddModelError(nameof(modelo.TalleresSeleccionados), "Uno de los talleres elegidos ya no está disponible. Revisa la lista.");
            }

            if (!ModelState.IsValid)
            {
                modelo.Candidato.CvRuta = candidato?.CvRuta;
                await CargarTalleresAsync(modelo);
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
            candidato.Disponibilidad = EnumHelper.Combinar(modelo.HorariosSeleccionados);
            candidato.MostrarPerfilANegocios = datos.MostrarPerfilANegocios;
            candidato.MostrarTelefono = datos.MostrarTelefono;
            candidato.MostrarCorreo = datos.MostrarCorreo;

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

            await GuardarTalleresAsync(candidato.Id, modelo.TalleresSeleccionados);

            TempData["Exito"] = "Tu perfil se guardó correctamente.";
            TempData["BorradorEnviado"] = "perfil-candidato";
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

        // ===================== Constancias y portafolio =====================

        // GET: /Candidatos/Documentos
        // BTP-RN-06 / BTP-RN-07: pantalla para subir constancias y fotos de trabajos
        [Authorize(Roles = Roles.Candidato)]
        public async Task<IActionResult> Documentos()
        {
            var candidato = await CandidatoActualAsync();

            if (candidato == null)
            {
                TempData["Aviso"] = "Primero completa tu perfil.";
                return RedirectToAction(nameof(Perfil));
            }

            return View(await ArmarDocumentosAsync(candidato));
        }

        // POST: /Candidatos/SubirConstancia
        // BTP-RN-06, BTP-RNN-03, BTP-RI-04
        [HttpPost]
        [Authorize(Roles = Roles.Candidato)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubirConstancia([Bind(Prefix = "NuevaConstancia")] SubirConstanciaViewModel datos)
        {
            var candidato = await CandidatoActualAsync();

            if (candidato == null)
            {
                return RedirectToAction(nameof(Perfil));
            }

            var campoArchivo = "NuevaConstancia." + nameof(datos.Archivo);
            var revision = await ValidadorArchivos.ValidarAsync(
                datos.Archivo,
                ValidadorArchivos.MaximoConstancia,
                ValidadorArchivos.FormatosConstancia);

            if (!revision.EsValido)
            {
                ModelState.AddModelError(campoArchivo, revision.Error!);
            }

            var tallerValido = datos.CategoriaId.HasValue
                && await _context.Categorias.AnyAsync(c => c.Id == datos.CategoriaId && !c.Inactivo);

            if (datos.CategoriaId.HasValue && !tallerValido)
            {
                ModelState.AddModelError("NuevaConstancia." + nameof(datos.CategoriaId), "Ese taller ya no está disponible.");
            }

            if (!ModelState.IsValid)
            {
                var modelo = await ArmarDocumentosAsync(candidato);
                modelo.NuevaConstancia = datos;
                return View(nameof(Documentos), modelo);
            }

            var formato = revision.Formato!.Value;
            var nombreArchivo = await GuardarArchivoAsync(datos.Archivo!, _carpetaConstancias, formato);

            _context.Constancias.Add(new Constancia
            {
                CandidatoId = candidato.Id,
                CategoriaId = datos.CategoriaId!.Value,
                ArchivoRuta = nombreArchivo,
                NombreOriginal = Path.GetFileName(datos.Archivo!.FileName),
                TipoContenido = ValidadorArchivos.TipoMime(formato),
                TamanioBytes = datos.Archivo.Length,
                Estatus = EstatusConstancia.Pendiente
            });

            await _context.SaveChangesAsync();

            await Notificador.AvisarAdministradoresAsync(
                _context,
                "Constancia por verificar",
                $"{candidato.NombreCompleto} subió una constancia de taller.",
                "/Admin/Constancias",
                "bi-patch-question");

            TempData["Exito"] = "Constancia recibida. Queda «Pendiente de verificación» hasta que el Centro la revise.";
            return RedirectToAction(nameof(Documentos));
        }

        // POST: /Candidatos/EliminarConstancia/5
        [HttpPost]
        [Authorize(Roles = Roles.Candidato)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarConstancia(int id)
        {
            var candidato = await CandidatoActualAsync();
            var constancia = await _context.Constancias.FirstOrDefaultAsync(c => c.Id == id);

            // Solo puede borrar las suyas
            if (candidato == null || constancia == null || constancia.CandidatoId != candidato.Id)
            {
                return NotFound();
            }

            BorrarArchivo(_carpetaConstancias, constancia.ArchivoRuta);
            _context.Constancias.Remove(constancia);
            await _context.SaveChangesAsync();

            TempData["Exito"] = "Constancia eliminada.";
            return RedirectToAction(nameof(Documentos));
        }

        // POST: /Candidatos/SubirFoto
        // BTP-RN-07, BTP-RNN-03, BTP-RI-04
        [HttpPost]
        [Authorize(Roles = Roles.Candidato)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubirFoto([Bind(Prefix = "NuevaFoto")] SubirFotoViewModel datos)
        {
            var candidato = await CandidatoActualAsync();

            if (candidato == null)
            {
                return RedirectToAction(nameof(Perfil));
            }

            var campoArchivo = "NuevaFoto." + nameof(datos.Archivo);
            var totalFotos = await _context.FotosPortafolio.CountAsync(f => f.CandidatoId == candidato.Id);

            if (totalFotos >= ValidadorArchivos.MaximoFotos)
            {
                ModelState.AddModelError(campoArchivo,
                    $"Ya tienes {ValidadorArchivos.MaximoFotos} fotos, que es el máximo. Borra una para subir otra.");
            }
            else
            {
                var revision = await ValidadorArchivos.ValidarAsync(
                    datos.Archivo,
                    ValidadorArchivos.MaximoFoto,
                    ValidadorArchivos.FormatosFoto);

                if (!revision.EsValido)
                {
                    ModelState.AddModelError(campoArchivo, revision.Error!);
                }
                else if (ModelState.IsValid)
                {
                    var formato = revision.Formato!.Value;
                    var nombreArchivo = await GuardarArchivoAsync(datos.Archivo!, _carpetaPortafolio, formato);

                    _context.FotosPortafolio.Add(new FotoPortafolio
                    {
                        CandidatoId = candidato.Id,
                        ArchivoRuta = nombreArchivo,
                        TipoContenido = ValidadorArchivos.TipoMime(formato),
                        TamanioBytes = datos.Archivo!.Length,
                        Descripcion = datos.Descripcion!.Trim()
                    });

                    await _context.SaveChangesAsync();

                    TempData["Exito"] = "Foto agregada a tu portafolio.";
                    return RedirectToAction(nameof(Documentos));
                }
            }

            var modelo = await ArmarDocumentosAsync(candidato);
            modelo.NuevaFoto = datos;
            return View(nameof(Documentos), modelo);
        }

        // POST: /Candidatos/EliminarFoto/5
        [HttpPost]
        [Authorize(Roles = Roles.Candidato)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarFoto(int id)
        {
            var candidato = await CandidatoActualAsync();
            var foto = await _context.FotosPortafolio.FirstOrDefaultAsync(f => f.Id == id);

            if (candidato == null || foto == null || foto.CandidatoId != candidato.Id)
            {
                return NotFound();
            }

            BorrarArchivo(_carpetaPortafolio, foto.ArchivoRuta);
            _context.FotosPortafolio.Remove(foto);
            await _context.SaveChangesAsync();

            TempData["Exito"] = "Foto eliminada de tu portafolio.";
            return RedirectToAction(nameof(Documentos));
        }

        // GET: /Candidatos/Constancia/5
        // Pueden verla: el participante, el Centro y un negocio que puede ver el perfil (solo si está verificada)
        public async Task<IActionResult> Constancia(int id)
        {
            var constancia = await _context.Constancias
                .Include(c => c.Candidato)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (constancia?.Candidato == null)
            {
                return NotFound();
            }

            var usuarioId = _userManager.GetUserId(User);
            var permitido = constancia.Candidato.UsuarioId == usuarioId || User.IsInRole(Roles.Administrador);

            if (!permitido && User.IsInRole(Roles.Empresa) && constancia.Estatus == EstatusConstancia.Verificada)
            {
                permitido = await Privacidad.NegocioPuedeVerAsync(_context, usuarioId, constancia.Candidato);
            }

            if (!permitido)
            {
                return Forbid();
            }

            return ServirArchivo(_carpetaConstancias, constancia.ArchivoRuta, constancia.TipoContenido);
        }

        // GET: /Candidatos/Foto/5
        public async Task<IActionResult> Foto(int id)
        {
            var foto = await _context.FotosPortafolio
                .Include(f => f.Candidato)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (foto?.Candidato == null)
            {
                return NotFound();
            }

            var usuarioId = _userManager.GetUserId(User);
            var permitido = foto.Candidato.UsuarioId == usuarioId || User.IsInRole(Roles.Administrador);

            if (!permitido && User.IsInRole(Roles.Empresa))
            {
                permitido = await Privacidad.NegocioPuedeVerAsync(_context, usuarioId, foto.Candidato);
            }

            if (!permitido)
            {
                return Forbid();
            }

            return ServirArchivo(_carpetaPortafolio, foto.ArchivoRuta, foto.TipoContenido);
        }

        private async Task<Candidato?> CandidatoActualAsync()
        {
            var usuarioId = _userManager.GetUserId(User);
            return await _context.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);
        }

        private async Task<DocumentosViewModel> ArmarDocumentosAsync(Candidato candidato)
        {
            return new DocumentosViewModel
            {
                Candidato = candidato,
                Constancias = await _context.Constancias
                    .Include(c => c.Categoria)
                    .Where(c => c.CandidatoId == candidato.Id)
                    .OrderByDescending(c => c.FechaSubida)
                    .AsNoTracking()
                    .ToListAsync(),
                Fotos = await _context.FotosPortafolio
                    .Where(f => f.CandidatoId == candidato.Id)
                    .OrderByDescending(f => f.FechaSubida)
                    .AsNoTracking()
                    .ToListAsync(),
                Talleres = await _context.Categorias
                    .Where(c => !c.Inactivo)
                    .OrderBy(c => c.Nombre)
                    .AsNoTracking()
                    .ToListAsync()
            };
        }

        // Guarda el archivo con un nombre nuevo y la extensión de su contenido real
        private static async Task<string> GuardarArchivoAsync(IFormFile archivo, string carpeta, FormatoArchivo formato)
        {
            Directory.CreateDirectory(carpeta);

            var nombre = $"{Guid.NewGuid():N}{ValidadorArchivos.Extension(formato)}";

            await using var flujo = new FileStream(Path.Combine(carpeta, nombre), FileMode.Create);
            await archivo.CopyToAsync(flujo);

            return nombre;
        }

        private static void BorrarArchivo(string carpeta, string nombre)
        {
            var ruta = Path.Combine(carpeta, Path.GetFileName(nombre));

            if (System.IO.File.Exists(ruta))
            {
                System.IO.File.Delete(ruta);
            }
        }

        private IActionResult ServirArchivo(string carpeta, string nombre, string tipo)
        {
            var ruta = Path.Combine(carpeta, Path.GetFileName(nombre));

            if (!System.IO.File.Exists(ruta))
            {
                return NotFound();
            }

            return PhysicalFile(ruta, tipo);
        }

        // BTP-RN-05: deja en la base exactamente los talleres elegidos
        private async Task GuardarTalleresAsync(int candidatoId, List<int> elegidos)
        {
            var actuales = await _context.TalleresCursados
                .Where(t => t.CandidatoId == candidatoId)
                .ToListAsync();

            foreach (var quitado in actuales.Where(t => !elegidos.Contains(t.CategoriaId)))
            {
                _context.TalleresCursados.Remove(quitado);
            }

            foreach (var nuevo in elegidos.Where(id => actuales.All(t => t.CategoriaId != id)))
            {
                _context.TalleresCursados.Add(new TallerCursado
                {
                    CandidatoId = candidatoId,
                    CategoriaId = nuevo
                });
            }

            await _context.SaveChangesAsync();
        }

        // Talleres activos más los que el participante ya tenía (aunque se hayan desactivado)
        private async Task CargarTalleresAsync(PerfilCandidatoViewModel modelo)
        {
            var elegidos = modelo.TalleresSeleccionados;

            modelo.TalleresDisponibles = await _context.Categorias
                .Where(c => !c.Inactivo || elegidos.Contains(c.Id))
                .OrderBy(c => c.Nombre)
                .AsNoTracking()
                .ToListAsync();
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
