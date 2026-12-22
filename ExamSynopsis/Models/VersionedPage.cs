namespace ExamSynopsis.Models;

public class VersionedPage
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public List<PageRevision> Revisions { get; set; } = [];
}