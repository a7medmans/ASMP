namespace ASMP.Application.Abstractions.Notifications;

public sealed record EmailMessage(string To, string Subject, string Body, bool IsHtml = false);

public interface IEmailSender
{
    Task<bool> SendAsync(EmailMessage message, CancellationToken ct = default);
}

public sealed record WhatsAppMessage(string ToPhone, string Body);

public interface IWhatsAppSender
{
    Task<(bool Success, string? ProviderRef, string? Error)> SendAsync(WhatsAppMessage message, CancellationToken ct = default);
}
