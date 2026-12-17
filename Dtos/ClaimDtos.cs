using System.ComponentModel.DataAnnotations;

namespace FactChecker.Api.Dtos;

public sealed class CreateClaimRequest
{
    [Required]
    [StringLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [StringLength(5000)]
    public string Description { get; init; } = string.Empty;

    public List<CreateEvidenceSourceRequest> EvidenceSources { get; init; } = [];
}

public sealed class UpdateClaimRequest
{
    [Required]
    [StringLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [StringLength(5000)]
    public string Description { get; init; } = string.Empty;
}

public sealed class UpdateClaimStatusRequest
{
    public string? Status { get; init; }
}

public sealed record ClaimResponse(
    int Id,
    string Title,
    string Description,
    string Status,
    DateTime SubmittedAt,
    IReadOnlyList<EvidenceSourceResponse> EvidenceSources);