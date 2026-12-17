using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FactChecker.Api.Data;
using FactChecker.Api.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FactChecker.Api.Tests;

public class ClaimsApiTests
{
    [Fact]
    public async Task Health_ReturnsHealthyStatus()
    {
        using var factory = new FactCheckerApiFactory();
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
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/claims", new
        {
            id = 99,
            title = "Example public policy claim",
            description = "A new policy reduced unemployment by 15%.",
            status = "Completed",
            submittedAt = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            evidenceSources = new[]
            {
                new
                {
                    id = 99,
                    claimId = 99,
                    title = "Employment report",
                    publisher = "Example Publisher",
                    url = "https://example.com/report",
                    excerpt = "Report excerpt",
                    position = "Supporting"
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal("/api/claims/1", createResponse.Headers.Location?.OriginalString);

        var createdClaim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(createdClaim);
        Assert.Equal(1, createdClaim.Id);
        Assert.Equal("Example public policy claim", createdClaim.Title);
        Assert.Equal("Pending", createdClaim.Status);
        Assert.True(createdClaim.SubmittedAt > new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var createdEvidence = Assert.Single(createdClaim.EvidenceSources);
        Assert.Equal(1, createdEvidence.Id);
        Assert.Equal(createdClaim.Id, createdEvidence.ClaimId);

        var getResponse = await client.GetAsync("/api/claims");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var claims = await getResponse.Content.ReadFromJsonAsync<List<ClaimResponse>>();
        Assert.NotNull(claims);
        var retrievedClaim = Assert.Single(claims);
        Assert.Equal(createdClaim.Id, retrievedClaim.Id);
        Assert.Equal(createdClaim.Title, retrievedClaim.Title);
        Assert.Equal(createdClaim.Description, retrievedClaim.Description);
        Assert.Equal(createdEvidence, Assert.Single(retrievedClaim.EvidenceSources));
    }

    [Fact]
    public async Task GetClaimById_ReturnsClaimWithEvidenceSources()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Example claim",
            description = "An example claim with supporting evidence.",
            evidenceSources = new[]
            {
                new
                {
                    title = "Source article",
                    publisher = "Example Publisher",
                    url = "https://example.com/article",
                    excerpt = "Relevant excerpt",
                    position = "Supporting"
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdClaim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(createdClaim);

        var response = await client.GetAsync($"/api/claims/{createdClaim.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var retrievedClaim = await response.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(retrievedClaim);
        Assert.Equal(createdClaim.Id, retrievedClaim.Id);
        Assert.Equal(createdClaim.Title, retrievedClaim.Title);
        Assert.Equal(createdClaim.Description, retrievedClaim.Description);

        var retrievedEvidence = Assert.Single(retrievedClaim.EvidenceSources);
        Assert.Equal("Source article", retrievedEvidence.Title);
        Assert.Equal(createdClaim.Id, retrievedEvidence.ClaimId);
    }

    [Fact]
    public async Task GetClaimById_WhenClaimDoesNotExist_ReturnsNotFound()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/claims/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PutClaim_UpdatesTitleAndDescription_AndPreservesOtherFields()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Original title",
            description = "Original description",
            evidenceSources = new[]
            {
                new
                {
                    title = "Source article",
                    publisher = "Example Publisher",
                    url = "https://example.com/article",
                    excerpt = "Relevant excerpt",
                    position = "Supporting"
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var originalClaim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(originalClaim);
        var originalEvidence = Assert.Single(originalClaim.EvidenceSources);

        var updateResponse = await client.PutAsJsonAsync($"/api/claims/{originalClaim.Id}", new
        {
            title = "Updated title",
            description = "Updated description"
        });

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedClaim = await updateResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(updatedClaim);
        Assert.Equal(originalClaim.Id, updatedClaim.Id);
        Assert.Equal("Updated title", updatedClaim.Title);
        Assert.Equal("Updated description", updatedClaim.Description);
        Assert.Equal(originalClaim.Status, updatedClaim.Status);
        Assert.Equal(originalClaim.SubmittedAt, updatedClaim.SubmittedAt);
        Assert.Equal(originalEvidence, Assert.Single(updatedClaim.EvidenceSources));

        var getResponse = await client.GetAsync($"/api/claims/{originalClaim.Id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var persistedClaim = await getResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(persistedClaim);
        Assert.Equal("Updated title", persistedClaim.Title);
        Assert.Equal("Updated description", persistedClaim.Description);
        Assert.Equal(originalEvidence, Assert.Single(persistedClaim.EvidenceSources));
    }

    [Fact]
    public async Task PutClaim_WhenClaimDoesNotExist_ReturnsNotFound()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PutAsJsonAsync("/api/claims/999", new
        {
            title = "Updated title",
            description = "Updated description"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("Pending")]
    [InlineData("UnderReview")]
    [InlineData("Verified")]
    [InlineData("Disputed")]
    public async Task PutClaimStatus_WithValidStatus_UpdatesAndPersistsStatus(string status)
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Claim for status update",
            description = "A claim whose review status will be updated."
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdClaim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(createdClaim);

        var updateResponse = await client.PutAsJsonAsync($"/api/claims/{createdClaim.Id}/status", new { status });

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedClaim = await updateResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(updatedClaim);
        Assert.Equal(status, updatedClaim.Status);
        Assert.Equal(status, await GetPersistedClaimStatusAsync(factory, createdClaim.Id));
    }

    [Fact]
    public async Task PutClaimStatus_WithDifferentCasing_StoresCanonicalStatus()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Claim for status update",
            description = "A claim whose review status will be updated."
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdClaim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(createdClaim);

        var updateResponse = await client.PutAsJsonAsync($"/api/claims/{createdClaim.Id}/status", new
        {
            status = "verified"
        });

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedClaim = await updateResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(updatedClaim);
        Assert.Equal("Verified", updatedClaim.Status);
        Assert.Equal("Verified", await GetPersistedClaimStatusAsync(factory, createdClaim.Id));
    }

    [Theory]
    [InlineData("Unrecognized")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [InlineData("0")]
    public async Task PutClaimStatus_WithInvalidStatus_ReturnsBadRequestAndPreservesStatus(string? status)
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Claim for status update",
            description = "A claim whose review status will be updated."
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdClaim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(createdClaim);
        Assert.Equal("Pending", createdClaim.Status);

        var updateResponse = await client.PutAsJsonAsync($"/api/claims/{createdClaim.Id}/status", new { status });

        Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        Assert.Equal("Pending", await GetPersistedClaimStatusAsync(factory, createdClaim.Id));
    }

    [Fact]
    public async Task PutClaimStatus_WhenClaimDoesNotExist_ReturnsNotFound()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PutAsJsonAsync("/api/claims/999/status", new
        {
            status = "Verified"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PutClaimStatus_PreservesOtherClaimData()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Original claim title",
            description = "Original claim description.",
            evidenceSources = new[]
            {
                new
                {
                    title = "Source article",
                    publisher = "Example Publisher",
                    url = "https://example.com/article",
                    excerpt = "Relevant excerpt",
                    position = "Supporting"
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var originalClaim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(originalClaim);
        Assert.Single(originalClaim.EvidenceSources);

        var updateResponse = await client.PutAsJsonAsync($"/api/claims/{originalClaim.Id}/status", new
        {
            status = "UnderReview"
        });

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedClaim = await updateResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(updatedClaim);
        Assert.Equal("UnderReview", updatedClaim.Status);
        Assert.Equal(originalClaim.Title, updatedClaim.Title);
        Assert.Equal(originalClaim.Description, updatedClaim.Description);
        Assert.Equal(originalClaim.SubmittedAt, updatedClaim.SubmittedAt);
        Assert.Equal(originalClaim.EvidenceSources, updatedClaim.EvidenceSources);
    }

    [Fact]
    public async Task DeleteClaim_WhenClaimExists_DeletesClaimAndEvidenceSources()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Claim to delete",
            description = "This claim has evidence that should be cascade deleted.",
            evidenceSources = new[]
            {
                new
                {
                    title = "Source article",
                    publisher = "Example Publisher",
                    url = "https://example.com/article",
                    excerpt = "Relevant excerpt",
                    position = "Supporting"
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdClaim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>();
        Assert.NotNull(createdClaim);
        var createdEvidence = Assert.Single(createdClaim.EvidenceSources);
        Assert.Equal(createdClaim.Id, createdEvidence.ClaimId);

        var deleteResponse = await client.DeleteAsync($"/api/claims/{createdClaim.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<FactCheckerDbContext>();
        Assert.False(await database.Claims.AnyAsync(claim => claim.Id == createdClaim.Id));
        Assert.False(await database.EvidenceSources.AnyAsync(source => source.ClaimId == createdClaim.Id));
    }

    [Fact]
    public async Task DeleteClaim_WhenClaimDoesNotExist_ReturnsNotFound()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.DeleteAsync("/api/claims/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"title\":\" \",\"description\":\"Valid description\"}")]
    [InlineData("{\"title\":\"Valid title\"}")]
    [InlineData("{\"title\":\"Valid title\",\"description\":\" \"}")]
    public async Task PostClaim_WithMissingOrBlankRequiredFields_ReturnsValidationProblem(string json)
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/claims", content);

        await AssertValidationProblem(response);
    }

    [Fact]
    public async Task PostClaim_WithFieldsExceedingLengthLimits_ReturnsValidationProblem()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/claims", new
        {
            title = new string('t', 201),
            description = new string('d', 5001)
        });

        await AssertValidationProblem(response, "title", "description");
    }

    [Theory]
    [InlineData("relative/path")]
    [InlineData("ftp://example.com/source")]
    [InlineData("javascript:alert(1)")]
    public async Task PostClaim_WithInvalidEvidenceUrl_ReturnsValidationProblem(string url)
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Valid title",
            description = "Valid description",
            evidenceSources = new[]
            {
                new
                {
                    title = "Evidence",
                    publisher = "Publisher",
                    url
                }
            }
        });

        await AssertValidationProblem(response, "url");
    }

    [Theory]
    [InlineData("http://example.com/source")]
    [InlineData("https://example.com/source")]
    public async Task PostClaim_WithAbsoluteHttpUrl_CreatesClaim(string url)
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Valid title",
            description = "Valid description",
            evidenceSources = new[]
            {
                new
                {
                    title = "Evidence",
                    publisher = "Publisher",
                    url
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostClaim_WithInvalidNestedEvidence_ReturnsValidationProblem()
    {
        using var factory = new FactCheckerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/claims", new
        {
            title = "Valid title",
            description = "Valid description",
            evidenceSources = new[]
            {
                new
                {
                    title = "Evidence",
                    publisher = " ",
                    url = "https://example.com/source"
                }
            }
        });

        await AssertValidationProblem(response, "evidenceSources", "publisher");
    }

    private static async Task<string?> GetPersistedClaimStatusAsync(FactCheckerApiFactory factory, int claimId)
    {
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<FactCheckerDbContext>();

        return await database.Claims
            .AsNoTracking()
            .Where(claim => claim.Id == claimId)
            .Select(claim => claim.Status)
            .SingleOrDefaultAsync();
    }

    private static async Task AssertValidationProblem(HttpResponseMessage response, params string[] expectedFields)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.Equal(JsonValueKind.Object, errors.ValueKind);

        foreach (var expectedField in expectedFields)
        {
            Assert.Contains(errors.EnumerateObject(), error =>
                error.Name.Contains(expectedField, StringComparison.OrdinalIgnoreCase));
        }
    }

    private sealed record HealthResponse(string Status, string Application);
}