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
       PageRevision page = await _db.PageRevisions.FirstOrDefaultAsync(page => page.PageId == pageId);

       
    }

    public async Task<PageVersion> GetPageAtAsync(int pageId, DateTime atUtc)
    {

        return await Task.FromResult(PageVersion.);
    }
}

