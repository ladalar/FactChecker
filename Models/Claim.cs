
namespace FactChecker.Api.Models;

public class Claim
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public List<EvidenceSource> EvidenceSources { get; set; } = new();
}
