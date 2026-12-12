using Microsoft.Extensions.Logging;
using RecipeExtractor.Modules.Notifications.Contracts;

namespace RecipeExtractor.Modules.Notifications.Delivery;

/// <summary>Writes notifications to the log. Replaced by ntfy delivery in the notifications milestone.</summary>
internal sealed partial class LoggingNotifier(ILogger<LoggingNotifier> logger) : INotifier
{
    public Task NotifyAsync(Notification notification, CancellationToken cancellationToken)
    {
        LogNotification(notification.Title, notification.Message);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Notification: {Title} - {Message}")]
    private partial void LogNotification(string title, string message);
}
