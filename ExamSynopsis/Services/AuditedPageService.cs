namespace ExamSynopsis.Services;

public class AuditedPageService : IPageHistoryService
{
    public async Task<int> CreatePageAsync(string title, string content, int userId, DateTime atUtc)
    {
        int pageId = 0;
        return pageId;
    }

    public async Task EditPageAsync(int pageId, string content, int userId, DateTime atUtc)
    {
        return;
    }

    public async Task<PageVersion> GetPageAtAsync(int pageId, DateTime atUtc)
    {

        return await Task.FromResult(PageVersion.);
    }
}

