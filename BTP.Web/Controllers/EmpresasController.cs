using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Controllers
{
    // Módulo de empresas: directorio público y perfil de la empresa
    public class EmpresasController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EmpresasController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Empresas  (directorio de empresas validadas)
        public async Task<IActionResult> Index()
        {
            var hoy = DateTime.Today;

            var empresas = await _context.Empresas
                .Include(e => e.Vacantes)
                .Where(e => e.Estatus == EstatusEmpresa.Aprobada)
                .OrderBy(e => e.NombreComercial)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Hoy = hoy;
            return View(empresas);
        }

        // GET: /Empresas/Detalles/5
        public async Task<IActionResult> Detalles(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var empresa = await _context.Empresas
                .Include(e => e.Vacantes)
                    .ThenInclude(v => v.Categoria)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id && e.Estatus == EstatusEmpresa.Aprobada);

            if (empresa == null)
            {
                return NotFound();
            }

            return View(empresa);
        }

        // GET: /Empresas/Perfil  (alta o edición de los datos de la empresa)
        [Authorize(Roles = Roles.Empresa)]
        public async Task<IActionResult> Perfil()
        {
            var usuarioId = _userManager.GetUserId(User)!;
            var empresa = await _context.Empresas.FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);

            if (empresa == null)
            {
                var usuario = await _userManager.GetUserAsync(User);
                empresa = new Empresa
                {
                    CorreoContacto = usuario?.Email ?? string.Empty
                };
            }

            return View(empresa);
        }

        // POST: /Empresas/Perfil
        [HttpPost]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Perfil(
            [Bind("NombreComercial,RazonSocial,Rfc,Giro,PersonaContacto,Telefono,CorreoContacto,Direccion,Descripcion,SitioWeb")] Empresa datos)
        {
            var usuarioId = _userManager.GetUserId(User)!;
            var empresa = await _context.Empresas.FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);

            datos.Rfc = string.IsNullOrWhiteSpace(datos.Rfc) ? null : datos.Rfc.Trim().ToUpperInvariant();

            // El teléfono se guarda solo con dígitos (la máscara 666-666-6666 es solo visual)
            if (ModelState.IsValid)
            {
                datos.Telefono = Comodines.SoloDigitos(datos.Telefono);
            }

            if (!ModelState.IsValid)
            {
                datos.Id = empresa?.Id ?? 0;
                datos.Estatus = empresa?.Estatus ?? EstatusEmpresa.Pendiente;
                datos.MotivoRechazo = empresa?.MotivoRechazo;
                return View(datos);
            }

            // Para avisar al Centro cuando la empresa queda pendiente de validar
            var quedaPendiente = empresa == null;

            if (empresa == null)
            {
                datos.UsuarioId = usuarioId;
                datos.Estatus = EstatusEmpresa.Pendiente;
                datos.FechaRegistro = DateTime.Now;
                _context.Empresas.Add(datos);

                TempData["Exito"] = "Datos registrados. El Centro validará tu empresa para que puedas publicar vacantes.";
            }
            else
            {
                empresa.NombreComercial = datos.NombreComercial;
                empresa.RazonSocial = datos.RazonSocial;
                empresa.Rfc = datos.Rfc;
                empresa.Giro = datos.Giro;
                empresa.PersonaContacto = datos.PersonaContacto.Trim();
                empresa.Telefono = datos.Telefono;
                empresa.CorreoContacto = datos.CorreoContacto;
                empresa.Direccion = datos.Direccion;
                empresa.Descripcion = datos.Descripcion;
                empresa.SitioWeb = datos.SitioWeb;

                // Si fue rechazada, al corregir sus datos vuelve a revisión
                if (empresa.Estatus == EstatusEmpresa.Rechazada)
                {
                    quedaPendiente = true;
                    empresa.Estatus = EstatusEmpresa.Pendiente;
                    empresa.MotivoRechazo = null;
                    TempData["Exito"] = "Datos actualizados y enviados de nuevo a validación.";
                }
                else
                {
                    TempData["Exito"] = "Datos de la empresa actualizados.";
                }
            }

            await _context.SaveChangesAsync();

            if (quedaPendiente)
            {
                var pendiente = empresa ?? datos;

                await Notificador.AvisarAdministradoresAsync(
                    _context,
                    "Empresa por validar",
                    $"«{pendiente.NombreComercial}» envió sus datos para validación.",
                    $"/Admin/Empresas/Detalles/{pendiente.Id}",
                    "bi-building");
            }

            TempData["BorradorEnviado"] = "perfil-empresa";
            return RedirectToAction("MisVacantes", "Vacantes");
        }
    }
}
