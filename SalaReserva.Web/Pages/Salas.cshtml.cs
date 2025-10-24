using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using salasReservas.Domain.Entities;
using salasReservas.Interfaces.Repositories;
using salasReservas.Interfaces.Services;
using System.ComponentModel.DataAnnotations;

namespace salasReservas.Web.Pages
{
    [Authorize]
    public class SalasModel : PageModel
    {
        private readonly IRoomRepository _roomRepository;
        private readonly IReservationRepository _reservationRepository;
        private readonly IReservationService _reservationService;
        private readonly UserManager<User> _userManager;

        public SalasModel(
            IRoomRepository roomRepository, 
            IReservationRepository reservationRepository,
            IReservationService reservationService,
            UserManager<User> userManager)
        {
            _roomRepository = roomRepository;
            _reservationRepository = reservationRepository;
            _reservationService = reservationService;
            _userManager = userManager;
        }

        public List<RoomWithStatus> Rooms { get; set; } = new();
        public List<Reservation> UserReservations { get; set; } = new();

        [BindProperty]
        public CreateReservationInput CreateInput { get; set; } = new();

        public string? Message { get; set; }
        public string? Error { get; set; }

        public async Task OnGetAsync()
        {
            await LoadDataAsync();
        }

        public async Task<IActionResult> OnPostCreateAsync()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    Error = "Usuario no encontrado";
                    await LoadDataAsync();
                    return Page();
                }

                var dto = new CreateReservationDto(
                    currentUser.Id,
                    CreateInput.RoomId,
                    CreateInput.Start,
                    CreateInput.End,
                    null
                );

                await _reservationService.CreateReservationAsync(dto);
                Message = "Reserva creada exitosamente";
                CreateInput = new();
            }
            catch (Exception ex)
            {
                Error = $"Error al crear reserva: {ex.Message}";
            }

            await LoadDataAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostCancelAsync(Guid reservationId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    Error = "Usuario no encontrado";
                    await LoadDataAsync();
                    return Page();
                }

                var cancelDto = new CancelReservationDto(reservationId, currentUser.Id, null);
                await _reservationService.CancelReservationAsync(cancelDto);
                Message = "Reserva cancelada exitosamente";
            }
            catch (Exception ex)
            {
                Error = $"Error al cancelar reserva: {ex.Message}";
            }

            await LoadDataAsync();
            return Page();
        }

        private async Task LoadDataAsync()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return;

            var allRooms = (await _roomRepository.GetAllAsync()).ToList();
            
            var allUserReservations = await _reservationRepository.GetByUserIdAsync(currentUser.Id);
            UserReservations = allUserReservations.Where(r => !r.IsCancelled).ToList();

            Rooms = new List<RoomWithStatus>();
            foreach (var room in allRooms)
            {
                var roomReservations = await _reservationRepository.GetByRoomIdAsync(room.Id);
                var currentReservations = roomReservations.Count(r => 
                    !r.IsCancelled && r.Start <= DateTime.Now && r.End >= DateTime.Now);

                var userReservation = UserReservations.FirstOrDefault(r => r.RoomId == room.Id && r.Start > DateTime.Now);

                Rooms.Add(new RoomWithStatus
                {
                    Room = room,
                    CurrentReservations = currentReservations,
                    IsAvailable = currentReservations < room.Capacity,
                    UserHasReservation = userReservation != null,
                    UserReservation = userReservation
                });
            }
        }

        public class RoomWithStatus
        {
            public Room Room { get; set; } = null!;
            public int CurrentReservations { get; set; }
            public bool IsAvailable { get; set; }
            public bool UserHasReservation { get; set; }
            public Reservation? UserReservation { get; set; }
        }

        public class CreateReservationInput
        {
            [Required(ErrorMessage = "Debe seleccionar una sala")]
            public Guid RoomId { get; set; }

            [Required(ErrorMessage = "La fecha y hora de inicio es obligatoria")]
            public DateTime Start { get; set; }

            [Required(ErrorMessage = "La fecha y hora de fin es obligatoria")]
            public DateTime End { get; set; }
        }
    }
}
