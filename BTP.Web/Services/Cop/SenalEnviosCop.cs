namespace BTP.Web.Services
{
    // Aviso entre la cola y el servicio en segundo plano: "hay algo nuevo, revisa ya"
    // en vez de esperar al siguiente minuto. Si nadie lo escucha, no pasa nada.
    public static class SenalEnviosCop
    {
        private static readonly SemaphoreSlim Senal = new(0, 1);

        public static void Avisar()
        {
            try
            {
                if (Senal.CurrentCount == 0)
                {
                    Senal.Release();
                }
            }
            catch (SemaphoreFullException)
            {
                // Ya había un aviso esperando: basta con uno
            }
        }

        // Espera un aviso o hasta que pase el tiempo indicado
        public static Task<bool> EsperarAsync(TimeSpan tiempo, CancellationToken cancelacion)
        {
            return Senal.WaitAsync(tiempo, cancelacion);
        }
    }
}
