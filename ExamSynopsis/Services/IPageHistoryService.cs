using ExamSynopsis.Models;

namespace ExamSynopsis.Services;

public interface IPageHistoryService
{
    public  Task CreatePageAsync(string title, string content, int userId, DateTime atUtc);
    public  Task<PageAuditEntry> EditPageAsync(int pageId, string content, int userId, DateTime atUtc);
    public  Task<PageVersion> GetPageAtAsync(int pageId, DateTime atUtc);
}