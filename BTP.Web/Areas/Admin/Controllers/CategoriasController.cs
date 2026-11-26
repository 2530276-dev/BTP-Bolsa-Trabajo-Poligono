using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Areas.Admin.Controllers
{
    // CRUD de categorías (generado con Scaffolding y adaptado)
    [Area("Admin")]
    [Authorize(Roles = Roles.Administrador)]
    public class CategoriasController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriasController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Categorias
        public async Task<IActionResult> Index()
        {
            var categorias = await _context.Categorias
                .Include(c => c.Vacantes)
                .OrderBy(c => c.Nombre)
                .AsNoTracking()
                .ToListAsync();

            return View(categorias);
        }

        // GET: /Admin/Categorias/Crear
        public IActionResult Crear()
        {
            return View(new Categoria());
        }

        // POST: /Admin/Categorias/Crear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear([Bind("Nombre,Descripcion,Icono")] Categoria categoria)
        {
            if (await _context.Categorias.AnyAsync(c => c.Nombre == categoria.Nombre))
            {
                ModelState.AddModelError(nameof(Categoria.Nombre), "Ya existe una categoría con ese nombre.");
            }

            if (!ModelState.IsValid)
            {
                return View(categoria);
            }

            _context.Categorias.Add(categoria);
            await _context.SaveChangesAsync();

            TempData["Exito"] = "Categoría creada.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Categorias/Editar/5
        public async Task<IActionResult> Editar(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var categoria = await _context.Categorias.FindAsync(id);

            if (categoria == null)
            {
                return NotFound();
            }

            return View(categoria);
        }

        // POST: /Admin/Categorias/Editar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id, [Bind("Id,Nombre,Descripcion,Icono")] Categoria datos)
        {
            if (id != datos.Id)
            {
                return NotFound();
            }

            if (await _context.Categorias.AnyAsync(c => c.Nombre == datos.Nombre && c.Id != id))
            {
                ModelState.AddModelError(nameof(Categoria.Nombre), "Ya existe una categoría con ese nombre.");
            }

            if (!ModelState.IsValid)
            {
                return View(datos);
            }

            var categoria = await _context.Categorias.FindAsync(id);

            if (categoria == null)
            {
                return NotFound();
            }

            categoria.Nombre = datos.Nombre;
            categoria.Descripcion = datos.Descripcion;
            categoria.Icono = datos.Icono;

            await _context.SaveChangesAsync();

            TempData["Exito"] = "Categoría actualizada.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Categorias/Eliminar/5
        public async Task<IActionResult> Eliminar(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var categoria = await _context.Categorias
                .Include(c => c.Vacantes)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (categoria == null)
            {
                return NotFound();
            }

            return View(categoria);
        }

        // POST: /Admin/Categorias/Eliminar/5
        [HttpPost, ActionName("Eliminar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarConfirmado(int id)
        {
            var categoria = await _context.Categorias.FindAsync(id);

            if (categoria == null)
            {
                return RedirectToAction(nameof(Index));
            }

            // No se borra si tiene vacantes (relación con Restrict)
            if (await _context.Vacantes.AnyAsync(v => v.CategoriaId == id))
            {
                TempData["Error"] = "No se puede eliminar: hay vacantes en esta categoría.";
                return RedirectToAction(nameof(Index));
            }

            _context.Categorias.Remove(categoria);
            await _context.SaveChangesAsync();

            TempData["Exito"] = "Categoría eliminada.";
            return RedirectToAction(nameof(Index));
        }
    }
}
