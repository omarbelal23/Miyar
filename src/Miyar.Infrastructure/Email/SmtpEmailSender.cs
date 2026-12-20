using System.Net;
using System.Net.Mail;
using System.Text;
using Miyar.Application.Abstractions;
using Miyar.Application.Settings;

namespace Miyar.Infrastructure.Email;

/// <summary>
/// Sends through the administrator's SMTP server using System.Net.Mail, so the host needs no extra
/// package. Settings are read per message: a change in the settings screen applies immediately.
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly ISmtpSettingsStore _store;

    public SmtpEmailSender(ISmtpSettingsStore store)
    {
        _store = store;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var config = await _store.GetAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(config.Host))
        {
            throw new InvalidOperationException("smtp.notConfigured");
        }

        if (string.IsNullOrWhiteSpace(config.FromAddress))
        {
            throw new InvalidOperationException("smtp.fromRequired");
        }

        using var client = new SmtpClient(config.Host, config.Port)
        {
            EnableSsl = !string.Equals(config.Security, "None", StringComparison.OrdinalIgnoreCase),
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 20000
        };

        if (!string.IsNullOrWhiteSpace(config.UserName))
        {
            client.Credentials = new NetworkCredential(config.UserName, config.Password);
        }

        using var mail = new MailMessage
        {
            From = new MailAddress(config.FromAddress, config.FromName, Encoding.UTF8),
            Subject = message.Subject,
            SubjectEncoding = Encoding.UTF8,
            Body = message.HtmlBody,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = true
        };

        mail.To.Add(message.To);

        if (!string.IsNullOrWhiteSpace(message.TextBody))
        {
            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.TextBody, Encoding.UTF8, "text/plain"));
        }

        try
        {
            await client.SendMailAsync(mail, cancellationToken);
        }
        catch (Exception ex)
        {
            // The outer message is always "Failure sending mail"; the useful part is the inner
            // one, which carries the server's own words (a rejected password, a closed port).
            var detail = ex.InnerException?.Message ?? ex.Message;
            throw new InvalidOperationException($"smtp.sendFailed: {detail}", ex);
        }
    }
}
