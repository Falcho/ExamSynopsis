namespace ExamSynopsis.Models;

public class VersionedPage
{
    public int Id { get; set; }
    public string Title { get; set; }
    public List<PageRevision> Revisions { get; set; }
}