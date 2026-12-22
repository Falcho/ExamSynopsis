namespace ExamSynopsis.Models;

public class PageRevision
{
    public int PageId { get; set; }
    public int RevisionNumber { get; set; }
    public string Content { get; set; } //not nullable?
    public int CreatedBy { get; set; } //not nullable?
    public DateTime CreatedAtUtc { get; set; }
}