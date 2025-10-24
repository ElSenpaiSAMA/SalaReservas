using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using salasReservas.Domain.Entities;
using salasReservas.Interfaces.Repositories;
using System.ComponentModel.DataAnnotations;

namespace salasReservas.Web.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class RoomsModel : PageModel
    {
        private readonly IRoomRepository _roomRepository;
        private readonly IReservationRepository _reservationRepository;

        public RoomsModel(IRoomRepository roomRepository, IReservationRepository reservationRepository)
        {
            _roomRepository = roomRepository;
            _reservationRepository = reservationRepository;
        }

        public List<Room> Rooms { get; set; } = new();

        [BindProperty]
        public CreateRoomInput CreateInput { get; set; } = new();

        [BindProperty]
        public EditRoomInput EditInput { get; set; } = new();

        public string? Message { get; set; }
        public string? Error { get; set; }

        public async Task OnGetAsync()
        {
            await LoadRoomsAsync();
        }

        public async Task<IActionResult> OnPostCreateAsync()
        {
            try
            {
                var room = new Room
                {
                    Id = Guid.NewGuid(),
                    Name = CreateInput.Name,
                    Capacity = CreateInput.Capacity,
                    Location = CreateInput.Location,
                    Description = CreateInput.Description
                };

                await _roomRepository.AddAsync(room);
                Message = "Sala creada exitosamente";
                CreateInput = new();
            }
            catch (Exception ex)
            {
                Error = $"Error al crear sala: {ex.Message}";
            }

            await LoadRoomsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostEditAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadRoomsAsync();
                return Page();
            }

            try
            {
                var room = await _roomRepository.GetByIdAsync(EditInput.Id);
                if (room == null)
                {
                    Error = "Sala no encontrada";
                    await LoadRoomsAsync();
                    return Page();
                }

                room.Name = EditInput.Name;
                room.Capacity = EditInput.Capacity;
                room.Location = EditInput.Location;
                room.Description = EditInput.Description;

                await _roomRepository.UpdateAsync(room);
                Message = "Sala actualizada exitosamente";
            }
            catch (Exception ex)
            {
                Error = ex.Message;
            }

            await LoadRoomsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostDeleteAsync(Guid id)
        {
            try
            {
                await _roomRepository.DeleteAsync(id);
                Message = "Sala eliminada exitosamente";
            }
            catch (Exception ex)
            {
                Error = ex.Message;
            }

            await LoadRoomsAsync();
            return Page();
        }

        private async Task LoadRoomsAsync()
        {
            try
            {
                var rooms = await _roomRepository.GetAllAsync();
                Rooms = rooms.ToList();
            }
            catch (Exception ex)
            {
                Error = $"Error al cargar salas: {ex.Message}";
                Rooms = new List<Room>();
            }
        }

        public class CreateRoomInput
        {
            [Required(ErrorMessage = "El nombre es obligatorio")]
            public string Name { get; set; } = string.Empty;

            [Required(ErrorMessage = "La capacidad es obligatoria")]
            [Range(1, 1000, ErrorMessage = "La capacidad debe estar entre 1 y 1000")]
            public int Capacity { get; set; }

            [Required(ErrorMessage = "La ubicación es obligatoria")]
            public string Location { get; set; } = string.Empty;

            public string? Description { get; set; }
        }

        public class EditRoomInput
        {
            public Guid Id { get; set; }

            [Required(ErrorMessage = "El nombre es obligatorio")]
            public string Name { get; set; } = string.Empty;

            [Required(ErrorMessage = "La capacidad es obligatoria")]
            [Range(1, 1000, ErrorMessage = "La capacidad debe estar entre 1 y 1000")]
            public int Capacity { get; set; }

            [Required(ErrorMessage = "La ubicación es obligatoria")]
            public string Location { get; set; } = string.Empty;

            public string? Description { get; set; }
        }

    }
}
