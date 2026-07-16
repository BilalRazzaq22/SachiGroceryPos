using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace POSModern.Api.Services;

public class EmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    /// <summary>Sends an HTML email. Returns false (and logs) when SMTP is not configured
    /// or sending fails, so callers can degrade gracefully.</summary>
    public async Task<bool> SendAsync(string toEmail, string subject, string htmlBody)
    {
        var smtp = _config.GetSection("Smtp");
        var host = smtp["Host"];
        var user = smtp["Username"];
        var pass = smtp["Password"];

        // Not yet configured (placeholders still present) → skip sending, degrade gracefully.
        var placeholder = new[] { host, user, pass }
            .Any(v => string.IsNullOrWhiteSpace(v) || v!.Contains("YOUR_", StringComparison.OrdinalIgnoreCase));
        if (placeholder)
        {
            _logger.LogWarning("SMTP not configured — email to {Email} was not sent (subject: {Subject}).", toEmail, subject);
            return false;
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(smtp["FromName"] ?? "POSModern", smtp["FromEmail"] ?? user));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient();
            var port = int.TryParse(smtp["Port"], out var p) ? p : 587;
            var startTls = !bool.TryParse(smtp["EnableStartTls"], out var s) || s; // default true
            await client.ConnectAsync(host, port, startTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto);
            await client.AuthenticateAsync(user, pass);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
            _logger.LogInformation("Email sent to {Email} (subject: {Subject}).", toEmail, subject);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {Email}.", toEmail);
            return false;
        }
    }
}
