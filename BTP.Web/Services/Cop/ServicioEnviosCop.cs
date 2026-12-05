namespace BTP.Web.Services
{
    // Servicio en segundo plano: cada minuto (o en cuanto llega un envío nuevo) manda a COP
    // lo que está en la cola EnviosCopPendientes. COP en Render gratis tarda hasta un minuto en despertar;
    // por eso nadie espera su respuesta: la empresa y el candidato solo guardan en la cola.
    public class ServicioEnviosCop : BackgroundService
    {
        private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory _fabricaAlcances;
        private readonly ILogger<ServicioEnviosCop> _logger;

        public ServicioEnviosCop(IServiceScopeFactory fabricaAlcances, ILogger<ServicioEnviosCop> logger)
        {
            _fabricaAlcances = fabricaAlcances;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken cancelacion)
        {
            while (!cancelacion.IsCancellationRequested)
            {
                try
                {
                    using var alcance = _fabricaAlcances.CreateScope();
                    var procesador = alcance.ServiceProvider.GetRequiredService<ProcesadorEnviosCop>();

                    await procesador.ProcesarPendientesAsync(cancelacion);
                }
                catch (OperationCanceledException) when (cancelacion.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // Un error aquí no debe detener la app: se vuelve a intentar en la siguiente ronda
                    _logger.LogError(ex, "Error al procesar los envíos a COP");
                }

                try
                {
                    // Espera un minuto, o menos si alguien encoló un envío nuevo
                    await SenalEnviosCop.EsperarAsync(Intervalo, cancelacion);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
