using Api.GraphQL;
using Api.Middleware;
using Application.Entities;
using Application.Inputs;
using Application.Models;
using Application.Services;
using HotChocolate;
using HotChocolate.AspNetCore;
using Infrastructure.Data;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── SDL schema ────────────────────────────────────────────────────────────────
// Loaded from an embedded resource so it is always present regardless of the
// working directory or publish-output configuration (no loose file required).
using var schemaStream = typeof(Program).Assembly
    .GetManifestResourceStream("schema.gql")
    ?? throw new InvalidOperationException(
        "Embedded resource 'schema.gql' not found. " +
        "Ensure data/schema.gql is listed as EmbeddedResource in Api.csproj.");
var schemaSdl = new StreamReader(schemaStream).ReadToEnd();

// ── Configuration ─────────────────────────────────────────────────────────────
// docker-compose passes .env values as environment variables;
// ASP.NET Core reads them automatically via AddEnvironmentVariables().
builder.Configuration.AddEnvironmentVariables();

// ── Database ──────────────────────────────────────────────────────────────────
var connectionString = BuildConnectionString(builder.Configuration);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// ── Application services ──────────────────────────────────────────────────────
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ISendingIdentityService, SendingIdentityService>();
builder.Services.AddScoped<IEmailDeliveryEventService, EmailDeliveryEventService>();

// ── Controllers (REST import endpoint) ───────────────────────────────────────
builder.Services.AddControllers();

// ── GraphQL (HotChocolate SDL-first) ─────────────────────────────────────────
//
// Design:
//   • Enum and input types are registered explicitly with AddEnumType<T>() /
//     AddInputObjectType<T>() BEFORE AddDocumentFromFile. This prevents HC 13
//     from auto-creating duplicate types when it scans resolver/entity CLR types,
//     which would conflict with any SDL definitions of the same name.
//   • AddDocumentFromFile loads schema.gql for output object types and operations.
//     The SDL only references (not defines) enums and input types.
//   • BindRuntimeType<T>("TypeName") maps SDL output types to C# classes,
//     enabling union member resolution.
//   • AddTypeExtension<T> wires resolver classes via [ExtendObjectType].
//
builder.Services
    .AddGraphQLServer()

    // ── Enum types ────────────────────────────────────────────────────────────
    // AddEnumType<T>  — registers the HC type (no SDL definition needed)
    // BindRuntimeType — maps CLR type → HC type name so method binding works
    .AddEnumType<EmailStatus>()                .BindRuntimeType<EmailStatus>("EmailStatus")
    .AddEnumType<NotificationErrorCodes>()     .BindRuntimeType<NotificationErrorCodes>("NotificationErrorCodes")
    .AddEnumType<EmailSuppressionReason>()     .BindRuntimeType<EmailSuppressionReason>("EmailSuppressionReason")
    .AddEnumType<NotificationsOrderByFields>() .BindRuntimeType<NotificationsOrderByFields>("NotificationsOrderByFields")
    .AddEnumType<OrderByDirections>()          .BindRuntimeType<OrderByDirections>("OrderByDirections")
    .AddEnumType<VerificationStatus>()         .BindRuntimeType<VerificationStatus>("VerificationStatus")
    .AddEnumType<SendingIdentityRestrictionType>() .BindRuntimeType<SendingIdentityRestrictionType>("SendingIdentityRestrictionType")
    .AddEnumType<SendingIdentityType>()        .BindRuntimeType<SendingIdentityType>("SendingIdentityType")

    // ── Input types ───────────────────────────────────────────────────────────
    .AddInputObjectType<NotificationFilterInput>()              .BindRuntimeType<NotificationFilterInput>("NotificationFilterInput")
    .AddInputObjectType<SendingIdentityFilterInput>()           .BindRuntimeType<SendingIdentityFilterInput>("SendingIdentityFilterInput")
    .AddInputObjectType<SendingIdentityInput>()                 .BindRuntimeType<SendingIdentityInput>("SendingIdentityInput")
    .AddInputObjectType<UpdateSendingIdentityRestrictionsInput>() .BindRuntimeType<UpdateSendingIdentityRestrictionsInput>("UpdateSendingIdentityRestrictionsInput")
    .AddInputObjectType<UpdateSendingIdentityOwnershipInput>()  .BindRuntimeType<UpdateSendingIdentityOwnershipInput>("UpdateSendingIdentityOwnershipInput")
    .AddInputObjectType<SendEmailNotificationInput>()           .BindRuntimeType<SendEmailNotificationInput>("SendEmailNotificationInput")

    // ── SDL document (output types + root operations) ─────────────────────────
    .AddDocumentFromString(schemaSdl)

    // ── Output types → C# runtime types ──────────────────────────────────────
    .BindRuntimeType<NotificationEntity>("Notification")
    .BindRuntimeType<SendingIdentityEntity>("SendingIdentity")
    .BindRuntimeType<EmailDeliveryEventEntity>("EmailDeliveryEvent")
    .BindRuntimeType<EmailSuppressionEntity>("EmailSuppression")
    .BindRuntimeType<EmailNotificationEntity>("EmailNotification")
    .BindRuntimeType<DeleteSendingIdentityModel>("DeleteSendingIdentity")
    .BindRuntimeType<SendNotificationErrorModel>("SendNotificationError")

    // ── Union type interfaces → SDL union type names ───────────────────────
    // These marker interfaces are used as resolver return types so HC can look
    // up the existing SDL union type at schema-build time (avoids auto-creation
    // conflicts that happen with object? return types).
    .BindRuntimeType<ISendingIdentityResult>("SendingIdentityResult")
    .BindRuntimeType<IDeleteSendingIdentityResult>("DeleteSendingIdentityResult")
    .BindRuntimeType<IEmailNotificationResult>("EmailNotificationResult")

    // ── Resolver classes ──────────────────────────────────────────────────────
    .AddTypeExtension<QueryResolvers>()
    .AddTypeExtension<MutationResolvers>()

    // ── Request options ───────────────────────────────────────────────────────
    .ModifyRequestOptions(o =>
    {
        o.IncludeExceptionDetails = builder.Environment.IsDevelopment();
    });

// ── Health check ──────────────────────────────────────────────────────────────
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>();

// ─────────────────────────────────────────────────────────────────────────────
var app = builder.Build();

// ── Auto-migrate on startup ───────────────────────────────────────────────────
await ApplyMigrationsAsync(app);

// ── Middleware pipeline ───────────────────────────────────────────────────────
app.UseHealthChecks("/healthz");

// API key enforcement — must be registered before routing/controllers
app.UseMiddleware<ApiKeyMiddleware>();

app.UseRouting();
app.MapControllers();
app.MapGraphQL("/graphql");

app.Run();

// ─────────────────────────────────────────────────────────────────────────────
// Helpers
// ─────────────────────────────────────────────────────────────────────────────

static string BuildConnectionString(IConfiguration cfg)
{
    var host     = cfg["DB_HOST"]            ?? "localhost";
    var port     = cfg["DB_PORT"]            ?? "5432";
    var db       = cfg["POSTGRES_DB"]        ?? "notifications";
    var user     = cfg["POSTGRES_USER"]      ?? "postgres";
    var password = cfg["POSTGRES_PASSWORD"]  ?? "postgres";
    return $"Host={host};Port={port};Database={db};Username={user};Password={password};Pooling=true;";
}

static async Task ApplyMigrationsAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db     = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();
    try
    {
        logger.LogInformation("Applying EF Core migrations...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Migrations applied successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Migration failed — application will exit.");
        throw;
    }
}

// Expose Program for WebApplicationFactory in integration tests
public partial class Program { }
