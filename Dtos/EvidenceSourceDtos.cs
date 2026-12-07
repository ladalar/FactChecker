using System.ComponentModel.DataAnnotations;
using FactChecker.Api.Validation;

namespace FactChecker.Api.Dtos;

public sealed class CreateEvidenceSourceRequest
{
    [Required]
    [StringLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Publisher { get; init; } = string.Empty;

    [Required]
    [StringLength(2048)]
    [AbsoluteHttpUrl]
    public string Url { get; init; } = string.Empty;

    public DateTime? PublishedAt { get; init; }

    [StringLength(5000)]
    public string Excerpt { get; init; } = string.Empty;

    [StringLength(100)]
    public string Position { get; init; } = "Contextual";
}

public sealed record EvidenceSourceResponse(
    int Id,
    int ClaimId,
    string Title,
    string Publisher,
    string Url,
    DateTime? PublishedAt,
    string Excerpt,
    string Position);