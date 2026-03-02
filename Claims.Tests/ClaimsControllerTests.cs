using System.Net;
using System.Net.Http.Json;
using Claims.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Claims.Tests;

public class ClaimsControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ClaimsControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetClaims_ReturnsSuccess()
    {
        var response = await _client.GetAsync("/Claims");

        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var claims = await response.Content.ReadFromJsonAsync<List<Claim>>();
        Assert.NotNull(claims);
        Assert.Empty(claims);
    }

    [Fact]
    public async Task GetCovers_ReturnsSuccess()
    {
        var response = await _client.GetAsync("/Covers");

        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetClaim_NonExistingId_Returns404()
    {
        var response = await _client.GetAsync("/Claims/non-existing-id");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCover_NonExistingId_Returns404()
    {
        var response = await _client.GetAsync("/Covers/non-existing-id");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
