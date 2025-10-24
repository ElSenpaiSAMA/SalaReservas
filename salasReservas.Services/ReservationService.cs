using Microsoft.AspNetCore.Identity;
using salasReservas.Interfaces.Services;
using salasReservas.Interfaces.Repositories;
using salasReservas.Interfaces.Infrastructure;
using salasReservas.Domain.Entities;

namespace salasReservas.Services;

public class ReservationService : IReservationService
{
    private readonly IReservationRepository _reservationRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly UserManager<User> _userManager;
    private readonly IEmailService _emailService;

    public ReservationService(
        IReservationRepository reservationRepository,
        IRoomRepository roomRepository,
        UserManager<User> userManager,
        IEmailService emailService)
    {
        _reservationRepository = reservationRepository;
        _roomRepository = roomRepository;
        _userManager = userManager;
        _emailService = emailService;
    }

    public async Task<Reservation> CreateReservationAsync(CreateReservationDto dto)
    {
        if (dto.End <= dto.Start)
            throw new ArgumentException("La fecha de fin debe ser posterior a la fecha de inicio");

        if (dto.Start <= DateTime.UtcNow)
            throw new ArgumentException("No se pueden hacer reservas en el pasado");

        var room = await _roomRepository.GetByIdAsync(dto.RoomId);
        if (room == null || !room.IsActive)
            throw new ArgumentException("La sala no existe o no está disponible");

        var hasOverlap = await _reservationRepository.HasOverlapAsync(dto.RoomId, dto.Start, dto.End);
        if (hasOverlap)
            throw new InvalidOperationException("La sala ya está reservada en ese horario");

        var reservation = new Reservation
        {
            Id = Guid.NewGuid(),
            RoomId = dto.RoomId,
            UserId = dto.UserId,
            Start = dto.Start,
            End = dto.End,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        };

        await _reservationRepository.AddAsync(reservation);

        try
        {
            var user = await _userManager.FindByIdAsync(dto.UserId.ToString());
            if (user != null)
            {
                await _emailService.SendReservationConfirmationAsync(
                    user.Email!,
                    user.FullName,
                    room.Name,
                    room.Location,
                    dto.Start,
                    dto.End);
            }
        }
        catch (Exception)
        {
        }

        return reservation;
    }

    public async Task CancelReservationAsync(CancelReservationDto dto)
    {
        var reservation = await _reservationRepository.GetByIdAsync(dto.ReservationId);
        if (reservation == null)
            throw new KeyNotFoundException("Reserva no encontrada");

        if (reservation.IsCancelled)
            throw new InvalidOperationException("La reserva ya está cancelada");

        var actor = await _userManager.FindByIdAsync(dto.PerformedByUserId.ToString());
        if (actor == null)
            throw new KeyNotFoundException("Usuario no encontrado");

        var isAdmin = await _userManager.IsInRoleAsync(actor, "Admin");
        if (!isAdmin && reservation.UserId != dto.PerformedByUserId)
            throw new UnauthorizedAccessException("No tienes permisos para cancelar esta reserva");

        reservation.IsCancelled = true;
        reservation.CancelledAt = DateTime.UtcNow;
        reservation.CancelledBy = dto.PerformedByUserId;

        await _reservationRepository.UpdateAsync(reservation);

        try
        {
            var user = await _userManager.FindByIdAsync(reservation.UserId.ToString());
            if (user != null)
            {
                await _emailService.SendReservationCancellationAsync(
                    user.Email!,
                    user.FullName,
                    reservation.Room?.Name ?? "Sala",
                    reservation.Room?.Location ?? "Ubicación no disponible",
                    reservation.Start,
                    reservation.End);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error enviando email de cancelación: {ex.Message}");
        }
    }

    public async Task<Reservation?> GetReservationAsync(Guid reservationId)
    {
        return await _reservationRepository.GetByIdAsync(reservationId);
    }

    public async Task<IEnumerable<Reservation>> GetUserReservationsAsync(Guid userId)
    {
        return await _reservationRepository.GetByUserIdAsync(userId);
    }

    public async Task<IEnumerable<Reservation>> GetRoomReservationsAsync(Guid roomId)
    {
        return await _reservationRepository.GetByRoomIdAsync(roomId);
    }

    public async Task<bool> IsRoomAvailableAsync(Guid roomId, DateTime start, DateTime end, Guid? excludeReservationId = null)
    {
        var room = await _roomRepository.GetByIdAsync(roomId);
        if (room == null || !room.IsActive)
            return false;

        return !await _reservationRepository.HasOverlapAsync(roomId, start, end, excludeReservationId);
    }
}