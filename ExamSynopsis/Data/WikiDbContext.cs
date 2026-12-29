using ExamSynopsis.Models;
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
        // Id: altid tildelt af databasen
        b.UseIdentityAlwaysColumns();

        // Composite Key
        b.Entity<PageRevision>().HasKey(r => new { r.PageId, r.RevisionNumber });

        // Page -> its history
        b.Entity<VersionedPage>().HasMany(p => p.Revisions).WithOne().HasForeignKey(r => r.PageId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<AuditedPage>().HasMany(p => p.AuditEntries).WithOne().HasForeignKey(r => r.PageId).OnDelete(DeleteBehavior.Restrict);

        // Who did it - User
        b.Entity<AuditedPage>().HasOne<User>().WithMany().HasForeignKey(p => p.UpdatedBy).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PageAuditEntry>().HasOne<User>().WithMany().HasForeignKey(e => e.ChangedBy).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PageRevision>().HasOne<User>().WithMany().HasForeignKey(r => r.CreatedBy).OnDelete(DeleteBehavior.Restrict);

        // Regler, som databasen håndhæver
        b.Entity<PageRevision>().ToTable(t =>
            t.HasCheckConstraint("ck_page_revisions_revision_number", "revision_number > 0"));
        b.Entity<PageAuditEntry>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_page_audit_entries_operation", "operation in ('INSERT', 'UPDATE')");
            t.HasCheckConstraint("ck_page_audit_entries_old_content", "(operation = 'INSERT') = (old_content is null)");
        });
    }
}