using BTP.Web.Data;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BTP.Web.ViewComponents
{
    // Campanita de notificaciones del encabezado (solo con sesión iniciada)
    public class CampanitaViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CampanitaViewComponent(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var usuarioId = _userManager.GetUserId(UserClaimsPrincipal);

            if (string.IsNullOrEmpty(usuarioId))
            {
                return Content(string.Empty);
            }

            var modelo = new CampanitaViewModel
            {
                NoLeidas = await Notificador.ContarNoLeidasAsync(_context, usuarioId),
                Recientes = await Notificador.RecientesAsync(_context, usuarioId)
            };

            return View(modelo);
        }
    }
}
