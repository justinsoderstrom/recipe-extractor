using Microsoft.Extensions.DependencyInjection;
using RecipeExtractor.Modules.Notifications.Contracts;
using RecipeExtractor.Modules.Notifications.Delivery;

namespace RecipeExtractor.Modules.Notifications;

/// <summary>Notifications module: tells people when a job finishes (ntfy push, later).</summary>
public static class NotificationsModule
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        services.AddSingleton<INotifier, LoggingNotifier>();
        return services;
    }
}
