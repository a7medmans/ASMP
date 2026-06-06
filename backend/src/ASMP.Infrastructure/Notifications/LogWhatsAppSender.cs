using ASMP.Application.Abstractions.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ASMP.Infrastructure.Notifications;

internal sealed class LogWhatsAppSender(ILogger<LogWhatsAppSender> log, IConfiguration config) : IWhatsAppSender
{
    public Task<(bool Success, string? ProviderRef, string? Error)> SendAsync(WhatsAppMessage message, CancellationToken ct = default)
    {
        var enabled = config.GetValue("Notifications:WhatsApp:Enabled", false);
        if (!enabled)
        {
            log.LogInformation("[WhatsApp:DEV] To={Phone}\n{Body}", message.ToPhone, message.Body);
            return Task.FromResult<(bool, string?, string?)>((true, $"dev-{Guid.NewGuid():N}", null));
        }

        log.LogWarning("WhatsApp enabled but provider not wired — message logged. To={Phone}", message.ToPhone);
        return Task.FromResult<(bool, string?, string?)>((true, $"stub-{Guid.NewGuid():N}", null));
    }
}
