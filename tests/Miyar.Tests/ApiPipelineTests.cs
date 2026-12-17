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
                ["Database:SeedOnStartup"] = "true"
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

    private static async Task<string> LoginAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { userName = "admin", password = "Admin@12345" });
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<LoginPayload>();
        return body!.AccessToken;
    }

    private sealed record LoginPayload(string AccessToken);

    [Fact]
    public async Task A_failed_login_is_a_problem_response_with_the_id()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { userName = "admin", password = "nope" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.Contains(HeaderName));
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
