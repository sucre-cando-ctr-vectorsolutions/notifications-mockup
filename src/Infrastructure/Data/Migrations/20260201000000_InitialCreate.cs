using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "notifications",
            columns: table => new
            {
                notification_id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                application_id = table.Column<Guid>(type: "uuid", nullable: false),
                external_tenant_id = table.Column<string>(type: "text", nullable: true),
                subject = table.Column<string>(type: "text", nullable: true),
                body = table.Column<string>(type: "text", nullable: true),
                sending_identity_id = table.Column<Guid>(type: "uuid", nullable: true),
                status = table.Column<string>(type: "text", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_notifications", x => x.notification_id);
            });

        migrationBuilder.CreateTable(
            name: "sending_identities",
            columns: table => new
            {
                sending_identity_id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                application_id = table.Column<Guid>(type: "uuid", nullable: false),
                external_tenant_id = table.Column<string>(type: "text", nullable: true),
                type = table.Column<string>(type: "text", nullable: true),
                address = table.Column<string>(type: "text", nullable: true),
                display_name = table.Column<string>(type: "text", nullable: true),
                verification_status = table.Column<string>(type: "text", nullable: true),
                restriction_type = table.Column<string>(type: "text", nullable: true),
                allowlist = table.Column<string[]>(type: "text[]", nullable: true),
                blocklist = table.Column<string[]>(type: "text[]", nullable: true),
                owner_id = table.Column<string>(type: "text", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_sending_identities", x => x.sending_identity_id);
            });

        migrationBuilder.CreateTable(
            name: "email_suppressions",
            columns: table => new
            {
                email_suppression_id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                email_address = table.Column<string>(type: "text", nullable: false),
                reason = table.Column<string>(type: "text", nullable: true),
                application_id = table.Column<Guid>(type: "uuid", nullable: false),
                external_tenant_id = table.Column<string>(type: "text", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_email_suppressions", x => x.email_suppression_id);
            });

        migrationBuilder.CreateTable(
            name: "email_messages",
            columns: table => new
            {
                email_message_id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                notification_id = table.Column<Guid>(type: "uuid", nullable: true),
                from_address = table.Column<string>(type: "text", nullable: true),
                to_address = table.Column<string>(type: "text", nullable: true),
                subject = table.Column<string>(type: "text", nullable: true),
                body = table.Column<string>(type: "text", nullable: true),
                application_id = table.Column<Guid>(type: "uuid", nullable: false),
                external_tenant_id = table.Column<string>(type: "text", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_email_messages", x => x.email_message_id);
            });

        migrationBuilder.CreateTable(
            name: "email_notifications",
            columns: table => new
            {
                email_notification_id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                notification_id = table.Column<Guid>(type: "uuid", nullable: false),
                email_message_id = table.Column<Guid>(type: "uuid", nullable: true),
                to_address = table.Column<string>(type: "text", nullable: true),
                from_address = table.Column<string>(type: "text", nullable: true),
                subject = table.Column<string>(type: "text", nullable: true),
                status = table.Column<string>(type: "text", nullable: true),
                application_id = table.Column<Guid>(type: "uuid", nullable: false),
                external_tenant_id = table.Column<string>(type: "text", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_email_notifications", x => x.email_notification_id);
            });

        migrationBuilder.CreateTable(
            name: "email_delivery_events",
            columns: table => new
            {
                email_delivery_event_id = table.Column<Guid>(type: "uuid", nullable: false),
                email_message_id = table.Column<Guid>(type: "uuid", nullable: true),
                event_time = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                event_type = table.Column<string>(type: "text", nullable: true),
                event_type_raw = table.Column<string>(type: "text", nullable: true),
                bounce_type = table.Column<string>(type: "text", nullable: true),
                bounce_sub_type = table.Column<string>(type: "text", nullable: true),
                bounce_status_code = table.Column<string>(type: "text", nullable: true),
                bounce_diagnostic_code = table.Column<string>(type: "text", nullable: true),
                complaint_type = table.Column<string>(type: "text", nullable: true),
                delay_type = table.Column<string>(type: "text", nullable: true),
                error_code = table.Column<string>(type: "text", nullable: true),
                application_id = table.Column<Guid>(type: "uuid", nullable: false),
                external_tenant_id = table.Column<string>(type: "text", nullable: true),
                create_datetime = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_email_delivery_events", x => x.email_delivery_event_id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_notifications_application_id",
            table: "notifications",
            column: "application_id");

        migrationBuilder.CreateIndex(
            name: "ix_sending_identities_application_id",
            table: "sending_identities",
            column: "application_id");

        migrationBuilder.CreateIndex(
            name: "ix_email_suppressions_application_id",
            table: "email_suppressions",
            column: "application_id");

        migrationBuilder.CreateIndex(
            name: "ix_email_notifications_notification_id",
            table: "email_notifications",
            column: "notification_id");

        migrationBuilder.CreateIndex(
            name: "ix_email_delivery_events_application_id",
            table: "email_delivery_events",
            column: "application_id");

        migrationBuilder.CreateIndex(
            name: "ix_email_delivery_events_email_message_id",
            table: "email_delivery_events",
            column: "email_message_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "email_delivery_events");
        migrationBuilder.DropTable(name: "email_notifications");
        migrationBuilder.DropTable(name: "email_messages");
        migrationBuilder.DropTable(name: "email_suppressions");
        migrationBuilder.DropTable(name: "sending_identities");
        migrationBuilder.DropTable(name: "notifications");
    }
}
