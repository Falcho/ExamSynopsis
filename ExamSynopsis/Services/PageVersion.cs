namespace ExamSynopsis.Services;

public record PageVersion
{
    string Content;
    int EditedBy;
    DateTime EditedAtUtc;
}