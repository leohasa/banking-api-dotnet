using Banking.Accounts.Contracts;
using Banking.Customers.Contracts;
using Banking.Notifications.Core.Events;
using Banking.Notifications.Core.Ports.Out;
using Banking.Notifications.Infrastructure.Email;
using Banking.Notifications.Infrastructure.Persistence;
using Banking.Shared.Events;
using Banking.Shared.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Banking.Notifications;

public static class NotificationsModule
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        services.AddModuleDbContext<NotificationsDbContext>();
        services.AddScoped<INotificationRepository, NotificationPersistenceAdapter>();
        services.AddOptions<EmailOptions>().BindConfiguration(EmailOptions.Section);
        services.AddSingleton<IEmailSender, ConsoleEmailSender>();
        services.AddScoped<IEventListener<CustomerRegistered>, NotificationListeners>();
        services.AddScoped<IEventListener<TransferCompleted>, NotificationListeners>();
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }
}
