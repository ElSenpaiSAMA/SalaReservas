using salasReservas.Interfaces.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;

namespace salasReservas.Infrastructure.Email;

public class ResendEmailService : IEmailService
{
    private readonly HttpClient _httpClient;
    private readonly ResendSettings _settings;
    private readonly ILogger<ResendEmailService> _logger;

    public ResendEmailService(HttpClient httpClient, IOptions<ResendSettings> settings, ILogger<ResendEmailService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
        
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_settings.ApiKey}");
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        var payload = new
        {
            from = _settings.FromEmail,
            to = new[] { to },
            subject = subject,
            html = body
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation(" Enviando email via Resend API a: {to}", to);

        try
        {
            var response = await _httpClient.PostAsync("https://api.resend.com/emails", content);
            
            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation(" Email enviado exitosamente a {to}. Respuesta: {response}", to, responseContent);
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError(" Error enviando email a {to}. Status: {status}, Error: {error}", 
                    to, response.StatusCode, errorContent);
                throw new InvalidOperationException($"Error enviando email: {response.StatusCode} - {errorContent}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, " Excepción enviando email a {to}", to);
            throw;
        }
    }

    public async Task SendReservationConfirmationAsync(string userEmail, string userName, string roomName, string roomLocation, DateTime start, DateTime end)
    {
        var subject = " Confirmación de Reserva - Sistema de Salas";
        var body = $@"
            <div style=""font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; background-color: #f8f9fa;"">
                <div style=""background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; border-radius: 10px; text-align: center;"">
                    <h1 style=""margin: 0; font-size: 28px;""> ¡Reserva Confirmada!</h1>
                </div>
                
                <div style=""background: white; padding: 30px; border-radius: 10px; margin-top: 20px; box-shadow: 0 2px 10px rgba(0,0,0,0.1);"">
                    <p style=""font-size: 18px; color: #333; margin-bottom: 20px;"">Hola <strong>{userName}</strong>,</p>
                    
                    <p style=""color: #666; line-height: 1.6;"">Tu reserva ha sido confirmada exitosamente. Aquí tienes los detalles:</p>
                    
                    <div style=""background: #f8f9fa; padding: 20px; border-radius: 8px; margin: 20px 0;"">
                        <h3 style=""color: #333; margin-top: 0;""> Detalles de la Reserva</h3>
                        <ul style=""color: #555; line-height: 1.8;"">
                            <li><strong>Sala:</strong> {roomName}</li>
                            <li><strong>Ubicación:</strong> {roomLocation}</li>
                            <li><strong> Fecha de inicio:</strong> {start:dddd, dd/MM/yyyy 'a las' HH:mm}</li>
                            <li><strong> Fecha de fin:</strong> {end:dddd, dd/MM/yyyy 'a las' HH:mm}</li>
                            <li><strong> Duración:</strong> {(end - start).TotalHours:F1} horas</li>
                            <li><strong> Estado:</strong> Activa</li>
                        </ul>
                    </div>
                    
                    <div style=""background: #e8f5e8; border-left: 4px solid #28a745; padding: 15px; margin: 20px 0;"">
                        <p style=""margin: 0; color: #155724; font-weight: bold;"">✅ Tu reserva está activa y lista para usar</p>
                    </div>
                    
                    <p style=""color: #666; line-height: 1.6;"">Si necesitas cancelar o modificar tu reserva, puedes hacerlo desde el sistema.</p>
                    
                    <div style=""text-align: center; margin-top: 30px; padding-top: 20px; border-top: 1px solid #eee;"">
                        <p style=""color: #999; margin: 0;"">Gracias por usar nuestro sistema de reservas</p>
                        <p style=""color: #999; margin: 5px 0 0 0;""> <strong>Equipo de Salas</strong></p>
                    </div>
                </div>
            </div>";

        await SendEmailAsync(userEmail, subject, body);
    }

    public async Task SendReservationCancellationAsync(string userEmail, string userName, string roomName, string roomLocation, DateTime start, DateTime end)
    {
        var subject = " Cancelación de Reserva - Sistema de Salas";
        var body = $@"
            <div style=""font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; background-color: #f8f9fa;"">
                <div style=""background: linear-gradient(135deg, #ff6b6b 0%, #ee5a24 100%); color: white; padding: 30px; border-radius: 10px; text-align: center;"">
                    <h1 style=""margin: 0; font-size: 28px;""> Reserva Cancelada</h1>
                </div>
                
                <div style=""background: white; padding: 30px; border-radius: 10px; margin-top: 20px; box-shadow: 0 2px 10px rgba(0,0,0,0.1);"">
                    <p style=""font-size: 18px; color: #333; margin-bottom: 20px;"">Hola <strong>{userName}</strong>,</p>
                    
                    <p style=""color: #666; line-height: 1.6;"">Tu reserva ha sido cancelada. Aquí tienes los detalles de la reserva cancelada:</p>
                    
                    <div style=""background: #fff3cd; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #ffc107;"">
                        <h3 style=""color: #856404; margin-top: 0;""> Reserva Cancelada</h3>
                        <ul style=""color: #856404; line-height: 1.8;"">
                            <li><strong> Sala:</strong> {roomName}</li>
                            <li><strong>Ubicación:</strong> {roomLocation}</li>
                            <li><strong> Fecha de inicio:</strong> {start:dddd, dd/MM/yyyy 'a las' HH:mm}</li>
                            <li><strong> Fecha de fin:</strong> {end:dddd, dd/MM/yyyy 'a las' HH:mm}</li>
                            <li><strong> Duración:</strong> {(end - start).TotalHours:F1} horas</li>
                        </ul>
                    </div>
                    
                    <div style=""background: #f8d7da; border-left: 4px solid #dc3545; padding: 15px; margin: 20px 0;"">
                        <p style=""margin: 0; color: #721c24; font-weight: bold;""> Esta reserva ya no está activa</p>
                    </div>
                    
                    <p style=""color: #666; line-height: 1.6;"">Si tienes alguna pregunta o necesitas hacer una nueva reserva, no dudes en contactarnos.</p>
                    
                    <div style=""text-align: center; margin-top: 30px; padding-top: 20px; border-top: 1px solid #eee;"">
                        <p style=""color: #999; margin: 0;"">Gracias por usar nuestro sistema de reservas</p>
                        <p style=""color: #999; margin: 5px 0 0 0;""> <strong>Equipo de Salas</strong></p>
                    </div>
                </div>
            </div>";

        await SendEmailAsync(userEmail, subject, body);
    }
}
