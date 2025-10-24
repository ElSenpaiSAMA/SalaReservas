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
    public class ReservationsModel : PageModel
    {
        private readonly IRoomRepository _roomRepository;
        private readonly IReservationRepository _reservationRepository;
        private readonly IReservationService _reservationService;
        private readonly UserManager<User> _userManager;

        public ReservationsModel(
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

        public List<Room> AvailableRooms { get; set; } = new();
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
            try
            {
                var rooms = await _roomRepository.GetActiveRoomsAsync();
                AvailableRooms = rooms.ToList();

                if (User.Identity?.IsAuthenticated == true)
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    if (currentUser != null)
                    {
                        var reservations = await _reservationRepository.GetByUserIdAsync(currentUser.Id);
                        UserReservations = reservations.Where(r => !r.IsCancelled).ToList();
                    }
                }
            }
            catch (Exception ex)
            {
                Error = $"Error al cargar datos: {ex.Message}";
                AvailableRooms = new List<Room>();
                UserReservations = new List<Reservation>();
            }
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
