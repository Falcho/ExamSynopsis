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
    public async Task CreatePageAsync(string title, string content, int userId, DateTime atUtc)
    {
       /* AuditedPage auditedPage = new AuditedPage
        {
            Title = title,
            Content = content,
            UpdatedBy = userId,
            UpdatedAtUtc = atUtc
        };

        PageAuditEntry createdPageAudit = new PageAuditEntry
        {
            Operation = "INSERT",
            ChangedBy = userId,
            ChangedAtUtc = atUtc
        };

        auditedPage.AuditEntries.Add(createdPageAudit);

        await _db.PageAuditEntries.AddAsync(createdPageAudit);
        await _db.AuditedPages.AddAsync(auditedPage);*/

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

        await _db.VersionedPages.AddAsync(versionedPage);
        await _db.PageRevisions.AddAsync(pageRevision);
        await _db.SaveChangesAsync();
    }

   public async Task<PageAuditEntry> EditPageAsync(int pageId, string content, int userId, DateTime atUtc)
    {
        VersionedPage pageVersion = await _db.VersionedPages.Where(pv => pv.Id == pageId)
                                                            .OrderByDescending(pv => pv.Revisions)
                                                            .FirstOrDefaultAsync();
        if(pageVersion == null)
            return null;

        AuditedPage auditedPage = new AuditedPage
        {
            Title = pageVersion.Title,
            Content = content,
            UpdatedBy = userId,
            UpdatedAtUtc = atUtc
        };

        PageAuditEntry editedPageAudit = new PageAuditEntry
        {
            Operation = "UPDATE",
            ChangedBy = userId,
            ChangedAtUtc = atUtc
        };

        auditedPage.AuditEntries.Add(editedPageAudit);

        await _db.AuditedPages.AddAsync(auditedPage);
        await _db.PageAuditEntries.AddAsync(editedPageAudit);
        await _db.SaveChangesAsync();

        return editedPageAudit;
    }

  public async Task<PageVersion> GetPageAtAsync(int pageId, DateTime atUtc)
    {
        var revision = await _db.PageRevisions
            .Where(pr => pr.PageId == pageId && pr.CreatedAtUtc <= atUtc)
            .OrderByDescending(pr => pr.CreatedAtUtc)
            .FirstOrDefaultAsync();

        if (revision == null)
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