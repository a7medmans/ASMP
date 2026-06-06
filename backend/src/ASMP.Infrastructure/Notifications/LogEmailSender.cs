using ASMP.Application.Abstractions.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ASMP.Infrastructure.Notifications;

internal sealed class LogEmailSender(ILogger<LogEmailSender> log, IConfiguration config) : IEmailSender
{
    public Task<bool> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var enabled = config.GetValue("Notifications:Email:Enabled", false);
        if (!enabled)
        {
            log.LogInformation("[Email:DEV] To={To} Subject={Subject}\n{Body}", message.To, message.Subject, message.Body);
            return Task.FromResult(true);
        }

        log.LogWarning("Email enabled in config but SMTP not configured — logged only. To={To}", message.To);
        log.LogInformation("[Email] {Subject}: {Body}", message.Subject, message.Body);
        return Task.FromResult(true);
    }
}
