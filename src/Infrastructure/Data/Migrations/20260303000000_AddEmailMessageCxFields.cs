using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class AddEmailMessageCxFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // CX query fields (AI-1522) — all nullable so existing rows are unaffected
        migrationBuilder.AddColumn<string>(
            name: "external_user_id",
            table: "email_messages",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "message_id",
            table: "email_messages",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "status",
            table: "email_messages",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "status_datetime",
            table: "email_messages",
            type: "timestamptz",
            nullable: true);

        // Supporting indexes for CX search query (application_id + external_tenant_id + created_at)
        migrationBuilder.CreateIndex(
            name: "ix_email_messages_application_id",
            table: "email_messages",
            column: "application_id");

        migrationBuilder.CreateIndex(
            name: "ix_email_messages_app_tenant_created",
            table: "email_messages",
            columns: new[] { "application_id", "external_tenant_id", "created_at" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_email_messages_app_tenant_created",
            table: "email_messages");

        migrationBuilder.DropIndex(
            name: "ix_email_messages_application_id",
            table: "email_messages");

        migrationBuilder.DropColumn(
            name: "status_datetime",
            table: "email_messages");

        migrationBuilder.DropColumn(
            name: "status",
            table: "email_messages");

        migrationBuilder.DropColumn(
            name: "message_id",
            table: "email_messages");

        migrationBuilder.DropColumn(
            name: "external_user_id",
            table: "email_messages");
    }
}
