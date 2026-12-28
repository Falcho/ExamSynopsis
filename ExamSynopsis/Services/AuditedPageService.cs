using ExamSynopsis.Data;
using ExamSynopsis.Migrations;
using ExamSynopsis.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace ExamSynopsis.Services;

public class AuditedPageService : IPageHistoryService
{

    private WikiDbContext _db;

    public AuditedPageService(WikiDbContext db)
    {
        _db = db;
    }

    public async Task CreatePageAsync(string title, string content, int userId, DateTime atUtc)
    {
        AuditedPage auditedPage = new AuditedPage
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
        await _db.AuditedPages.AddAsync(auditedPage);
        await _db.SaveChangesAsync();
    }

    public async Task EditPageAsync(int pageId, string content, int userId, DateTime atUtc)
    {
        VersionedPage pageVersion = await _db.VersionedPages.Where(pv => pv.Id == pageId)
                                                            .OrderByDescending(pv => pv.Revisions)
                                                            .FirstOrDefaultAsync();
        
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
    }

    public async Task<PageVersion> GetPageAtAsync(int pageId, DateTime atUtc)
    {
        PageVersion pageVersion = new PageVersion
        {
            
        };

        return pageVersion;
    }
}

