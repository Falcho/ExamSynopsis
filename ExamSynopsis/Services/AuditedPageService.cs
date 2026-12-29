using System.IO.Compression;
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

<<<<<<< Updated upstream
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
                              .SetProperty(ap => ap.Content, content)
                              .SetProperty(ap => ap.UpdatedBy, userId)
                              .SetProperty(ap => ap.UpdatedAtUtc, atUtc));
            await _db.SaveChangesAsync();
        }
        else
            throw new Exception("Audited page not found");
    }

    public async Task<PageVersion?> GetPageAtAsync(int pageId, DateTime atUtc)
    {
        var historicPage = await _db.PageAuditEntries
<<<<<<< Updated upstream
                           .Where(pae => pae.ChangedAtUtc == atUtc && pae.Id == pageId)
                           .FirstOrDefaultAsync();
      
=======
            .Where(pae => pae.PageId == pageId &&
                          pae.ChangedAtUtc <= atUtc)
            .OrderByDescending(pae => pae.ChangedAtUtc)
            .FirstOrDefaultAsync();

        if (historicPage == null)
            return null;


        var newerHistoricPage = await _db.PageAuditEntries.Where(pae => pae.Id > historicPage.Id && pae.PageId == pageId)
                                                          .OrderBy(pae => pae.Id)
                                                          .FirstOrDefaultAsync();

        if (newerHistoricPage == null)
        {
            var currentPage = await _db.AuditedPages.Where(ap => ap.Id == pageId).FirstOrDefaultAsync(); 
            
            PageVersion newestPageVersion = new PageVersion
            {
                Content = currentPage.Content,
                EditedBy = currentPage.UpdatedBy,
                EditedAtUtc = currentPage.UpdatedAtUtc
            };

            return newestPageVersion;
        }
>>>>>>> Stashed changes

        PageVersion pageVersion = new PageVersion
        {
            Content = newerHistoricPage.OldContent,
            EditedBy = historicPage.ChangedBy,
            EditedAtUtc = historicPage.ChangedAtUtc
        };

        return pageVersion;
    }
}

