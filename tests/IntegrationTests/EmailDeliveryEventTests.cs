using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Xunit;

namespace IntegrationTests;

/// <summary>
/// Integration tests that spin up a real PostgreSQL container via Testcontainers,
/// import CSV rows via the REST endpoint, then assert GraphQL returns the right data.
/// </summary>
public class EmailDeliveryEventTests : IAsyncLifetime
{
    // ── Embedded mini-CSV (2 rows) ─────────────────────────────────────────────
    // event_type 5 = DELIVERYDELAY (ordinal mapping), 4 = DELIVERY
    private const string TestCsv =
        "email_delivery_event_id,email_message_id,event_time,event_type,bounce_type,bounce_sub_type," +
        "bounce_status_code,bounce_diagnostic_code,complaint_type,delay_type,error_code," +
        "application_id,external_tenant_id,create_datetime\n" +
        "a1b2c3d4-e5f6-7890-abcd-ef1234567801," +
        "b2c3d4e5-f6a7-8901-bcde-f12345678901," +
        "2026-02-01 05:11:47.938,5,,,,,,Temporary,,," +
        "c3d4e5f6-a7b8-9012-cdef-123456789012," +
        "tenant-001," +
        "2026-02-01 00:11:48.050 -0500\n" +
        "a1b2c3d4-e5f6-7890-abcd-ef1234567802," +
        "b2c3d4e5-f6a7-8901-bcde-f12345678901," +
        "2026-02-01 06:22:33.000,4,,,,,,,," +
        "c3d4e5f6-a7b8-9012-cdef-123456789012," +
        "tenant-001," +
        "2026-02-01 01:22:34.000 -0500\n";

    private const string EmailMessageId = "b2c3d4e5-f6a7-8901-bcde-f12345678901";
    private const string TestApiKey = "test-api-key-for-integration-tests";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("test_notifications")
        .WithUsername("test_user")
        .WithPassword("test_password")
        .Build();

    private WebApplicationFactory<Program>? _factory;
    private HttpClient? _client;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(host =>
            {
                host.UseEnvironment("Testing");

                host.ConfigureServices(services =>
                {
                    // Remove the real DbContext registration, replace with test container
                    services.RemoveAll<DbContextOptions<AppDbContext>>();
                    services.RemoveAll<AppDbContext>();

                    services.AddDbContext<AppDbContext>(options =>
                        options.UseNpgsql(_postgres.GetConnectionString()));

                    // Inject test API key
                    services.Configure<Microsoft.Extensions.Configuration.IConfiguration>(
                        _ => { });
                });

                host.UseSetting("GRAPHQL_API_KEY", TestApiKey);
                host.UseSetting("DB_HOST", "localhost");   // not used — we override DbContext above
            });

        _client = _factory.CreateClient();

        // Apply migrations via DbContext
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_factory is not null) await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    // ── Tests ──────────────────────────────────────────────────────────────────

    [Fact]
    public async Task ImportCsv_ThenQueryGraphQL_ReturnsTwoEvents()
    {
        // ── 1. Upload CSV ──────────────────────────────────────────────────────
        var csvContent = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(TestCsv));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        csvContent.Add(fileContent, "file", "test.csv");

        var importResp = await _client!.SendAsync(new HttpRequestMessage(
            HttpMethod.Post,
            "/api/import/email-delivery-events")
        {
            Headers = { { "x-vtp-principal", TestApiKey } },
            Content = csvContent
        });

        Assert.Equal(HttpStatusCode.OK, importResp.StatusCode);

        var importBody = await importResp.Content.ReadAsStringAsync();
        using var importDoc = JsonDocument.Parse(importBody);
        var root = importDoc.RootElement;

        Assert.Equal(2, root.GetProperty("inserted").GetInt32());
        Assert.Equal(0, root.GetProperty("updated").GetInt32());
        Assert.Equal(0, root.GetProperty("failed").GetInt32());

        // ── 2. Query GraphQL ───────────────────────────────────────────────────
        var gql = new
        {
            query = @"
                query($msgId: ID!) {
                    emailDeliveryEvents(emailMessageId: $msgId) {
                        emailDeliveryEventId
                        eventType
                        eventTime
                        applicationId
                    }
                }",
            variables = new { msgId = EmailMessageId }
        };

        var gqlReq = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Headers = { { "x-vtp-principal", TestApiKey } },
            Content = new StringContent(
                JsonSerializer.Serialize(gql),
                Encoding.UTF8,
                "application/json")
        };

        var gqlResp = await _client.SendAsync(gqlReq);
        Assert.Equal(HttpStatusCode.OK, gqlResp.StatusCode);

        var gqlBody = await gqlResp.Content.ReadAsStringAsync();
        using var gqlDoc = JsonDocument.Parse(gqlBody);

        Assert.False(gqlDoc.RootElement.TryGetProperty("errors", out _),
            $"GraphQL returned errors: {gqlBody}");

        var events = gqlDoc.RootElement
            .GetProperty("data")
            .GetProperty("emailDeliveryEvents");

        Assert.Equal(JsonValueKind.Array, events.ValueKind);
        Assert.Equal(2, events.GetArrayLength());

        // ── 3. Assert event_type ordinal mapping (5 → DELIVERYDELAY) ──────────
        var eventTypes = events.EnumerateArray()
            .Select(e => e.GetProperty("eventType").GetString())
            .OrderBy(x => x)
            .ToList();

        Assert.Contains("DELIVERY", eventTypes);
        Assert.Contains("DELIVERYDELAY", eventTypes);
    }

    [Fact]
    public async Task MissingApiKey_Returns401()
    {
        var resp = await _client!.PostAsync(
            "/graphql",
            new StringContent(
                """{"query":"{ __typename }"}""",
                Encoding.UTF8,
                "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task ImportCsv_Upsert_UpdatesExistingRow()
    {
        // First import
        await ImportCsvInternal(TestCsv);

        // Second import of same data — should update, not insert
        var importResp = await ImportCsvInternal(TestCsv);
        var root = importResp.RootElement;

        Assert.Equal(0, root.GetProperty("inserted").GetInt32());
        Assert.Equal(2, root.GetProperty("updated").GetInt32());
        Assert.Equal(0, root.GetProperty("failed").GetInt32());
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    private async Task<JsonDocument> ImportCsvInternal(string csv)
    {
        var csvContent = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(csv));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        csvContent.Add(fileContent, "file", "test.csv");

        var resp = await _client!.SendAsync(new HttpRequestMessage(
            HttpMethod.Post,
            "/api/import/email-delivery-events")
        {
            Headers = { { "x-vtp-principal", TestApiKey } },
            Content = csvContent
        });

        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync();
        return JsonDocument.Parse(body);
    }
}
