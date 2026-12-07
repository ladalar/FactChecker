using System.Net;
using System.Net.Http.Json;
using FactChecker.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FactChecker.Api.Tests;

public class ClaimsApiTests
{
    [Fact]
    public async Task Health_ReturnsHealthyStatus()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var health = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(health);
        Assert.Equal("Healthy", health.Status);
        Assert.Equal("FactChecker", health.Application);
    }

    [Fact]
    public async Task PostClaim_CreatesClaim_AndGetClaimsReturnsIt()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Example public policy claim",
            description = "A new policy reduced unemployment by 15%."
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal("/api/claims/1", createResponse.Headers.Location?.OriginalString);

        var createdClaim = await createResponse.Content.ReadFromJsonAsync<Claim>();
        Assert.NotNull(createdClaim);
        Assert.Equal(1, createdClaim.Id);
        Assert.Equal("Example public policy claim", createdClaim.Title);

        var getResponse = await client.GetAsync("/api/claims");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var claims = await getResponse.Content.ReadFromJsonAsync<List<Claim>>();
        Assert.NotNull(claims);
        var retrievedClaim = Assert.Single(claims);
        Assert.Equal(createdClaim.Id, retrievedClaim.Id);
        Assert.Equal(createdClaim.Title, retrievedClaim.Title);
        Assert.Equal(createdClaim.Description, retrievedClaim.Description);
    }

    private sealed record HealthResponse(string Status, string Application);
}