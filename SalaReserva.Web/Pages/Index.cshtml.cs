using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using salasReservas.Domain.Entities;
using salasReservas.Interfaces.Repositories;

namespace SalaReserva.Web.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly IRoomRepository _roomRepository;
        private readonly IReservationRepository _reservationRepository;
        private readonly UserManager<User> _userManager;

        public IndexModel(
            ILogger<IndexModel> logger,
            IRoomRepository roomRepository,
            IReservationRepository reservationRepository,
            UserManager<User> userManager)
        {
            _logger = logger;
            _roomRepository = roomRepository;
            _reservationRepository = reservationRepository;
            _userManager = userManager;
        }

        public int TotalRooms { get; set; }
        public int ActiveReservations { get; set; }
        public int UserReservations { get; set; }

        public async Task OnGetAsync()
        {
            try
            {
                var rooms = await _roomRepository.GetAllAsync();
                TotalRooms = rooms.Count();

                var allReservations = await _reservationRepository.GetActiveReservationsAsync();
                ActiveReservations = allReservations.Count();

                if (User.Identity?.IsAuthenticated == true)
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    if (currentUser != null)
                    {
                        var userReservations = await _reservationRepository.GetByUserIdAsync(currentUser.Id);
                        UserReservations = userReservations.Count();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard data");
            }
        }
    }
}
