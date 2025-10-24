using salasReservas.Domain.Entities;

namespace salasReservas.Interfaces.Repositories;

public interface IRoomRepository
{
    Task<IEnumerable<Room>> GetAllAsync();
    Task<IEnumerable<Room>> GetActiveRoomsAsync();
    Task<Room?> GetByIdAsync(Guid id);
    Task AddAsync(Room room);
    Task UpdateAsync(Room room);
    Task DeleteAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
}
