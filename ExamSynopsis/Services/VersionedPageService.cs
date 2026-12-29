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
            RevisionNumber = 1,
            Content = content,
            CreatedBy = userId,
            CreatedAtUtc = atUtc
        };

        versionedPage.Revisions.Add(pageRevision);

        await _db.PageRevisions.AddAsync(pageRevision);
        await _db.VersionedPages.AddAsync(versionedPage);
        await _db.SaveChangesAsync();
        
        PageRevision newPageRevision = await _db.PageRevisions.OrderByDescending(pr => pr.PageId).FirstOrDefaultAsync();
        if (newPageRevision != null)
            return newPageRevision.PageId;
        else
            throw new InvalidOperationException("The page revision was not created.");
    }

    public async Task EditPageAsync(int pageId, string content, int userId, DateTime atUtc)
    {
        VersionedPage pageVersion = await _db.VersionedPages.Where(vp => vp.Id == pageId)
                                                            .OrderByDescending(vp => vp.Revisions.Max(r=>r.CreatedAtUtc))
                                                            .FirstOrDefaultAsync();

        int numberOfRevisions = _db.PageRevisions
                                .Where(pr => pr.PageId == pageId)
                                .OrderBy(pr => pr.RevisionNumber)
                                .Count();
       
        PageRevision pageRevision = new PageRevision
        {
            PageId = pageVersion.Id,
            RevisionNumber = numberOfRevisions + 1,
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

        if( revision == null)
            return null; 
        
        PageVersion pageVersion = new PageVersion
        {
            Content = revision.Content,
            EditedBy = revision.CreatedBy,
            EditedAtUtc = revision.CreatedAtUtc
        };

        return pageVersion;
    }
}