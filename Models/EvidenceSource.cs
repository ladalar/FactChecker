
namespace FactChecker.Api.Models;

public class EvidenceSource
{
    public int Id { get; set; }

    public int ClaimId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Publisher { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public DateTime? PublishedAt { get; set; }

    public string Excerpt { get; set; } = string.Empty;

    public string Position { get; set; } = "Contextual";
}
