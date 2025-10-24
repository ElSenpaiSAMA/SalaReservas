using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using salasReservas.Domain.Entities;
using salasReservas.Infrastructure;

namespace salasReservas.Infrastructure.Services;
public class DatabaseInitializationService
{
    private readonly AppDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly ILogger<DatabaseInitializationService> _logger;

    public DatabaseInitializationService(
        AppDbContext context,
        UserManager<User> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        ILogger<DatabaseInitializationService> logger)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
    }


    public async Task InitializeAsync()
    {
        try
        {
            _logger.LogInformation(" Iniciando inicialización de la base de datos...");

            await _context.Database.EnsureCreatedAsync();
            _logger.LogInformation(" Base de datos verificada/creada");

            await CreateRolesAsync();
            
            await CreateAdminUserAsync();
            
            await CreateSampleRoomsAsync();
            
            await CreateSampleReservationsAsync();

            _logger.LogInformation("Base de datos inicializada correctamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, " Error al inicializar la base de datos");
            throw;
        }
    }

    private async Task CreateRolesAsync()
    {
        var roles = new[] { "Admin", "User" };
        
        foreach (var roleName in roles)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                var role = new IdentityRole<Guid>(roleName);
                await _roleManager.CreateAsync(role);
                _logger.LogInformation(" Rol '{RoleName}' creado", roleName);
            }
            else
            {
                _logger.LogInformation(" Rol '{RoleName}' ya existe", roleName);
            }
        }
    }

    private async Task CreateAdminUserAsync()
    {
        var adminEmail = "admin@salasreservas.com";
        var adminUser = await _userManager.FindByEmailAsync(adminEmail);
        
        if (adminUser == null)
        {
            adminUser = new User
            {
                UserName = adminEmail,
                Email = adminEmail,
                FirstName = "Administrador",
                LastName = "Sistema",
                EmailConfirmed = true,
                PhoneNumberConfirmed = false,
                TwoFactorEnabled = false,
                LockoutEnabled = true,
                AccessFailedCount = 0,
                IsActive = true
            };
            
            var result = await _userManager.CreateAsync(adminUser, "Admin123!");
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(adminUser, "Admin");
                _logger.LogInformation("Usuario administrador creado: {Email}", adminEmail);
            }
            else
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogError(" Error al crear usuario administrador: {Errors}", errors);
            }
        }
        else
        {
            _logger.LogInformation(" Usuario administrador ya existe: {Email}", adminEmail);
        }
    }

    private async Task CreateSampleRoomsAsync()
    {
        if (!await _context.Rooms.AnyAsync())
        {
            var rooms = new List<Room>
            {
                new Room 
                { 
                    Id = Guid.NewGuid(), 
                    Name = "Sala de Reuniones A", 
                    Capacity = 10, 
                    Location = "Planta 1 - Oficina Principal",
                    Description = "Sala pequeña ideal para reuniones de equipo y presentaciones informales",
                    IsActive = true
                },
                new Room 
                { 
                    Id = Guid.NewGuid(), 
                    Name = "Sala de Conferencias B", 
                    Capacity = 25, 
                    Location = "Planta 2 - Centro de Conferencias",
                    Description = "Sala mediana equipada con proyector y sistema de audio para conferencias",
                    IsActive = true
                },
                new Room 
                { 
                    Id = Guid.NewGuid(), 
                    Name = "Auditorio Principal", 
                    Capacity = 100, 
                    Location = "Planta 3 - Auditorio",
                    Description = "Auditorio principal con capacidad para eventos grandes y presentaciones corporativas",
                    IsActive = true
                },
                new Room 
                { 
                    Id = Guid.NewGuid(), 
                    Name = "Sala de Capacitación", 
                    Capacity = 30, 
                    Location = "Planta 1 - Centro de Formación",
                    Description = "Sala diseñada para capacitaciones y cursos de formación",
                    IsActive = true
                },
                new Room 
                { 
                    Id = Guid.NewGuid(), 
                    Name = "Sala de Trabajo Colaborativo", 
                    Capacity = 8, 
                    Location = "Planta 2 - Área Colaborativa",
                    Description = "Espacio flexible para trabajo en equipo y brainstorming",
                    IsActive = true
                },
                new Room 
                { 
                    Id = Guid.NewGuid(), 
                    Name = "Sala de Videoconferencias", 
                    Capacity = 12, 
                    Location = "Planta 1 - Centro de Comunicaciones",
                    Description = "Sala equipada con tecnología de videoconferencias de alta calidad",
                    IsActive = true
                },
                new Room 
                { 
                    Id = Guid.NewGuid(), 
                    Name = "Sala de Entrevistas", 
                    Capacity = 4, 
                    Location = "Planta 2 - Recursos Humanos",
                    Description = "Sala privada para entrevistas y reuniones confidenciales",
                    IsActive = true
                },
                new Room 
                { 
                    Id = Guid.NewGuid(), 
                    Name = "Sala de Innovación", 
                    Capacity = 15, 
                    Location = "Planta 3 - Laboratorio de Ideas",
                    Description = "Espacio creativo para sesiones de innovación y desarrollo de proyectos",
                    IsActive = true
                }
            };
            
            _context.Rooms.AddRange(rooms);
            await _context.SaveChangesAsync();
            _logger.LogInformation("✅ {Count} salas de ejemplo creadas", rooms.Count);
        }
        else
        {
            _logger.LogInformation("ℹ️ Las salas ya existen en la base de datos");
        }
    }

    private async Task CreateSampleReservationsAsync()
    {
        if (!await _context.Reservations.AnyAsync())
        {
            var rooms = await _context.Rooms.Take(3).ToListAsync();
            var adminUser = await _userManager.FindByEmailAsync("admin@salasreservas.com");
            
            if (rooms.Any() && adminUser != null)
            {
                var reservations = new List<Reservation>
                {
                    new Reservation
                    {
                        Id = Guid.NewGuid(),
                        RoomId = rooms[0].Id,
                        UserId = adminUser.Id,
                        Start = DateTime.UtcNow.AddDays(1).AddHours(9), 
                        End = DateTime.UtcNow.AddDays(1).AddHours(11), 
                        CreatedAt = DateTime.UtcNow
                    },
                    new Reservation
                    {
                        Id = Guid.NewGuid(),
                        RoomId = rooms[1].Id,
                        UserId = adminUser.Id,
                        Start = DateTime.UtcNow.AddDays(2).AddHours(14), 
                        End = DateTime.UtcNow.AddDays(2).AddHours(16), 
                        CreatedAt = DateTime.UtcNow
                    }
                };
                
                _context.Reservations.AddRange(reservations);
                await _context.SaveChangesAsync();
                _logger.LogInformation("✅ {Count} reservas de ejemplo creadas", reservations.Count);
            }
        }
    }
}
