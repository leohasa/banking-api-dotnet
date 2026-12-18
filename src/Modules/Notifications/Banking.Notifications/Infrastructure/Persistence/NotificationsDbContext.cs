using Banking.Notifications.Domain;
using Banking.Shared.Infrastructure.Events;
using Banking.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Banking.Notifications.Infrastructure.Persistence;

internal sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options, AfterCommitEvents afterCommit)
    : ModuleDbContext(options, afterCommit)
{
    public DbSet<NotificationRecord> Notifications => Set<NotificationRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NotificationRecord>(notification =>
        {
            notification.ToTable("notifications");
            notification.HasKey(n => n.Id);
            notification.Property(n => n.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            notification.Property(n => n.Recipient).HasColumnName("recipient").HasMaxLength(254);
            notification.Property(n => n.Kind).HasColumnName("kind").HasMaxLength(30);
            notification.Property(n => n.Status).HasColumnName("status").HasMaxLength(10)
                .HasConversion(s => StatusColumn.ToColumn(s), v => StatusColumn.FromColumn(v));
            notification.Property(n => n.Attempts).HasColumnName("attempts");
            notification.Property(n => n.CreatedAt).HasColumnName("created_at");
        });
    }

    /// <summary>The column keeps the values of the Java reference schema (check constraint).</summary>
    private static class StatusColumn
    {
        public static string ToColumn(NotificationStatus status) => status switch
        {
            NotificationStatus.Pending => "PENDIENTE",
            NotificationStatus.Sent => "ENVIADA",
            NotificationStatus.Failed => "FALLIDA",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
        };

        public static NotificationStatus FromColumn(string value) => value switch
        {
            "PENDIENTE" => NotificationStatus.Pending,
            "ENVIADA" => NotificationStatus.Sent,
            "FALLIDA" => NotificationStatus.Failed,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
        };
    }
}
