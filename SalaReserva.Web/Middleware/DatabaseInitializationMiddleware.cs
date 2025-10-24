using salasReservas.Infrastructure.Services;

namespace SalaReserva.Web.Middleware
{
    public class DatabaseInitializationMiddleware
    {
        private readonly RequestDelegate _next;
        private static bool _isInitialized = false;
        private static readonly object _lock = new object();

        public DatabaseInitializationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, DatabaseInitializationService dbInitializer)
        {
            if (!_isInitialized)
            {
                lock (_lock)
                {
                    if (!_isInitialized)
                    {
                        try
                        {
                            dbInitializer.InitializeAsync().Wait();
                            _isInitialized = true;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Error al iniciar la base de datos: {ex.Message}");
                        }
                    }
                }
            }

            await _next(context);
        }
    }
}
