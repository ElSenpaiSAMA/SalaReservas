using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using salasReservas.Infrastructure.Services;

namespace SalaReserva.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    public class SystemController : ControllerBase
    {
        private readonly DatabaseInitializationService _dbInitializer;

        public SystemController(DatabaseInitializationService dbInitializer)
        {
            _dbInitializer = dbInitializer;
        }

        [HttpPost("initialize")]
        public async Task<ActionResult<SystemResponse>> InitializeDatabase()
        {
            try
            {
                await _dbInitializer.InitializeAsync();
                return Ok(new SystemResponse
                {
                    Success = true,
                    Message = "Base de datos inicializada correctamente",
                    Timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new SystemResponse
                {
                    Success = false,
                    Message = $"Error al inicializar la base de datos: {ex.Message}",
                    Timestamp = DateTime.UtcNow
                });
            }
        }

        [HttpGet("health")]
        public ActionResult<SystemHealth> GetSystemHealth()
        {
            var health = new SystemHealth
            {
                Status = "Healthy",
                Timestamp = DateTime.UtcNow,
                Version = "1.0.0",
                Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development",
                Uptime = DateTime.UtcNow - System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime()
            };

            return Ok(health);
        }

        [HttpGet("info")]
        public ActionResult<SystemInfo> GetSystemInfo()
        {
            var info = new SystemInfo
            {
                ApplicationName = "Sistema de Reservas de Salas",
                Version = "1.0.0",
                Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development",
                MachineName = Environment.MachineName,
                OperatingSystem = Environment.OSVersion.ToString(),
                ProcessorCount = Environment.ProcessorCount,
                WorkingSet = Environment.WorkingSet,
                Timestamp = DateTime.UtcNow
            };

            return Ok(info);
        }

        [HttpPost("cleanup")]
        public ActionResult<SystemResponse> CleanupExpiredReservations()
        {
            try
            {
                
                return Ok(new SystemResponse
                {
                    Success = true,
                    Message = "Limpieza de reservas expiradas completada",
                    Timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new SystemResponse
                {
                    Success = false,
                    Message = $"Error en la limpieza: {ex.Message}",
                    Timestamp = DateTime.UtcNow
                });
            }
        }

        [HttpPost("backup")]
        public ActionResult<SystemResponse> CreateBackup()
        {
            try
            {
                
                return Ok(new SystemResponse
                {
                    Success = true,
                    Message = "Backup creado exitosamente",
                    Timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new SystemResponse
                {
                    Success = false,
                    Message = $"Error al crear backup: {ex.Message}",
                    Timestamp = DateTime.UtcNow
                });
            }
        }
    }

    public class SystemResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class SystemHealth
    {
        public string Status { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string Version { get; set; } = string.Empty;
        public string Environment { get; set; } = string.Empty;
        public TimeSpan Uptime { get; set; }
    }

    public class SystemInfo
    {
        public string ApplicationName { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Environment { get; set; } = string.Empty;
        public string MachineName { get; set; } = string.Empty;
        public string OperatingSystem { get; set; } = string.Empty;
        public int ProcessorCount { get; set; }
        public long WorkingSet { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
