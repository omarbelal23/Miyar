using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Miyar.Tests;

/// <summary>
/// Boots the real API (the real Program.cs, the real middleware order) against a throwaway
/// SQLite file, and checks what the pipeline adds to a response.
/// </summary>
public class MiyarApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"miyar-pipeline-{Guid.NewGuid():N}.db");

    /// <summary>
    /// Where the seeder writes the passwords it generated. In the application this file sits
    /// beside the database and is gitignored; a test points it at its own temporary file.
    /// </summary>
    public string SeedCredentialsPath { get; } =
        Path.Combine(Path.GetTempPath(), $"miyar-seed-{Guid.NewGuid():N}.txt");

    /// <summary>The generated password for a seeded account, as the seeder wrote it.</summary>
    public string SeedPassword(string email)
    {
        foreach (var line in File.ReadAllLines(SeedCredentialsPath))
        {
            var parts = line.Split('\t');
            if (parts.Length == 2 && parts[0] == email) return parts[1];
        }

        throw new InvalidOperationException($"No seeded password for {email}");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "Sqlite",
                ["ConnectionStrings:Sqlite"] = $"Data Source={_databasePath}",
                ["Jwt:Key"] = "pipeline-test-signing-key-long-enough-for-hmac",
                ["Database:SeedOnStartup"] = "true",
                ["Database:SeedCredentialsPath"] = SeedCredentialsPath
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }
}

public class ApiPipelineTests : IClassFixture<MiyarApiFactory>
{
    private const string HeaderName = "X-Correlation-ID";

    private readonly MiyarApiFactory _factory;

    public ApiPipelineTests(MiyarApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Every_response_carries_a_correlation_id()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues(HeaderName, out var values));
        var id = Assert.Single(values);
        Assert.Equal(32, id.Length);
    }

    [Fact]
    public async Task Two_requests_get_two_different_ids()
    {
        var client = _factory.CreateClient();

        var first = await client.GetAsync("/health");
        var second = await client.GetAsync("/health");

        Assert.NotEqual(first.Headers.GetValues(HeaderName).Single(), second.Headers.GetValues(HeaderName).Single());
    }

    [Fact]
    public async Task An_incoming_correlation_id_is_kept()
    {
        var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add(HeaderName, "gateway-request-42");

        var response = await client.SendAsync(request);

        Assert.Equal("gateway-request-42", response.Headers.GetValues(HeaderName).Single());
    }

    [Fact]
    public async Task A_rejected_request_still_carries_the_id_and_the_problem_shape()
    {
        var client = _factory.CreateClient();

        var unauthorized = await client.GetAsync("/api/equipment");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.True(unauthorized.Headers.Contains(HeaderName));

        // A 404 is produced by the exception middleware, which clears the response before
        // writing it, so this is the case that proves the id survives that clear.
        var token = await LoginAsync(client);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/equipment/99999");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var notFound = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.True(notFound.Headers.Contains(HeaderName));
        Assert.Equal("application/problem+json", notFound.Content.Headers.ContentType?.MediaType);
    }

    private async Task<string> LoginAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "admin@miyar.local", password = _factory.SeedPassword("admin@miyar.local") });
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<LoginPayload>();
        return body!.AccessToken;
    }

    private sealed record LoginPayload(string AccessToken);

    [Fact]
    public async Task A_failed_login_is_a_problem_response_with_the_id()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "admin@miyar.local", password = "nope" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.Contains(HeaderName));
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}

/// <summary>
/// The bilingual behaviour, checked where a client sees it: the language of an error message,
/// and the page a phone opens after scanning a device QR code.
/// </summary>
public class BilingualApiTests : IClassFixture<MiyarApiFactory>
{
    private readonly MiyarApiFactory _factory;

    public BilingualApiTests(MiyarApiFactory factory)
    {
        _factory = factory;
    }

    private static HttpRequestMessage Post(string path, string language, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.AcceptLanguage.ParseAdd(language);
        return request;
    }

    [Fact]
    public async Task An_error_message_defaults_to_arabic()
    {
        var client = _factory.CreateClient();

        var response = await client.SendAsync(Post("/api/auth/login", "ar", new { email = "admin@miyar.local", password = "nope" }));
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("غير صحيحة", body);
        Assert.Contains("\"language\":\"ar\"", body);
    }

    [Fact]
    public async Task The_same_error_comes_back_in_english_when_asked_for()
    {
        var client = _factory.CreateClient();

        var response = await client.SendAsync(Post("/api/auth/login", "en-US,en;q=0.9", new { email = "admin@miyar.local", password = "nope" }));
        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Invalid email or password.", body);
        Assert.Contains("\"language\":\"en\"", body);
    }

    [Fact]
    public async Task The_qr_page_renders_in_arabic_by_default_and_in_english_on_request()
    {
        var client = _factory.CreateClient();
        var token = await LoginAsync(client);

        var equipmentRequest = new HttpRequestMessage(HttpMethod.Get, "/api/equipment?pageSize=1");
        equipmentRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var list = await (await client.SendAsync(equipmentRequest)).Content.ReadFromJsonAsync<EquipmentList>();
        var qrToken = list!.Items[0].QrToken;

        var arabic = await client.GetStringAsync($"/equipment/{qrToken}");
        var english = await client.GetStringAsync($"/equipment/{qrToken}?lang=en");

        Assert.Contains("dir=\"rtl\"", arabic);
        Assert.Contains("بطاقة الجهاز", arabic);
        Assert.Contains("معيار", arabic);

        Assert.Contains("dir=\"ltr\"", english);
        Assert.Contains("Device card", english);
        Assert.Contains("Calibration state", english);
    }

    [Fact]
    public async Task An_unknown_qr_token_gets_a_404_page_in_the_right_language()
    {
        var client = _factory.CreateClient();

        var arabic = await client.GetAsync("/equipment/does-not-exist");
        var english = await client.GetAsync("/equipment/does-not-exist?lang=en");

        Assert.Equal(HttpStatusCode.NotFound, arabic.StatusCode);
        Assert.Contains("الجهاز غير معروف", await arabic.Content.ReadAsStringAsync());
        Assert.Contains("Unknown device", await english.Content.ReadAsStringAsync());
    }

    private async Task<string> LoginAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "admin@miyar.local", password = _factory.SeedPassword("admin@miyar.local") });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginPayload>();
        return body!.AccessToken;
    }

    private sealed record LoginPayload(string AccessToken);

    private sealed record EquipmentItem(string QrToken);

    private sealed record EquipmentList(EquipmentItem[] Items);
}
