namespace ExamSynopsis.Models;

public class AuditedPage
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string Content { get; set; }
    public int UpdatedBy { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public List<PageAuditEntry> AuditEntries { get; set; }
}