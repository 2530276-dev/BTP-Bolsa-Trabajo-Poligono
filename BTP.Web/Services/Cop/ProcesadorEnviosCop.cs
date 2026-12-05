using BTP.Web.Data;
using BTP.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Services
{
    // Manda a COP los envíos de la cola que ya tocan.
    // Si COP falla, el envío se queda y se reintenta con espera creciente (1, 2, 4, 8... minutos, hasta 60)
    // durante 24 horas como máximo. Lo llama ServicioEnviosCop cada minuto.
    public class ProcesadorEnviosCop
    {
        public const int HorasMaximasDeReintento = 24;
        public const int MinutosMaximosDeEspera = 60;
        public const int EnviosPorRonda = 20;

        private readonly ApplicationDbContext _contexto;
        private readonly ClienteCop _cliente;
        private readonly ILogger<ProcesadorEnviosCop> _logger;

        public ProcesadorEnviosCop(ApplicationDbContext contexto, ClienteCop cliente, ILogger<ProcesadorEnviosCop> logger)
        {
            _contexto = contexto;
            _cliente = cliente;
            _logger = logger;
        }

        // Procesa los envíos que ya tocan. Devuelve cuántos se mandaron bien.
        public async Task<int> ProcesarPendientesAsync(CancellationToken cancelacion = default)
        {
            if (!_cliente.EstaConfigurado)
            {
                // Sin URL o sin clave no se intenta nada; los envíos esperan en la cola
                return 0;
            }

            var ahora = DateTime.UtcNow;

            var envios = await _contexto.EnviosCopPendientes
                .Where(e => !e.Abandonado && e.ProximoIntentoUtc <= ahora)
                .OrderBy(e => e.Id)
                .Take(EnviosPorRonda)
                .ToListAsync(cancelacion);

            var enviados = 0;

            foreach (var envio in envios)
            {
                var resultado = await EnviarAsync(envio, cancelacion);

                if (resultado.Exito)
                {
                    _contexto.EnviosCopPendientes.Remove(envio);
                    enviados++;
                }
                else
                {
                    RegistrarFallo(envio, resultado.Error, DateTime.UtcNow);

                    _logger.LogWarning(
                        "Envío a COP pendiente (entrevista {EntrevistaId}, intento {Intento}): {Error}",
                        envio.EntrevistaId, envio.Intentos, resultado.Error);
                }

                try
                {
                    await _contexto.SaveChangesAsync(cancelacion);
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Mientras se enviaba, alguien encoló un cambio más nuevo para la misma entrevista
                    // (y reemplazó esta fila). Se suelta esta fila; la nueva se manda en la siguiente ronda.
                    _contexto.Entry(envio).State = EntityState.Detached;
                }
            }

            return enviados;
        }

        // Anota el fallo y calcula el próximo intento con espera creciente
        public static void RegistrarFallo(EnvioCopPendiente envio, string? error, DateTime ahoraUtc)
        {
            envio.Intentos++;
            envio.UltimoIntentoUtc = ahoraUtc;
            envio.UltimoError = Recortar(error);

            var minutos = Math.Min(MinutosMaximosDeEspera, (int)Math.Pow(2, Math.Min(envio.Intentos - 1, 10)));
            envio.ProximoIntentoUtc = ahoraUtc.AddMinutes(minutos);

            if (envio.ProximoIntentoUtc > envio.LimiteUtc)
            {
                // Pasaron las 24 horas: se deja de intentar solo
                envio.Abandonado = true;
            }
        }

        // Para el botón "Reintentar ahora": todos los envíos vuelven a intentarse ya, con 24 horas nuevas
        public static async Task<int> ReprogramarTodosAsync(ApplicationDbContext contexto)
        {
            var ahora = DateTime.UtcNow;
            var envios = await contexto.EnviosCopPendientes.ToListAsync();

            foreach (var envio in envios)
            {
                envio.Abandonado = false;
                envio.ProximoIntentoUtc = ahora;
                envio.LimiteUtc = ahora.AddHours(HorasMaximasDeReintento);
            }

            await contexto.SaveChangesAsync();
            SenalEnviosCop.Avisar();

            return envios.Count;
        }

        private async Task<ResultadoCop> EnviarAsync(EnvioCopPendiente envio, CancellationToken cancelacion)
        {
            try
            {
                if (envio.Operacion == OperacionCop.Borrar)
                {
                    return await _cliente.BorrarAsync(envio.EntrevistaId, cancelacion);
                }

                var entrevista = await _contexto.Entrevistas
                    .Include(e => e.Postulacion)
                        .ThenInclude(p => p!.Vacante)
                            .ThenInclude(v => v!.Empresa)
                    .Include(e => e.Postulacion)
                        .ThenInclude(p => p!.Candidato)
                            .ThenInclude(c => c!.Usuario)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.Id == envio.EntrevistaId, cancelacion);

                // Si ya no existe, o el candidato quitó el permiso mientras esperaba, se borra de COP
                if (entrevista == null || entrevista.Postulacion?.Candidato?.MostrarEntrevistasEnCop != true)
                {
                    return await _cliente.BorrarAsync(envio.EntrevistaId, cancelacion);
                }

                var datos = DatosEntrevistaCop.Desde(entrevista, _cliente.UrlPublicaBtp);
                return await _cliente.GuardarAsync(envio.EntrevistaId, datos, cancelacion);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error al preparar el envío a COP de la entrevista {EntrevistaId}", envio.EntrevistaId);
                return ResultadoCop.Fallo("Error interno de BTP al preparar el envío.");
            }
        }

        private static string? Recortar(string? texto)
        {
            return texto != null && texto.Length > 300 ? texto[..300] : texto;
        }
    }
}
