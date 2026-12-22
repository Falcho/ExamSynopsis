using ExamSynopsis.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ExamSynopsis.Data;

public class WikiDbContext(DbContextOptions<WikiDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<AuditedPage> AuditedPages => Set<AuditedPage>();
    public DbSet<PageAuditEntry> PageAuditEntries => Set<PageAuditEntry>();
    public DbSet<VersionedPage> VersionedPages => Set<VersionedPage>();
    public DbSet<PageRevision> PageRevisions => Set<PageRevision>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Composite Key
        b.Entity<PageRevision>().HasKey(r => new { r.PageId, r.RevisionNumber }); //composite key

        // Page -> its history
        b.Entity<VersionedPage>().HasMany(p => p.Revisions).WithOne().HasForeignKey(r => r.PageId);
        b.Entity<AuditedPage>().HasMany(p => p.AuditEntries).WithOne().HasForeignKey(r => r.PageId);

        // Who did it - User
        b.Entity<AuditedPage>().HasOne<User>().WithMany().HasForeignKey(p => p.UpdatedBy);
        b.Entity<PageAuditEntry>().HasOne<User>().WithMany().HasForeignKey(e => e.ChangedBy);
        b.Entity<PageRevision>().HasOne<User>().WithMany().HasForeignKey(r => r.CreatedBy);
    }
}