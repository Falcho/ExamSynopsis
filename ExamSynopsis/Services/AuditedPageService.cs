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

    public async Task<int> CreatePageAsync(string title, string content, int userId, DateTime atUtc)
    {
        AuditedPage auditedPage = new AuditedPage
        {
            Title = title,
            Content = content,
            UpdatedBy = userId,
            UpdatedAtUtc = atUtc
        };

        await _db.AuditedPages.Where(ap => ap.Title == auditedPage.Title)
                              .ExecuteUpdateAsync(column => column
                              .SetProperty(ap => ap.Content, content));

        await _db.SaveChangesAsync();
        AuditedPage newAuditPage = await _db.AuditedPages
                                   .OrderByDescending(ap => ap.Id)
                                   .FirstOrDefaultAsync();
        if (newAuditPage != null)
            return newAuditPage.Id;
        else
            throw new InvalidOperationException("The audited page was not created.");
    }

    public async Task EditPageAsync(int pageId, string content, int userId, DateTime atUtc)
    {
        AuditedPage auditedPage = await _db.AuditedPages
                                    .Where(ap => ap.Id == pageId)
                                    .OrderByDescending(ap => ap.UpdatedAtUtc)
                                    .FirstOrDefaultAsync();

        if (auditedPage != null)
        {
            await _db.AuditedPages.Where(ap => ap.Id == pageId)
                              .ExecuteUpdateAsync(column => column
                              .SetProperty(ap => ap.Content, content));
            await _db.SaveChangesAsync();
        }
        else
            throw new Exception("Audited page not found");
    }

    public async Task<PageVersion> GetPageAtAsync(int pageId, DateTime atUtc)
    {
        var historicPage = await _db.PageAuditEntries
                           .Where(pae => pae.ChangedAtUtc == atUtc && pae.Id == pageId)
                           .FirstOrDefaultAsync();


        PageVersion pageVersion = new PageVersion
        {
            Content = historicPage.OldContent,
            EditedBy = historicPage.ChangedBy,
            EditedAtUtc = atUtc
        };

        return pageVersion;
    }
}

