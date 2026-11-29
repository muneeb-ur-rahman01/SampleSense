using SampleSense.Domain.Common;

namespace SampleSense.Domain.Entities;

public class PredictionFeedback : AuditableEntity
{
    public int Id { get; set; }

    public long PredictionId { get; set; }
    public Prediction Prediction { get; set; } = null!;

    public Guid SubmittedByUserId { get; set; }
    public bool? WasUseful { get; set; }
    public string? Comment { get; set; }
}
