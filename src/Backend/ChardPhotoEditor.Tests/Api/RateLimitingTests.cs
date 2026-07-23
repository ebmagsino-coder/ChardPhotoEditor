using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ChardPhotoEditor.Tests.Api;

/// <summary>
/// Tests verifying the rate limiting middleware triggers 429 after threshold exceeded (Step 12.2).
/// Tests the global 100 req/min per-IP limiter configured in Program.cs.
/// </summary>
public sealed class RateLimitingTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public RateLimitingTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ExceedingRateLimit_Returns429()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Hammer a public endpoint with more than 100 requests quickly
        var tasks = Enumerable.Range(0, 110).Select(_ =>
            client.PostAsJsonAsync("/api/auth/login", new { Email = "x@x.com", Password = "pass1234" }));

        var responses = await Task.WhenAll(tasks);

        // At least some should be 429 (rate limited)
        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.TooManyRequests);
    }
}
