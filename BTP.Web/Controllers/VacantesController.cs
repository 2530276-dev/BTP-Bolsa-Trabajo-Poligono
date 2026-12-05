using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Services;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Controllers
{
    // Módulo de vacantes: búsqueda pública y CRUD para empresas
    public class VacantesController : Controller
    {
        private const int VacantesPorPagina = 9;

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VacantesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Vacantes  (búsqueda con filtros y paginación)
        public async Task<IActionResult> Index(BuscarVacantesViewModel filtro)
        {
            var hoy = DateTime.Today;

            var consulta = _context.Vacantes
                .Include(v => v.Empresa)
                .Include(v => v.Categoria)
                .Where(v => v.Estatus == EstatusVacante.Publicada && (v.FechaCierre == null || v.FechaCierre >= hoy))
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(filtro.Q))
            {
                // Sin distinguir mayúsculas: PostgreSQL sí las distingue al buscar
                var texto = filtro.Q.Trim().ToLower();

                // BTP-RN-10: también busca en las habilidades solicitadas y los requisitos
                consulta = consulta.Where(v =>
                    v.Titulo.ToLower().Contains(texto) ||
                    v.Descripcion.ToLower().Contains(texto) ||
                    v.Requisitos.ToLower().Contains(texto) ||
                    (v.HabilidadesSolicitadas != null && v.HabilidadesSolicitadas.ToLower().Contains(texto)) ||
                    v.Empresa!.NombreComercial.ToLower().Contains(texto));
            }

            if (filtro.CategoriaId.HasValue)
            {
                consulta = consulta.Where(v => v.CategoriaId == filtro.CategoriaId);
            }

            if (filtro.Modalidad.HasValue)
            {
                consulta = consulta.Where(v => v.Modalidad == filtro.Modalidad);
            }

            if (filtro.Jornada.HasValue)
            {
                consulta = consulta.Where(v => v.Jornada == filtro.Jornada);
            }

            // BTP-RN-10: tipo de puesto (por ejemplo "Aprendiz")
            if (filtro.TipoPuesto.HasValue)
            {
                consulta = consulta.Where(v => v.TipoPuesto == filtro.TipoPuesto);
            }

            // BTP-RN-10: vacantes que incluyen la franja de horario elegida
            if (filtro.Horario.HasValue && filtro.Horario != Horario.Ninguno)
            {
                var franja = filtro.Horario.Value;
                consulta = consulta.Where(v => (v.Horario & franja) == franja);
            }

            filtro.TotalResultados = await consulta.CountAsync();
            filtro.TotalPaginas = Math.Max(1, (int)Math.Ceiling(filtro.TotalResultados / (double)VacantesPorPagina));
            filtro.Pagina = Math.Clamp(filtro.Pagina, 1, filtro.TotalPaginas);

            filtro.Resultados = await consulta
                .OrderByDescending(v => v.FechaPublicacion)
                .Skip((filtro.Pagina - 1) * VacantesPorPagina)
                .Take(VacantesPorPagina)
                .ToListAsync();

            ViewBag.Categorias = new SelectList(
                await _context.Categorias.Where(c => !c.Inactivo).OrderBy(c => c.Nombre).ToListAsync(), "Id", "Nombre", filtro.CategoriaId);

            return View(filtro);
        }

        // GET: /Vacantes/Detalles/5
        public async Task<IActionResult> Detalles(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vacante = await _context.Vacantes
                .Include(v => v.Empresa)
                .Include(v => v.Categoria)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vacante == null)
            {
                return NotFound();
            }

            var usuarioId = _userManager.GetUserId(User);
            var esDuenia = vacante.Empresa?.UsuarioId == usuarioId;
            var esAdmin = User.IsInRole(Roles.Administrador);

            // Las vacantes no publicadas solo las ve su empresa o el administrador
            if (!vacante.EstaVigente && !esDuenia && !esAdmin)
            {
                return NotFound();
            }

            var modelo = new DetalleVacanteViewModel
            {
                Vacante = vacante,
                EsDuenia = esDuenia,
                EsCandidato = User.IsInRole(Roles.Candidato),
                TotalPostulaciones = await _context.Postulaciones.CountAsync(p => p.VacanteId == vacante.Id)
            };

            if (modelo.EsCandidato)
            {
                var candidato = await _context.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);
                modelo.TienePerfil = candidato != null;

                if (candidato != null)
                {
                    modelo.MiPostulacion = await _context.Postulaciones
                        .FirstOrDefaultAsync(p => p.VacanteId == vacante.Id && p.CandidatoId == candidato.Id);
                }
            }

            return View(modelo);
        }

        // GET: /Vacantes/MisVacantes
        [Authorize(Roles = Roles.Empresa)]
        public async Task<IActionResult> MisVacantes()
        {
            var empresa = await ObtenerEmpresaActualAsync();

            if (empresa == null)
            {
                TempData["Aviso"] = "Primero registra los datos de tu empresa.";
                return RedirectToAction("Perfil", "Empresas");
            }

            ViewBag.Empresa = empresa;

            var vacantes = await _context.Vacantes
                .Include(v => v.Categoria)
                .Include(v => v.Postulaciones)
                .Where(v => v.EmpresaId == empresa.Id)
                .OrderByDescending(v => v.FechaPublicacion)
                .AsNoTracking()
                .ToListAsync();

            return View(vacantes);
        }

        // GET: /Vacantes/Crear
        [Authorize(Roles = Roles.Empresa)]
        public async Task<IActionResult> Crear()
        {
            var empresa = await ObtenerEmpresaActualAsync();
            var redireccion = ValidarEmpresaPuedePublicar(empresa);

            if (redireccion != null)
            {
                return redireccion;
            }

            await CargarCategoriasAsync();
            return View(new Vacante { FechaCierre = DateTime.Today.AddDays(30) });
        }

        // POST: /Vacantes/Crear
        [HttpPost]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(
            [Bind("CategoriaId,Titulo,Descripcion,Requisitos,Prestaciones,SalarioMinimo,SalarioMaximo,TipoPuesto,HabilidadesSolicitadas,Jornada,Modalidad,Ubicacion,Plazas,FechaCierre")] Vacante vacante,
            List<Horario>? horarios = null)
        {
            var empresa = await ObtenerEmpresaActualAsync();
            var redireccion = ValidarEmpresaPuedePublicar(empresa);

            if (redireccion != null)
            {
                return redireccion;
            }

            vacante.Horario = EnumHelper.Combinar(horarios);

            if (!ModelState.IsValid)
            {
                await CargarCategoriasAsync(vacante.CategoriaId);
                return View(vacante);
            }

            vacante.EmpresaId = empresa!.Id;
            vacante.Estatus = EstatusVacante.EnRevision;
            vacante.FechaPublicacion = DateTime.Now;

            _context.Vacantes.Add(vacante);
            await _context.SaveChangesAsync();

            await Notificador.AvisarAdministradoresAsync(
                _context,
                "Vacante por revisar",
                $"{empresa!.NombreComercial} envió la vacante «{vacante.Titulo}».",
                $"/Admin/Vacantes/Detalles/{vacante.Id}",
                "bi-file-earmark-text");

            TempData["Exito"] = "Vacante enviada. El Centro la revisará antes de publicarla.";
            TempData["BorradorEnviado"] = "vacante-nueva";
            return RedirectToAction(nameof(MisVacantes));
        }

        // GET: /Vacantes/Editar/5
        [Authorize(Roles = Roles.Empresa)]
        public async Task<IActionResult> Editar(int? id)
        {
            var vacante = await ObtenerVacantePropiaAsync(id);

            if (vacante == null)
            {
                return NotFound();
            }

            await CargarCategoriasAsync(vacante.CategoriaId);
            return View(vacante);
        }

        // POST: /Vacantes/Editar/5
        [HttpPost]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id,
            [Bind("Id,CategoriaId,Titulo,Descripcion,Requisitos,Prestaciones,SalarioMinimo,SalarioMaximo,TipoPuesto,HabilidadesSolicitadas,Jornada,Modalidad,Ubicacion,Plazas,FechaCierre")] Vacante datos,
            List<Horario>? horarios = null)
        {
            if (id != datos.Id)
            {
                return NotFound();
            }

            var vacante = await ObtenerVacantePropiaAsync(id);

            if (vacante == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                datos.Horario = EnumHelper.Combinar(horarios);
                datos.Estatus = vacante.Estatus;
                await CargarCategoriasAsync(datos.CategoriaId);
                return View(datos);
            }

            vacante.CategoriaId = datos.CategoriaId;
            vacante.Titulo = datos.Titulo;
            vacante.Descripcion = datos.Descripcion;
            vacante.Requisitos = datos.Requisitos;
            vacante.Prestaciones = datos.Prestaciones;
            vacante.SalarioMinimo = datos.SalarioMinimo;
            vacante.SalarioMaximo = datos.SalarioMaximo;
            vacante.TipoPuesto = datos.TipoPuesto;
            vacante.HabilidadesSolicitadas = datos.HabilidadesSolicitadas;
            vacante.Horario = EnumHelper.Combinar(horarios);
            vacante.Jornada = datos.Jornada;
            vacante.Modalidad = datos.Modalidad;
            vacante.Ubicacion = datos.Ubicacion;
            vacante.Plazas = datos.Plazas;
            vacante.FechaCierre = datos.FechaCierre;

            // Un cambio en una vacante activa vuelve a pasar por revisión
            var vuelveARevision = vacante.Estatus != EstatusVacante.Cerrada;

            if (vuelveARevision)
            {
                vacante.Estatus = EstatusVacante.EnRevision;
                vacante.MotivoRechazo = null;
            }

            await _context.SaveChangesAsync();

            if (vuelveARevision)
            {
                await Notificador.AvisarAdministradoresAsync(
                    _context,
                    "Vacante modificada por revisar",
                    $"Se hicieron cambios a «{vacante.Titulo}» y vuelve a revisión.",
                    $"/Admin/Vacantes/Detalles/{vacante.Id}",
                    "bi-file-earmark-text");
            }

            TempData["Exito"] = "Cambios guardados. La vacante vuelve a revisión del Centro.";
            TempData["BorradorEnviado"] = $"vacante-{vacante.Id}";
            return RedirectToAction(nameof(MisVacantes));
        }

        // POST: /Vacantes/Cerrar/5
        [HttpPost]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cerrar(int id)
        {
            var vacante = await ObtenerVacantePropiaAsync(id);

            if (vacante == null)
            {
                return NotFound();
            }

            // BTP-RN-09: solo se pausa una vacante publicada
            if (vacante.Estatus != EstatusVacante.Publicada)
            {
                TempData["Error"] = "Solo puedes pausar una vacante publicada.";
                return RedirectToAction(nameof(MisVacantes));
            }

            vacante.Estatus = EstatusVacante.Cerrada;
            await _context.SaveChangesAsync();

            TempData["Exito"] = $"La vacante «{vacante.Titulo}» quedó en pausa: ya no se ve en el listado, pero conservas sus postulaciones.";
            return RedirectToAction(nameof(MisVacantes));
        }

        // POST: /Vacantes/Reabrir/5
        [HttpPost]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reabrir(int id)
        {
            var vacante = await ObtenerVacantePropiaAsync(id);

            if (vacante == null)
            {
                return NotFound();
            }

            // BTP-RN-09: al reanudar vuelve a publicarse (el Centro ya la había aprobado).
            // Si la empresa ya no está aprobada, regresa a revisión.
            var empresaAprobada = vacante.Empresa?.Estatus == EstatusEmpresa.Aprobada;
            vacante.Estatus = empresaAprobada ? EstatusVacante.Publicada : EstatusVacante.EnRevision;

            if (vacante.FechaCierre.HasValue && vacante.FechaCierre.Value.Date < DateTime.Today)
            {
                vacante.FechaCierre = DateTime.Today.AddDays(30);
            }

            await _context.SaveChangesAsync();

            TempData["Exito"] = empresaAprobada
                ? $"La vacante «{vacante.Titulo}» se reanudó y ya se ve en el listado."
                : "La vacante se reanudó y quedó en revisión del Centro.";
            return RedirectToAction(nameof(MisVacantes));
        }

        // GET: /Vacantes/Eliminar/5
        [Authorize(Roles = Roles.Empresa)]
        public async Task<IActionResult> Eliminar(int? id)
        {
            var vacante = await ObtenerVacantePropiaAsync(id);

            if (vacante == null)
            {
                return NotFound();
            }

            ViewBag.TotalPostulaciones = await _context.Postulaciones.CountAsync(p => p.VacanteId == vacante.Id);
            return View(vacante);
        }

        // POST: /Vacantes/Eliminar/5
        [HttpPost, ActionName("Eliminar")]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarConfirmado(int id)
        {
            var vacante = await ObtenerVacantePropiaAsync(id);

            if (vacante == null)
            {
                return NotFound();
            }

            // Sus postulaciones y entrevistas se borran con ella: primero se encola el borrado en COP
            await ColaCop.EncolarBorradoDeVacanteAsync(_context, vacante.Id);

            _context.Vacantes.Remove(vacante);
            await _context.SaveChangesAsync();

            TempData["Exito"] = "Vacante eliminada.";
            return RedirectToAction(nameof(MisVacantes));
        }

        // ----- Métodos de apoyo -----

        private async Task<Empresa?> ObtenerEmpresaActualAsync()
        {
            var usuarioId = _userManager.GetUserId(User);
            return await _context.Empresas.FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);
        }

        private async Task<Vacante?> ObtenerVacantePropiaAsync(int? id)
        {
            if (id == null)
            {
                return null;
            }

            var usuarioId = _userManager.GetUserId(User);

            return await _context.Vacantes
                .Include(v => v.Empresa)
                .Include(v => v.Categoria)
                .FirstOrDefaultAsync(v => v.Id == id && v.Empresa!.UsuarioId == usuarioId);
        }

        private IActionResult? ValidarEmpresaPuedePublicar(Empresa? empresa)
        {
            if (empresa == null)
            {
                TempData["Aviso"] = "Primero registra los datos de tu empresa.";
                return RedirectToAction("Perfil", "Empresas");
            }

            if (empresa.Estatus != EstatusEmpresa.Aprobada)
            {
                TempData["Aviso"] = "Podrás publicar vacantes cuando el Centro valide tu empresa.";
                return RedirectToAction(nameof(MisVacantes));
            }

            return null;
        }

        // BTP-RN-17: solo talleres activos (y el que ya tenía la vacante, aunque se haya desactivado)
        private async Task CargarCategoriasAsync(int? seleccionada = null)
        {
            ViewData["CategoriaId"] = new SelectList(
                await _context.Categorias
                    .Where(c => !c.Inactivo || c.Id == seleccionada)
                    .OrderBy(c => c.Nombre)
                    .ToListAsync(),
                "Id",
                "Nombre",
                seleccionada);
        }
    }
}
