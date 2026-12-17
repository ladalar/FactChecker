using FactChecker.Api.Dtos;
using FactChecker.Api.Data;
using FactChecker.Api.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddValidation();

builder.Services.AddDbContext<FactCheckerDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("FactChecker");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Connection string 'FactChecker' is missing. Configure it using User Secrets or the ConnectionStrings__FactChecker environment variable.");
    }

    options.UseSqlServer(connectionString);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapPost("/api/claims", async (CreateClaimRequest request, FactCheckerDbContext database, CancellationToken cancellationToken) =>
{
    var claim = new Claim
    {
        Title = request.Title,
        Description = request.Description,
        EvidenceSources = request.EvidenceSources.Select(source => new EvidenceSource
        {
            Title = source.Title,
            Publisher = source.Publisher,
            Url = source.Url,
            PublishedAt = source.PublishedAt,
            Excerpt = source.Excerpt,
            Position = source.Position
        }).ToList()
    };

    database.Claims.Add(claim);
    await database.SaveChangesAsync(cancellationToken);

    return Results.Created($"/api/claims/{claim.Id}", ToClaimResponse(claim));
});


app.MapGet("/api/claims", async (FactCheckerDbContext database, CancellationToken cancellationToken) =>
{
    var claims = await database.Claims
        .AsNoTracking()
        .Include(claim => claim.EvidenceSources)
        .ToListAsync(cancellationToken);

    return Results.Ok(claims.Select(ToClaimResponse).ToList());
});


app.MapGet("/api/claims/{id:int}", async Task<IResult> (int id, FactCheckerDbContext database, CancellationToken cancellationToken) =>
{
    var claim = await database.Claims
        .AsNoTracking()
        .Include(claim => claim.EvidenceSources)
        .FirstOrDefaultAsync(claim => claim.Id == id, cancellationToken);

    if (claim is null)
    {
        return Results.NotFound();
    }

    return Results.Ok(ToClaimResponse(claim));
});


app.MapPut("/api/claims/{id:int}", async Task<IResult> (int id, UpdateClaimRequest request, FactCheckerDbContext database, CancellationToken cancellationToken) =>
{
    var claim = await database.Claims
        .Include(claim => claim.EvidenceSources)
        .FirstOrDefaultAsync(claim => claim.Id == id, cancellationToken);

    if (claim is null)
    {
        return Results.NotFound();
    }

    claim.Title = request.Title;
    claim.Description = request.Description;

    await database.SaveChangesAsync(cancellationToken);

    return Results.Ok(ToClaimResponse(claim));
});

app.MapPut("/api/claims/{id:int}/status", async Task<IResult> (int id, UpdateClaimStatusRequest request, FactCheckerDbContext database, CancellationToken cancellationToken) =>
{
    var claim = await database.Claims
        .Include(claim => claim.EvidenceSources)
        .FirstOrDefaultAsync(claim => claim.Id == id, cancellationToken);

    if (claim is null)
    {
        return Results.NotFound();
    }

    var status = Enum.GetNames<ClaimStatus>()
        .FirstOrDefault(value => string.Equals(value, request.Status, StringComparison.OrdinalIgnoreCase));

    if (status is null)
    {
        return Results.BadRequest();
    }

    claim.Status = status;
    await database.SaveChangesAsync(cancellationToken);

    return Results.Ok(ToClaimResponse(claim));
});


app.MapDelete("/api/claims/{id:int}", async Task<IResult> (int id, FactCheckerDbContext database, CancellationToken cancellationToken) =>
{
    var claim = await database.Claims
        .FirstOrDefaultAsync(claim => claim.Id == id, cancellationToken);

    if (claim is null)
    {
        return Results.NotFound();
    }

    database.Claims.Remove(claim);
    await database.SaveChangesAsync(cancellationToken);

    return Results.NoContent();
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
