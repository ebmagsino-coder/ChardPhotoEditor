using System.Net;
using System.Net.Http.Json;
using ChardPhotoEditor.Api.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ChardPhotoEditor.Tests.Api;

/// <summary>
/// Integration tests for AuthController (AUTH-1, AUTH-2 acceptance criteria).
/// Uses WebApplicationFactory for full pipeline testing including middleware.
/// Note: These tests need a configured test database or mocked repositories.
/// For now, they validate the route/pipeline configuration and status codes.
/// Full end-to-end integration against MSSQL will be covered in Build and Test phase.
/// </summary>
public sealed class AuthControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthControllerTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task Register_MissingEmail_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new { Password = "validpass1" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_ShortPassword_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { Email = "test@example.com", Password = "short" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_EmptyBody_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Logout_NoAuthHeader_Returns401()
    {
        var response = await _client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_NoToken_Returns401()
    {
        var response = await _client.GetAsync("/api/photos");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_InvalidToken_Returns401()
    {
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "invalid-token-here");
        var response = await _client.GetAsync("/api/photos");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
