using ExamSynopsis.Data;
using ExamSynopsis.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSynopsis.Services;

public class VersionedPageService : IPageHistoryService
{
    private WikiDbContext _db;

    public VersionedPageService(WikiDbContext db)
    {
        _db = db;
    }
    public async Task<int> CreatePageAsync(string title, string content, int userId, DateTime atUtc)
    {
        VersionedPage versionedPage = new VersionedPage
        {
            Title = title
        };
        PageRevision pageRevision = new PageRevision
        {
            Content = content,
            CreatedBy = userId,
            CreatedAtUtc = atUtc
        };

        versionedPage.Revisions.Add(pageRevision);

        await _db.PageRevisions.AddAsync(pageRevision);
        await _db.SaveChangesAsync();
        
        PageRevision newPageRevision = await _db.PageRevisions.OrderByDescending(pr => pr.PageId).FirstOrDefaultAsync();
        if (newPageRevision != null)
            return newPageRevision.PageId;
        else
            throw new InvalidOperationException("The page revision was not created.");
    }

    public async Task EditPageAsync(int pageId, string content, int userId, DateTime atUtc)
    {
        VersionedPage pageVersion = await _db.VersionedPages.Where(pv => pv.Id == pageId)
                                                            .OrderByDescending(pv => pv.Revisions)
                                                            .FirstOrDefaultAsync();

        PageRevision pageRevision = new PageRevision
        {
            Content = content,
            CreatedBy = userId,
            CreatedAtUtc = atUtc
        };
        await _db.PageRevisions.AddAsync(pageRevision);
        await _db.SaveChangesAsync();
    }

    public async Task<PageVersion> GetPageAtAsync(int pageId, DateTime atUtc)
    {
        var revision = await _db.PageRevisions
            .Where(pr => pr.PageId == pageId && pr.CreatedAtUtc <= atUtc)
            .OrderByDescending(pr => pr.CreatedAtUtc)
            .FirstOrDefaultAsync();

        PageVersion pageVersion = new PageVersion
        {
            Content = revision.Content,
            EditedBy = revision.CreatedBy,
            EditedAtUtc = atUtc
        };

        return pageVersion;
    }
}