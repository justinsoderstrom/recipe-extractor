namespace RecipeExtractor.Modules.Notifications.Contracts;

/// <summary>Sends a push notification to the household's phones.</summary>
public interface INotifier
{
    Task NotifyAsync(Notification notification, CancellationToken cancellationToken);
}

/// <param name="ClickUrl">Opened when the notification is tapped, e.g. the recipe PDF.</param>
public sealed record Notification(string Title, string Message, Uri? ClickUrl = null);
