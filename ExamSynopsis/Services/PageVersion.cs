namespace ExamSynopsis.Services;

public record PageVersion
{
    public string? Content;
    public int EditedBy;
    public DateTime EditedAtUtc {get;set;}
}