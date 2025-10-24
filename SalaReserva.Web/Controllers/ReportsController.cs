using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using salasReservas.Interfaces.Repositories;
using salasReservas.Domain.Entities;

namespace SalaReserva.Web.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private readonly IRoomRepository _roomRepository;
        private readonly IReservationRepository _reservationRepository;

        public ReportsController(IRoomRepository roomRepository, IReservationRepository reservationRepository)
        {
            _roomRepository = roomRepository;
            _reservationRepository = reservationRepository;
        }

        [HttpGet("dashboard")]
        public async Task<ActionResult<DashboardStats>> GetDashboardStats()
        {
            var rooms = await _roomRepository.GetAllAsync();
            var activeReservations = await _reservationRepository.GetActiveReservationsAsync();

            var stats = new DashboardStats
            {
                TotalRooms = rooms.Count(),
                ActiveRooms = rooms.Count(r => r.IsActive),
                TotalReservations = activeReservations.Count(),
                UpcomingReservations = activeReservations.Count(r => r.Start > DateTime.UtcNow),
                CurrentReservations = activeReservations.Count(r => r.Start <= DateTime.UtcNow && r.End >= DateTime.UtcNow)
            };

            return Ok(stats);
        }

        [HttpGet("rooms/{roomId}/usage")]
        public async Task<ActionResult<RoomUsageReport>> GetRoomUsage(Guid roomId, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var room = await _roomRepository.GetByIdAsync(roomId);
            if (room == null)
            {
                return NotFound();
            }

            var start = startDate ?? DateTime.UtcNow.AddDays(-30);
            var end = endDate ?? DateTime.UtcNow.AddDays(30);

            var reservations = await _reservationRepository.GetReservationsInDateRangeAsync(start, end);
            var roomReservations = reservations.Where(r => r.RoomId == roomId).ToList();

            var report = new RoomUsageReport
            {
                RoomId = roomId,
                RoomName = room.Name,
                PeriodStart = start,
                PeriodEnd = end,
                TotalReservations = roomReservations.Count,
                TotalHours = roomReservations.Sum(r => (r.End - r.Start).TotalHours),
                AverageReservationDuration = roomReservations.Any() ? 
                    roomReservations.Average(r => (r.End - r.Start).TotalHours) : 0,
                MostUsedDay = GetMostUsedDay(roomReservations),
                UtilizationRate = CalculateUtilizationRate(roomReservations, start, end)
            };

            return Ok(report);
        }

        [HttpGet("reservations/trends")]
        public async Task<ActionResult<ReservationTrends>> GetReservationTrends([FromQuery] int days = 30)
        {
            var endDate = DateTime.UtcNow;
            var startDate = endDate.AddDays(-days);

            var reservations = await _reservationRepository.GetReservationsInDateRangeAsync(startDate, endDate);
            var activeReservations = reservations.Where(r => !r.IsCancelled).ToList();

            var trends = new ReservationTrends
            {
                Period = $"{startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}",
                TotalReservations = activeReservations.Count,
                CancelledReservations = reservations.Count(r => r.IsCancelled),
                CancellationRate = reservations.Any() ? 
                    (double)reservations.Count(r => r.IsCancelled) / reservations.Count() * 100 : 0,
                AverageReservationDuration = activeReservations.Any() ? 
                    activeReservations.Average(r => (r.End - r.Start).TotalHours) : 0,
                PeakUsageHours = GetPeakUsageHours(activeReservations),
                DailyStats = GetDailyStats(activeReservations, startDate, endDate)
            };

            return Ok(trends);
        }

        [HttpGet("users/{userId}/activity")]
        public async Task<ActionResult<UserActivityReport>> GetUserActivity(Guid userId)
        {
            var userReservations = await _reservationRepository.GetByUserIdAsync(userId);
            var activeReservations = userReservations.Where(r => !r.IsCancelled).ToList();

            var report = new UserActivityReport
            {
                UserId = userId,
                TotalReservations = userReservations.Count(),
                ActiveReservations = activeReservations.Count,
                CancelledReservations = userReservations.Count(r => r.IsCancelled),
                TotalHours = activeReservations.Sum(r => (r.End - r.Start).TotalHours),
                AverageReservationDuration = activeReservations.Any() ? 
                    activeReservations.Average(r => (r.End - r.Start).TotalHours) : 0,
                MostUsedRoom = GetMostUsedRoom(activeReservations),
                RecentActivity = activeReservations
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(10)
                    .Select(r => new ReservationSummary
                    {
                        Id = r.Id,
                        RoomName = r.Room?.Name ?? "Unknown",
                        Start = r.Start,
                        End = r.End,
                        CreatedAt = r.CreatedAt
                    })
                    .ToList()
            };

            return Ok(report);
        }

        private string GetMostUsedDay(List<Reservation> reservations)
        {
            if (!reservations.Any()) return "N/A";

            var dayCounts = reservations
                .GroupBy(r => r.Start.DayOfWeek)
                .OrderByDescending(g => g.Count())
                .First();

            return dayCounts.Key.ToString();
        }

        private double CalculateUtilizationRate(List<Reservation> reservations, DateTime start, DateTime end)
        {
            var totalHours = (end - start).TotalHours;
            var reservedHours = reservations.Sum(r => (r.End - r.Start).TotalHours);
            
            return totalHours > 0 ? (reservedHours / totalHours) * 100 : 0;
        }

        private List<int> GetPeakUsageHours(List<Reservation> reservations)
        {
            var hourCounts = reservations
                .GroupBy(r => r.Start.Hour)
                .OrderByDescending(g => g.Count())
                .Take(3)
                .Select(g => g.Key)
                .ToList();

            return hourCounts;
        }

        private List<DailyStats> GetDailyStats(List<Reservation> reservations, DateTime start, DateTime end)
        {
            var dailyStats = new List<DailyStats>();
            
            for (var date = start.Date; date <= end.Date; date = date.AddDays(1))
            {
                var dayReservations = reservations.Where(r => r.Start.Date == date).ToList();
                dailyStats.Add(new DailyStats
                {
                    Date = date,
                    ReservationsCount = dayReservations.Count,
                    TotalHours = dayReservations.Sum(r => (r.End - r.Start).TotalHours)
                });
            }

            return dailyStats;
        }

        private string GetMostUsedRoom(List<Reservation> reservations)
        {
            if (!reservations.Any()) return "N/A";

            var roomCounts = reservations
                .GroupBy(r => r.Room?.Name ?? "Unknown")
                .OrderByDescending(g => g.Count())
                .First();

            return roomCounts.Key;
        }
    }

    public class DashboardStats
    {
        public int TotalRooms { get; set; }
        public int ActiveRooms { get; set; }
        public int TotalReservations { get; set; }
        public int UpcomingReservations { get; set; }
        public int CurrentReservations { get; set; }
    }

    public class RoomUsageReport
    {
        public Guid RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public int TotalReservations { get; set; }
        public double TotalHours { get; set; }
        public double AverageReservationDuration { get; set; }
        public string MostUsedDay { get; set; } = string.Empty;
        public double UtilizationRate { get; set; }
    }

    public class ReservationTrends
    {
        public string Period { get; set; } = string.Empty;
        public int TotalReservations { get; set; }
        public int CancelledReservations { get; set; }
        public double CancellationRate { get; set; }
        public double AverageReservationDuration { get; set; }
        public List<int> PeakUsageHours { get; set; } = new();
        public List<DailyStats> DailyStats { get; set; } = new();
    }

    public class UserActivityReport
    {
        public Guid UserId { get; set; }
        public int TotalReservations { get; set; }
        public int ActiveReservations { get; set; }
        public int CancelledReservations { get; set; }
        public double TotalHours { get; set; }
        public double AverageReservationDuration { get; set; }
        public string MostUsedRoom { get; set; } = string.Empty;
        public List<ReservationSummary> RecentActivity { get; set; } = new();
    }

    public class DailyStats
    {
        public DateTime Date { get; set; }
        public int ReservationsCount { get; set; }
        public double TotalHours { get; set; }
    }

    public class ReservationSummary
    {
        public Guid Id { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
