using System.Net;
using System.Net.Mail;

namespace Cartificial.Web.Services;

public class EmailService
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, IWebHostEnvironment environment, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    // Returns false if the email could not be sent.
    public async Task<bool> SendAsync(string to, string subject, string body)
    {
        // These two are in user-secrets, never in a committed file.
        var username = _configuration["Email:Username"];
        var password = _configuration["Email:Password"];

        // The demo accounts have invented addresses: customers at example.com, the administrator
        // at cartificial.example. Nobody can read those emails.
        var isDemoAddress = to.EndsWith("@example.com", StringComparison.OrdinalIgnoreCase)
            || to.EndsWith(".example", StringComparison.OrdinalIgnoreCase);

        if (isDemoAddress || string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            if (_environment.IsDevelopment())
            {
                // Show the email in the terminal instead.
                _logger.LogWarning("Not sent as a real email. Message for {To}:\n{Body}", to, body);
                return true;
            }
            _logger.LogError("Not sent: a demo address, or Email:Username or Email:Password is missing.");
            return false;
        }

        try
        {
            using var client = new SmtpClient(_configuration["Email:Host"], _configuration.GetValue<int>("Email:Port"));
            client.EnableSsl = _configuration.GetValue<bool>("Email:EnableSsl");
            client.Credentials = new NetworkCredential(username, password);

            using var message = new MailMessage(new MailAddress(username, "Cartificial"), new MailAddress(to));
            message.Subject = subject;
            message.Body = body;

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await client.SendMailAsync(message, timeout.Token);
            return true;
        }
        catch (Exception ex) when (ex is SmtpException or FormatException or OperationCanceledException)
        {
            _logger.LogError(ex, "An email could not be sent."); // no code and no password in the log
            return false;
        }
    }
}
