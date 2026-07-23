using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ChardPhotoEditor.Tests.Api;

/// <summary>
/// Tests verifying the global exception handler never leaks internal details in responses (Step 12.3).
/// SECURITY-15 compliance: error responses must be generic for unhandled exceptions.
/// </summary>
public sealed class ExceptionHandlerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ExceptionHandlerTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task ErrorResponse_NeverContainsStackTrace()
    {
        // Request to a protected endpoint with a valid-looking but non-existent token
        // to trigger internal processing that may fail
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "some-token");

        var response = await _client.GetAsync("/api/photos/00000000-0000-0000-0000-000000000001");
        var body = await response.Content.ReadAsStringAsync();

        // Error response must not contain stack trace indicators
        Assert.DoesNotContain("at System.", body);
        Assert.DoesNotContain("at ChardPhotoEditor.", body);
        Assert.DoesNotContain("Exception", body, StringComparison.Ordinal);
        Assert.DoesNotContain(".cs:line", body);
    }

    [Fact]
    public async Task ErrorResponse_IsJsonFormat()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new { Email = "invalid", Password = "x" });

        var contentType = response.Content.Headers.ContentType?.MediaType ?? "";
        Assert.True(contentType.Contains("json"),
            $"Expected a JSON content type, but got: {contentType}");
    }
}
