namespace salasReservas.Interfaces.Infrastructure;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
    Task SendReservationConfirmationAsync(string userEmail, string userName, string roomName, string roomLocation, DateTime start, DateTime end);
    Task SendReservationCancellationAsync(string userEmail, string userName, string roomName, string roomLocation, DateTime start, DateTime end);
}
