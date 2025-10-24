using salasReservas.Domain.Entities;

namespace salasReservas.Interfaces.Services;

public record CreateReservationDto(Guid UserId, Guid RoomId, DateTime Start, DateTime End, string? Notes = null);
public record CancelReservationDto(Guid ReservationId, Guid PerformedByUserId, string? Reason = null);

public interface IReservationService
{
    Task<Reservation> CreateReservationAsync(CreateReservationDto dto);
    Task CancelReservationAsync(CancelReservationDto dto);
    Task<Reservation?> GetReservationAsync(Guid reservationId);
    Task<IEnumerable<Reservation>> GetUserReservationsAsync(Guid userId);
    Task<IEnumerable<Reservation>> GetRoomReservationsAsync(Guid roomId);
    Task<bool> IsRoomAvailableAsync(Guid roomId, DateTime start, DateTime end, Guid? excludeReservationId = null);
}
