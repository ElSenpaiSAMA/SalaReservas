using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using salasReservas.Domain.Entities;
using salasReservas.Interfaces.Repositories;
using salasReservas.Interfaces.Services;
using System.ComponentModel.DataAnnotations;

namespace SalaReserva.Web.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ReservationsController : ControllerBase
    {
        private readonly IReservationService _reservationService;
        private readonly IRoomRepository _roomRepository;
        private readonly IReservationRepository _reservationRepository;
        private readonly UserManager<User> _userManager;

        public ReservationsController(
            IReservationService reservationService,
            IRoomRepository roomRepository,
            IReservationRepository reservationRepository,
            UserManager<User> userManager)
        {
            _reservationService = reservationService;
            _roomRepository = roomRepository;
            _reservationRepository = reservationRepository;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Reservation>>> GetUserReservations()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Unauthorized();
            }

            var reservations = await _reservationRepository.GetByUserIdAsync(currentUser.Id);
            return Ok(reservations);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Reservation>> GetReservation(Guid id)
        {
            var reservation = await _reservationService.GetReservationAsync(id);
            if (reservation == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || (reservation.UserId != currentUser.Id && !User.IsInRole("Admin")))
            {
                return Forbid();
            }

            return Ok(reservation);
        }

        [HttpPost]
        public async Task<ActionResult<Reservation>> CreateReservation([FromBody] Reservation reservation)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Unauthorized();
            }

            if (reservation.End <= reservation.Start)
            {
                return BadRequest("La fecha de fin debe ser posterior a la fecha de inicio");
            }

            if (reservation.Start <= DateTime.UtcNow)
            {
                return BadRequest("No se pueden hacer reservas en el pasado");
            }

            var room = await _roomRepository.GetByIdAsync(reservation.RoomId);
            if (room == null || !room.IsActive)
            {
                return BadRequest("La sala no existe o no está disponible");
            }

            var isAvailable = await _reservationService.IsRoomAvailableAsync(reservation.RoomId, reservation.Start, reservation.End);
            if (!isAvailable)
            {
                return BadRequest("La sala ya está reservada en ese horario");
            }

            var dto = new CreateReservationDto(
                currentUser.Id,
                reservation.RoomId,
                reservation.Start,
                reservation.End,
                reservation.Notes
            );

            var createdReservation = await _reservationService.CreateReservationAsync(dto);
            return CreatedAtAction(nameof(GetReservation), new { id = createdReservation.Id }, createdReservation);
        }

        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> CancelReservation(Guid id, [FromBody] CancelReservationRequest? request = null)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Unauthorized();
            }

            var cancelDto = new CancelReservationDto(id, currentUser.Id, request?.Reason);
            await _reservationService.CancelReservationAsync(cancelDto);
            return NoContent();
        }

        [HttpGet("room/{roomId}")]
        public async Task<ActionResult<IEnumerable<Reservation>>> GetRoomReservations(Guid roomId)
        {
            var reservations = await _reservationRepository.GetByRoomIdAsync(roomId);
            return Ok(reservations);
        }

        [HttpGet("available/{roomId}")]
        public async Task<ActionResult<bool>> IsRoomAvailable(Guid roomId, [FromQuery] DateTime start, [FromQuery] DateTime end)
        {
            var isAvailable = await _reservationService.IsRoomAvailableAsync(roomId, start, end);
            return Ok(isAvailable);
        }

        [HttpGet("active")]
        public async Task<ActionResult<IEnumerable<Reservation>>> GetActiveReservations()
        {
            var reservations = await _reservationRepository.GetActiveReservationsAsync();
            return Ok(reservations);
        }

        [HttpGet("range")]
        public async Task<ActionResult<IEnumerable<Reservation>>> GetReservationsInRange([FromQuery] DateTime start, [FromQuery] DateTime end)
        {
            var reservations = await _reservationRepository.GetReservationsInDateRangeAsync(start, end);
            return Ok(reservations);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateReservation(Guid id, [FromBody] Reservation updatedReservation)
        {
            var reservation = await _reservationService.GetReservationAsync(id);
            if (reservation == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || (reservation.UserId != currentUser.Id && !User.IsInRole("Admin")))
            {
                return Forbid();
            }

            if (reservation.IsCancelled)
            {
                return BadRequest("No se puede modificar una reserva cancelada");
            }

            if (updatedReservation.Start != reservation.Start || updatedReservation.End != reservation.End)
            {
                var isAvailable = await _reservationService.IsRoomAvailableAsync(reservation.RoomId, updatedReservation.Start, updatedReservation.End, id);
                if (!isAvailable)
                {
                    return BadRequest("La sala no está disponible en el nuevo horario");
                }
            }

            reservation.Start = updatedReservation.Start;
            reservation.End = updatedReservation.End;
            reservation.Notes = updatedReservation.Notes;

            await _reservationRepository.UpdateAsync(reservation);
            return NoContent();
        }

        [HttpGet("user/{userId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<Reservation>>> GetUserReservations(Guid userId)
        {
            var reservations = await _reservationRepository.GetByUserIdAsync(userId);
            return Ok(reservations);
        }
    }

    public class CancelReservationRequest
    {
        public string? Reason { get; set; }
    }
}
