using salasReservas.Domain.Entities;

namespace salasReservas.Domain.Entities;

public class Reservation
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public Room? Room { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
    public bool IsCancelled { get; set; } = false;
    public DateTime? CancelledAt { get; set; }
    public Guid? CancelledBy { get; set; }
    
    public bool IsActive => !IsCancelled && End > DateTime.UtcNow;
    public TimeSpan Duration => End - Start;
}
