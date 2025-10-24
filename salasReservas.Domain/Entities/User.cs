using Microsoft.AspNetCore.Identity;

namespace salasReservas.Domain.Entities;

public class User : IdentityUser<Guid>
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
    public List<Reservation> Reservations { get; set; } = new();
    
    public string FullName => $"{FirstName} {LastName}";
}
