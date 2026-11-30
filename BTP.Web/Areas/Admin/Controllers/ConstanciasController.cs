using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Areas.Admin.Controllers
{
    // BTP-RN-18: el Centro verifica o rechaza las constancias que suben los participantes
    [Area("Admin")]
    [Authorize(Roles = Roles.Administrador)]
    public class ConstanciasController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IServicioCorreo _correo;

        public ConstanciasController(ApplicationDbContext context, IServicioCorreo correo)
        {
            _context = context;
            _correo = correo;
        }

        // GET: /Admin/Constancias?estatus=Pendiente
        // Por defecto muestra las pendientes
        public async Task<IActionResult> Index(EstatusConstancia? estatus = EstatusConstancia.Pendiente, bool todas = false)
        {
            var consulta = _context.Constancias
                .Include(c => c.Candidato)
                .Include(c => c.Categoria)
                .AsNoTracking();

            if (!todas && estatus.HasValue)
            {
                consulta = consulta.Where(c => c.Estatus == estatus);
            }

            ViewBag.Estatus = todas ? null : estatus;
            ViewBag.Pendientes = await _context.Constancias.CountAsync(c => c.Estatus == EstatusConstancia.Pendiente);

            var constancias = await consulta
                .OrderBy(c => c.Estatus)
                .ThenBy(c => c.FechaSubida)
                .ToListAsync();

            return View(constancias);
        }

        // POST: /Admin/Constancias/Verificar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Verificar(int id)
        {
            var constancia = await BuscarAsync(id);

            if (constancia == null)
            {
                return NotFound();
            }

            constancia.Estatus = EstatusConstancia.Verificada;
            constancia.MotivoRechazo = null;
            constancia.FechaRevision = DateTime.Now;
            await _context.SaveChangesAsync();

            await Notificador.AvisarAsync(
                _context,
                constancia.Candidato?.UsuarioId,
                "Constancia verificada",
                $"El Centro verificó tu constancia de {constancia.Categoria?.Nombre ?? "taller"}.",
                "/Candidatos/Documentos",
                "bi-patch-check");

            await AvisarAsync(constancia, PlantillasCorreo.ConstanciaVerificada(
                constancia.Candidato!.NombreCompleto,
                constancia.Categoria?.Nombre ?? "del Centro",
                UrlDocumentos()), "Tu constancia fue verificada por el Centro");

            TempData["Exito"] = $"Constancia de {constancia.Candidato.NombreCompleto} verificada. Se le avisó por correo.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Constancias/Rechazar
        // El motivo es obligatorio para que el participante sepa qué corregir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rechazar(RechazoViewModel modelo)
        {
            var constancia = await BuscarAsync(modelo.Id);

            if (constancia == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(modelo.Motivo))
            {
                TempData["Error"] = "Escribe el motivo del rechazo para que el participante sepa qué corregir.";
                return RedirectToAction(nameof(Index));
            }

            constancia.Estatus = EstatusConstancia.Rechazada;
            constancia.MotivoRechazo = modelo.Motivo.Trim();
            constancia.FechaRevision = DateTime.Now;
            await _context.SaveChangesAsync();

            await Notificador.AvisarAsync(
                _context,
                constancia.Candidato?.UsuarioId,
                "Revisa tu constancia",
                $"{constancia.Categoria?.Nombre ?? "Constancia"}. Motivo: {constancia.MotivoRechazo}",
                "/Candidatos/Documentos",
                "bi-exclamation-circle");

            await AvisarAsync(constancia, PlantillasCorreo.ConstanciaRechazada(
                constancia.Candidato!.NombreCompleto,
                constancia.Categoria?.Nombre ?? "del Centro",
                constancia.MotivoRechazo,
                UrlDocumentos()), "Revisa tu constancia en BTP");

            TempData["Exito"] = $"Constancia de {constancia.Candidato.NombreCompleto} rechazada. Se le avisó por correo.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<Constancia?> BuscarAsync(int id)
        {
            return await _context.Constancias
                .Include(c => c.Candidato)
                    .ThenInclude(c => c!.Usuario)
                .Include(c => c.Categoria)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        private async Task AvisarAsync(Constancia constancia, string html, string asunto)
        {
            var correo = constancia.Candidato?.Usuario?.Email;

            if (!string.IsNullOrEmpty(correo))
            {
                await _correo.EnviarAsync(correo, asunto, html);
            }
        }

        private string UrlDocumentos() =>
            Url.Action("Documentos", "Candidatos", new { area = "" }, Request?.Scheme ?? "https") ?? "/Candidatos/Documentos";
    }
}
