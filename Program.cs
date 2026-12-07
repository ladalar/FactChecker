using FactChecker.Api.Dtos;
using FactChecker.Api.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddValidation();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var claims = new List<Claim>();
var nextEvidenceSourceId = 1;


app.MapPost("/api/claims", (CreateClaimRequest request) =>
{
    var claimId = claims.Count + 1;
    var claim = new Claim
    {
        Id = claimId,
        Title = request.Title,
        Description = request.Description,
        EvidenceSources = request.EvidenceSources.Select(source => new EvidenceSource
        {
            Id = nextEvidenceSourceId++,
            ClaimId = claimId,
            Title = source.Title,
            Publisher = source.Publisher,
            Url = source.Url,
            PublishedAt = source.PublishedAt,
            Excerpt = source.Excerpt,
            Position = source.Position
        }).ToList()
    };

    claims.Add(claim);

    return Results.Created($"/api/claims/{claim.Id}", ToClaimResponse(claim));
});


app.MapGet("/api/claims", () =>
{
    return Results.Ok(claims.Select(ToClaimResponse).ToList());
});


app.MapGet("/api/health", () =>
{
    return Results.Ok(new
    {
        status = "Healthy",
        application = "FactChecker"
    });
});

app.Run();

static ClaimResponse ToClaimResponse(Claim claim)
{
    var evidenceSources = claim.EvidenceSources.Select(source => new EvidenceSourceResponse(
        source.Id,
        source.ClaimId,
        source.Title,
        source.Publisher,
        source.Url,
        source.PublishedAt,
        source.Excerpt,
        source.Position)).ToList();

    return new ClaimResponse(
        claim.Id,
        claim.Title,
        claim.Description,
        claim.Status,
        claim.SubmittedAt,
        evidenceSources);
}

public partial class Program { }
