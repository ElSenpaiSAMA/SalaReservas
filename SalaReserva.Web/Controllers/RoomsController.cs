using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using salasReservas.Domain.Entities;
using salasReservas.Interfaces.Repositories;
using System.ComponentModel.DataAnnotations;

namespace SalaReserva.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    public class RoomsController : ControllerBase
    {
        private readonly IRoomRepository _roomRepository;
        private readonly IReservationRepository _reservationRepository;

        public RoomsController(IRoomRepository roomRepository, IReservationRepository reservationRepository)
        {
            _roomRepository = roomRepository;
            _reservationRepository = reservationRepository;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Room>>> GetRooms()
        {
            var rooms = await _roomRepository.GetAllAsync();
            return Ok(rooms);
        }

        [HttpGet("active")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<Room>>> GetActiveRooms()
        {
            var rooms = await _roomRepository.GetActiveRoomsAsync();
            return Ok(rooms);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Room>> GetRoom(Guid id)
        {
            var room = await _roomRepository.GetByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }
            return Ok(room);
        }

        [HttpPost]
        public async Task<ActionResult<Room>> CreateRoom([FromBody] Room room)
        {
            if (string.IsNullOrWhiteSpace(room.Name))
            {
                return BadRequest("El nombre es obligatorio");
            }

            if (room.Capacity <= 0)
            {
                return BadRequest("La capacidad debe ser mayor a 0");
            }

            if (string.IsNullOrWhiteSpace(room.Location))
            {
                return BadRequest("La ubicación es obligatoria");
            }

            room.Id = Guid.NewGuid();
            room.Name = room.Name.Trim();
            room.Location = room.Location.Trim();
            room.Description = room.Description?.Trim();

            await _roomRepository.AddAsync(room);
            return CreatedAtAction(nameof(GetRoom), new { id = room.Id }, room);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateRoom(Guid id, [FromBody] Room updatedRoom)
        {
            var room = await _roomRepository.GetByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(updatedRoom.Name))
            {
                return BadRequest("El nombre es obligatorio");
            }

            if (updatedRoom.Capacity <= 0)
            {
                return BadRequest("La capacidad debe ser mayor a 0");
            }

            if (string.IsNullOrWhiteSpace(updatedRoom.Location))
            {
                return BadRequest("La ubicación es obligatoria");
            }

            room.Name = updatedRoom.Name.Trim();
            room.Capacity = updatedRoom.Capacity;
            room.Location = updatedRoom.Location.Trim();
            room.Description = updatedRoom.Description?.Trim();
            room.UpdatedAt = DateTime.UtcNow;

            await _roomRepository.UpdateAsync(room);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRoom(Guid id)
        {
            var room = await _roomRepository.GetByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            await _roomRepository.DeleteAsync(id);
            return NoContent();
        }
    }

}
