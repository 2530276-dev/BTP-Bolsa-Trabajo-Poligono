using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Services
{
    // Dónde se guardan los archivos privados (CV, constancias y fotos de portafolio).
    //  - "Disco" (predeterminado): en la carpeta privada, fuera de wwwroot. Para la computadora o un servidor con disco permanente.
    //  - "BaseDatos": dentro de la base de datos. Para Render, cuyo disco se borra cada vez que se reinicia.
    // Se elige con "Archivos:Almacen" en appsettings.json o con la variable de entorno Archivos__Almacen.
    public interface IAlmacenArchivos
    {
        // Guarda el archivo y regresa el nombre con el que se guardó
        Task<string> GuardarAsync(string carpeta, byte[] contenido, string extension);

        // Regresa el contenido, o null si no existe
        Task<byte[]?> LeerAsync(string carpeta, string nombre);

        Task BorrarAsync(string carpeta, string nombre);
    }

    public static class AlmacenArchivos
    {
        public const string Cv = "cv";
        public const string Constancias = "constancias";
        public const string Portafolio = "portafolio";

        public static bool UsaBaseDatos(IConfiguration configuracion)
        {
            return string.Equals(configuracion["Archivos:Almacen"], "BaseDatos", StringComparison.OrdinalIgnoreCase);
        }

        public static IAlmacenArchivos Crear(IConfiguration configuracion, ApplicationDbContext contexto, string contentRootPath)
        {
            if (UsaBaseDatos(configuracion))
            {
                return new AlmacenBaseDatos(contexto);
            }

            return new AlmacenDisco(RutasPrivadas.Carpeta(configuracion, contentRootPath));
        }

        // Nombre nuevo y único; nunca se usa el nombre que trae el archivo subido
        public static string NombreNuevo(string extension)
        {
            return $"{Guid.NewGuid():N}{extension}";
        }

        public static async Task<byte[]> LeerSubidaAsync(IFormFile archivo)
        {
            using var memoria = new MemoryStream();
            await archivo.CopyToAsync(memoria);
            return memoria.ToArray();
        }
    }

    // Archivos en la carpeta privada del servidor
    public class AlmacenDisco : IAlmacenArchivos
    {
        private readonly string _carpetaPrivada;

        public AlmacenDisco(string carpetaPrivada)
        {
            _carpetaPrivada = carpetaPrivada;
        }

        public async Task<string> GuardarAsync(string carpeta, byte[] contenido, string extension)
        {
            var destino = Path.Combine(_carpetaPrivada, carpeta);
            Directory.CreateDirectory(destino);

            var nombre = AlmacenArchivos.NombreNuevo(extension);
            await File.WriteAllBytesAsync(Path.Combine(destino, nombre), contenido);

            return nombre;
        }

        public async Task<byte[]?> LeerAsync(string carpeta, string nombre)
        {
            var ruta = Ruta(carpeta, nombre);
            return File.Exists(ruta) ? await File.ReadAllBytesAsync(ruta) : null;
        }

        public Task BorrarAsync(string carpeta, string nombre)
        {
            var ruta = Ruta(carpeta, nombre);

            if (File.Exists(ruta))
            {
                File.Delete(ruta);
            }

            return Task.CompletedTask;
        }

        // Path.GetFileName evita que un nombre como "../../algo" salga de la carpeta privada
        private string Ruta(string carpeta, string nombre)
        {
            return Path.Combine(_carpetaPrivada, carpeta, Path.GetFileName(nombre));
        }
    }

    // Archivos dentro de la base de datos (tabla ArchivosGuardados)
    public class AlmacenBaseDatos : IAlmacenArchivos
    {
        private readonly ApplicationDbContext _contexto;

        public AlmacenBaseDatos(ApplicationDbContext contexto)
        {
            _contexto = contexto;
        }

        public async Task<string> GuardarAsync(string carpeta, byte[] contenido, string extension)
        {
            var nombre = AlmacenArchivos.NombreNuevo(extension);

            _contexto.ArchivosGuardados.Add(new ArchivoGuardado
            {
                Carpeta = carpeta,
                Nombre = nombre,
                Contenido = contenido,
                FechaSubida = DateTime.Now
            });

            await _contexto.SaveChangesAsync();
            return nombre;
        }

        public async Task<byte[]?> LeerAsync(string carpeta, string nombre)
        {
            var limpio = Path.GetFileName(nombre);

            return await _contexto.ArchivosGuardados
                .Where(a => a.Carpeta == carpeta && a.Nombre == limpio)
                .Select(a => a.Contenido)
                .FirstOrDefaultAsync();
        }

        public async Task BorrarAsync(string carpeta, string nombre)
        {
            var limpio = Path.GetFileName(nombre);
            var archivo = await _contexto.ArchivosGuardados
                .FirstOrDefaultAsync(a => a.Carpeta == carpeta && a.Nombre == limpio);

            if (archivo != null)
            {
                _contexto.ArchivosGuardados.Remove(archivo);
                await _contexto.SaveChangesAsync();
            }
        }
    }
}
