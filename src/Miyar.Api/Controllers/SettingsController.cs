using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Settings;

namespace Miyar.Api.Controllers;

/// <summary>
/// The mail settings, for administrators only. The password is write-only: it goes in, and the
/// screen only ever learns whether one is saved.
/// </summary>
[ApiController]
[Route("api/settings")]
[Authorize(Roles = "Admin")]
public class SettingsController : ControllerBase
{
    private readonly SmtpSettingsService _service;
    private readonly ILogger<SettingsController> _logger;

    public SettingsController(SmtpSettingsService service, ILogger<SettingsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>Turns a stable code into a sentence in the interface language.</summary>
    private string Describe(string code)
    {
        var english = Request.Headers.AcceptLanguage.ToString().StartsWith("en", StringComparison.OrdinalIgnoreCase);

        var (ar, en) = code switch
        {
            "smtp.invalidPort" => ("المنفذ غير صالح: استخدم رقمًا بين 1 و 65535.", "That port is not valid. Use a number between 1 and 65535."),
            "smtp.invalidSecurity" => ("نوع التشفير غير معروف.", "That encryption type is not recognised."),
            "smtp.hostRequired" => ("اسم الخادم مطلوب عند تشغيل البريد.", "A host is required while email is switched on."),
            "smtp.invalidFromAddress" => ("عنوان المرسل غير صالح.", "The from address is not a valid email address."),
            "smtp.invalidRecipient" => ("عنوان المستلم غير صالح.", "The recipient address is not a valid email address."),
            "smtp.notConfigured" => ("لم يُضبط خادم البريد بعد. احفظ الإعدادات أولًا.", "No mail server is configured yet. Save the settings first."),
            "smtp.fromRequired" => ("عنوان المرسل مطلوب.", "A from address is required."),
            _ when code.StartsWith("smtp.sendFailed", StringComparison.Ordinal) =>
                ("تعذّر الإرسال. تحقق من الخادم والمنفذ وكلمة المرور.", "The message could not be sent. Check the host, port and password."),
            _ => ("تعذّر إكمال الطلب.", "The request could not be completed.")
        };

        return english ? en : ar;
    }

    [HttpGet("smtp")]
    public async Task<ActionResult<SmtpSettingsDto>> Get(CancellationToken cancellationToken) =>
        Ok(await _service.GetAsync(cancellationToken));

    [HttpPut("smtp")]
    public async Task<ActionResult<SmtpSettingsDto>> Update(UpdateSmtpSettingsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.UpdateAsync(request, cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { detail = Describe(ex.Message) });
        }
    }

    /// <summary>Sends a real message with the saved settings. A wrong password fails here, not in production.</summary>
    [HttpPost("smtp/test")]
    public async Task<ActionResult<object>> SendTest(SendTestEmailRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var recipient = await _service.SendTestAsync(request.To, cancellationToken);
            return Ok(new { sent = true, to = recipient });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("SMTP test send failed: {Message}", ex.Message);
            return BadRequest(new { detail = Describe(ex.Message) });
        }
    }
}
