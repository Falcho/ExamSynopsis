namespace ExamSynopsis.Models;

public class PageAuditEntry
{
    public int Id { get; set; }
    public int PageId { get; set; }
    public required string Operation { get; set; }
    public string? OldContent { get; set; }
    public int ChangedBy { get; set; }
    public DateTime ChangedAtUtc { get; set; }
}