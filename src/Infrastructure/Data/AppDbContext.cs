using Application.Entities;
using Application.Interfaces;
using Application.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<NotificationEntity> Notifications => Set<NotificationEntity>();
    public DbSet<SendingIdentityEntity> SendingIdentities => Set<SendingIdentityEntity>();
    public DbSet<EmailDeliveryEventEntity> EmailDeliveryEvents => Set<EmailDeliveryEventEntity>();
    public DbSet<EmailSuppressionEntity> EmailSuppressions => Set<EmailSuppressionEntity>();
    public DbSet<EmailMessageEntity> EmailMessages => Set<EmailMessageEntity>();
    public DbSet<EmailNotificationEntity> EmailNotifications => Set<EmailNotificationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── Notifications ──────────────────────────────────────────────────────
        modelBuilder.Entity<NotificationEntity>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.NotificationId);
            e.Property(x => x.NotificationId).HasColumnName("notification_id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.ApplicationId).HasColumnName("application_id");
            e.Property(x => x.ExternalTenantId).HasColumnName("external_tenant_id");
            e.Property(x => x.Subject).HasColumnName("subject");
            e.Property(x => x.Body).HasColumnName("body");
            e.Property(x => x.SendingIdentityId).HasColumnName("sending_identity_id");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
            e.HasIndex(x => x.ApplicationId).HasDatabaseName("ix_notifications_application_id");
        });

        // ── SendingIdentities ──────────────────────────────────────────────────
        modelBuilder.Entity<SendingIdentityEntity>(e =>
        {
            e.ToTable("sending_identities");
            e.HasKey(x => x.SendingIdentityId);
            e.Property(x => x.SendingIdentityId).HasColumnName("sending_identity_id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.ApplicationId).HasColumnName("application_id");
            e.Property(x => x.ExternalTenantId).HasColumnName("external_tenant_id");
            e.Property(x => x.Type).HasColumnName("type").HasConversion<string>();
            e.Property(x => x.Address).HasColumnName("address");
            e.Property(x => x.DisplayName).HasColumnName("display_name");
            e.Property(x => x.VerificationStatus).HasColumnName("verification_status").HasConversion<string>();
            e.Property(x => x.RestrictionType).HasColumnName("restriction_type").HasConversion<string>();
            e.Property(x => x.Allowlist).HasColumnName("allowlist").HasColumnType("text[]");
            e.Property(x => x.Blocklist).HasColumnName("blocklist").HasColumnType("text[]");
            e.Property(x => x.OwnerId).HasColumnName("owner_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
            e.HasIndex(x => x.ApplicationId).HasDatabaseName("ix_sending_identities_application_id");
        });

        // ── EmailDeliveryEvents ────────────────────────────────────────────────
        modelBuilder.Entity<EmailDeliveryEventEntity>(e =>
        {
            e.ToTable("email_delivery_events");
            e.HasKey(x => x.EmailDeliveryEventId);
            e.Property(x => x.EmailDeliveryEventId).HasColumnName("email_delivery_event_id").ValueGeneratedNever();
            e.Property(x => x.EmailMessageId).HasColumnName("email_message_id");
            e.Property(x => x.EventTime).HasColumnName("event_time").HasColumnType("timestamptz");
            e.Property(x => x.EventType).HasColumnName("event_type").HasConversion<string>();
            e.Property(x => x.EventTypeRaw).HasColumnName("event_type_raw");
            e.Property(x => x.BounceType).HasColumnName("bounce_type");
            e.Property(x => x.BounceSubType).HasColumnName("bounce_sub_type");
            e.Property(x => x.BounceStatusCode).HasColumnName("bounce_status_code");
            e.Property(x => x.BounceDiagnosticCode).HasColumnName("bounce_diagnostic_code");
            e.Property(x => x.ComplaintType).HasColumnName("complaint_type");
            e.Property(x => x.DelayType).HasColumnName("delay_type");
            e.Property(x => x.ErrorCode).HasColumnName("error_code");
            e.Property(x => x.ApplicationId).HasColumnName("application_id");
            e.Property(x => x.ExternalTenantId).HasColumnName("external_tenant_id");
            e.Property(x => x.CreateDatetime).HasColumnName("create_datetime").HasColumnType("timestamptz");
            e.HasIndex(x => x.ApplicationId).HasDatabaseName("ix_email_delivery_events_application_id");
            e.HasIndex(x => x.EmailMessageId).HasDatabaseName("ix_email_delivery_events_email_message_id");
        });

        // ── EmailSuppressions ──────────────────────────────────────────────────
        modelBuilder.Entity<EmailSuppressionEntity>(e =>
        {
            e.ToTable("email_suppressions");
            e.HasKey(x => x.EmailSuppressionId);
            e.Property(x => x.EmailSuppressionId).HasColumnName("email_suppression_id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.EmailAddress).HasColumnName("email_address").IsRequired();
            e.Property(x => x.Reason).HasColumnName("reason").HasConversion<string>();
            e.Property(x => x.ApplicationId).HasColumnName("application_id");
            e.Property(x => x.ExternalTenantId).HasColumnName("external_tenant_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
            e.HasIndex(x => x.ApplicationId).HasDatabaseName("ix_email_suppressions_application_id");
        });

        // ── EmailMessages ──────────────────────────────────────────────────────
        modelBuilder.Entity<EmailMessageEntity>(e =>
        {
            e.ToTable("email_messages");
            e.HasKey(x => x.EmailMessageId);
            e.Property(x => x.EmailMessageId).HasColumnName("email_message_id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.NotificationId).HasColumnName("notification_id");
            e.Property(x => x.FromAddress).HasColumnName("from_address");
            e.Property(x => x.ToAddress).HasColumnName("to_address");
            e.Ignore(x => x.RecipientAddress); // computed alias for ToAddress
            e.Property(x => x.ExternalUserId).HasColumnName("external_user_id");
            e.Property(x => x.MessageId).HasColumnName("message_id");
            e.Property(x => x.Subject).HasColumnName("subject");
            e.Property(x => x.Body).HasColumnName("body");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
            e.Property(x => x.StatusDateTime).HasColumnName("status_datetime").HasColumnType("timestamptz");
            e.Property(x => x.ApplicationId).HasColumnName("application_id");
            e.Property(x => x.ExternalTenantId).HasColumnName("external_tenant_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
            e.HasIndex(x => x.ApplicationId).HasDatabaseName("ix_email_messages_application_id");
            e.HasIndex(x => new { x.ApplicationId, x.ExternalTenantId, x.CreatedAt })
                .HasDatabaseName("ix_email_messages_app_tenant_created");
        });

        // ── EmailNotifications ─────────────────────────────────────────────────
        modelBuilder.Entity<EmailNotificationEntity>(e =>
        {
            e.ToTable("email_notifications");
            e.HasKey(x => x.EmailNotificationId);
            e.Property(x => x.EmailNotificationId).HasColumnName("email_notification_id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.NotificationId).HasColumnName("notification_id");
            e.Property(x => x.EmailMessageId).HasColumnName("email_message_id");
            e.Property(x => x.ToAddress).HasColumnName("to_address");
            e.Property(x => x.FromAddress).HasColumnName("from_address");
            e.Property(x => x.Subject).HasColumnName("subject");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
            e.Property(x => x.ApplicationId).HasColumnName("application_id");
            e.Property(x => x.ExternalTenantId).HasColumnName("external_tenant_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
            e.HasIndex(x => x.NotificationId).HasDatabaseName("ix_email_notifications_notification_id");
        });
    }
}
