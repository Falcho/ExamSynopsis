namespace ExamSynopsis.Models;

public class AuditedPage
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Content { get; set; }
    public int UpdatedBy { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public List<PageAuditEntry> AuditEntries { get; set; } = [];
}