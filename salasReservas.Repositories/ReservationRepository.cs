using Microsoft.EntityFrameworkCore;
using salasReservas.Domain.Entities;
using salasReservas.Interfaces.Repositories;
using salasReservas.Infrastructure;

namespace salasReservas.Repositories;

public class ReservationRepository : IReservationRepository
{
    private readonly AppDbContext _context;

    public ReservationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Reservation reservation)
    {
        _context.Reservations.Add(reservation);
        await _context.SaveChangesAsync();
    }

    public async Task<Reservation?> GetByIdAsync(Guid id)
    {
        return await _context.Reservations
            .Include(r => r.User)
            .Include(r => r.Room)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task UpdateAsync(Reservation reservation)
    {
        _context.Reservations.Update(reservation);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var reservation = await GetByIdAsync(id);
        if (reservation != null)
        {
            _context.Reservations.Remove(reservation);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> HasOverlapAsync(Guid roomId, DateTime start, DateTime end, Guid? excludeReservationId = null)
    {
        var query = _context.Reservations
            .Where(r => r.RoomId == roomId && 
                       !r.IsCancelled &&
                       r.Start < end && 
                       r.End > start);

        if (excludeReservationId.HasValue)
        {
            query = query.Where(r => r.Id != excludeReservationId.Value);
        }

        return await query.AnyAsync();
    }

    public async Task<IEnumerable<Reservation>> GetByUserIdAsync(Guid userId)
    {
        return await _context.Reservations
            .Include(r => r.Room)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Start)
            .ToListAsync();
    }

    public async Task<IEnumerable<Reservation>> GetByRoomIdAsync(Guid roomId)
    {
        return await _context.Reservations
            .Include(r => r.User)
            .Where(r => r.RoomId == roomId)
            .OrderBy(r => r.Start)
            .ToListAsync();
    }

    public async Task<IEnumerable<Reservation>> GetActiveReservationsAsync()
    {
        var now = DateTime.UtcNow;
        return await _context.Reservations
            .Include(r => r.User)
            .Include(r => r.Room)
            .Where(r => !r.IsCancelled && r.End > now)
            .OrderBy(r => r.Start)
            .ToListAsync();
    }

    public async Task<IEnumerable<Reservation>> GetReservationsInDateRangeAsync(DateTime start, DateTime end)
    {
        return await _context.Reservations
            .Include(r => r.User)
            .Include(r => r.Room)
            .Where(r => !r.IsCancelled && 
                       r.Start < end && 
                       r.End > start)
            .OrderBy(r => r.Start)
            .ToListAsync();
    }
}
