using FactChecker.Api.Models;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var claims = new List<Claim>();


app.MapPost("/api/claims", (Claim claim) =>
{
    claim.Id = claims.Count + 1;
    claims.Add(claim);

    return Results.Created($"/api/claims/{claim.Id}", claim);
});


app.MapGet("/api/claims", () =>
{
    return Results.Ok(claims);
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

public partial class Program { }
