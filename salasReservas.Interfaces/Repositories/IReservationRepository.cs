using salasReservas.Domain.Entities;

namespace salasReservas.Interfaces.Repositories;

public interface IReservationRepository
{
    Task AddAsync(Reservation reservation);
    Task<Reservation?> GetByIdAsync(Guid id);
    Task UpdateAsync(Reservation reservation);
    Task DeleteAsync(Guid id);
    Task<bool> HasOverlapAsync(Guid roomId, DateTime start, DateTime end, Guid? excludeReservationId = null);
    Task<IEnumerable<Reservation>> GetByUserIdAsync(Guid userId);
    Task<IEnumerable<Reservation>> GetByRoomIdAsync(Guid roomId);
    Task<IEnumerable<Reservation>> GetActiveReservationsAsync();
    Task<IEnumerable<Reservation>> GetReservationsInDateRangeAsync(DateTime start, DateTime end);
}
