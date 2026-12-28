using ExamSynopsis.Data;

namespace ExamSynopsis.Services;

public class VersionedPageService : IPageHistoryService
{
    private WikiDbContext _db;

    public VersionedPageService(WikiDbContext db)
    {
        _db = db;
    }
    public async Task CreatePageAsync(string title, string content, int userId, DateTime atUtc)
    {
        int pageId = 0;
        return;
    }

    public async Task EditPageAsync(int pageId, string content, int userId, DateTime atUtc)
    {
        return;
    }

    public async Task<PageVersion> GetPageAtAsync(int pageId, DateTime atUtc)
    {
        PageVersion pageVersion = new PageVersion
        {
            
        };

        return pageVersion;
    }
}