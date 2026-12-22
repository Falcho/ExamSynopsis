namespace ExamSynopsis.Models;

public class PageRevision
{
    public int PageId { get; set; }
    public int RevisionNumber { get; set; }
    public required string Content { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}