namespace Miyar.Application.Abstractions;

/// <summary>One transactional message. The sender fills in the from-address from the saved settings.</summary>
public record EmailMessage(string To, string Subject, string HtmlBody, string? TextBody = null);

/// <summary>
/// Sends email through whatever the administrator configured. Implementations read the settings
/// at send time, so changing them in the settings screen takes effect without a restart.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
