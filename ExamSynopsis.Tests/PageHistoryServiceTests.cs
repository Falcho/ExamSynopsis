using ExamSynopsis.Data;
using ExamSynopsis.Models;
using ExamSynopsis.Services;
using Microsoft.EntityFrameworkCore;

namespace ExamSynopsis.Tests;

public class PageHistoryServiceTests : IAsyncLifetime
{
    // Different database from ConcurrentEditTests, because xUnit runs classes in parallel
    private const string ConnectionString =
        "Host=localhost;Port=5434;Database=wiki_service_test;Username=wiki;Password=wiki";

    private readonly User _anna = new() { Name = "Anna" };
    private readonly User _bo = new() { Name = "Bo" };
    private readonly User _carla = new() { Name = "Carla" };

    private static WikiDbContext NewDb() => new(
        new DbContextOptionsBuilder<WikiDbContext>()
            .UseNpgsql(ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options);

    private static DateTime At(int hour) => new(2026, 12, 29, hour, 0, 0, DateTimeKind.Utc);

    public async Task InitializeAsync()
    {
        await using var db = NewDb();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        db.Users.AddRange(_anna, _bo, _carla);
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    // ---------- Model A ----------

    [Fact]
    public async Task ModelA_Create_SavesPageAndTriggerLogsOnce()
    {
        await using var db = NewDb();
        var id = await new AuditedPageService(db)
            .CreatePageAsync("Fredagsbar", "Annas tekst", _anna.Id, At(10));

        await using var check = NewDb();
        var page = await check.AuditedPages.SingleAsync();
        var entry = await check.PageAuditEntries.SingleAsync();

        Assert.Equal(page.Id, id);
        Assert.Equal("Annas tekst", page.Content);
        Assert.Equal("INSERT", entry.Operation);
    }

    [Fact]
    public async Task ModelA_Edit_ChangesPageAndLogsWhoDidIt()
    {
        var id = await AddAuditedPageAsync();

        await using var db = NewDb();
        await new AuditedPageService(db).EditPageAsync(id, "Bos tekst", _bo.Id, At(12));

        await using var check = NewDb();
        var page = await check.AuditedPages.SingleAsync();
        var entry = await check.PageAuditEntries.SingleAsync(e => e.Operation == "UPDATE");

        Assert.Equal("Bos tekst", page.Content);
        Assert.Equal("Annas tekst", entry.OldContent);
        Assert.Equal(_bo.Id, entry.ChangedBy);
        Assert.Equal(At(12), entry.ChangedAtUtc);
    }

    [Fact]
    public async Task ModelA_GetPageAt_ReturnsVersionFromChosenTime()
    {
        var id = await AddAuditedPageAsync();
        await ChangeAuditedPageAsync(id, "Bos tekst", _bo, At(12));
        await ChangeAuditedPageAsync(id, "Carlas tekst", _carla, At(14));

        await using var db = NewDb();
        await AssertHistoryAsync(new AuditedPageService(db), id);
    }

    // ---------- Model B ----------

    [Fact]
    public async Task ModelB_Create_SavesPageWithRevision1()
    {
        await using var db = NewDb();
        var id = await new VersionedPageService(db)
            .CreatePageAsync("Fredagsbar", "Annas tekst", _anna.Id, At(10));

        await using var check = NewDb();
        var page = await check.VersionedPages.SingleAsync();
        var revision = await check.PageRevisions.SingleAsync();

        Assert.Equal(page.Id, id);
        Assert.Equal(page.Id, revision.PageId);
        Assert.Equal(1, revision.RevisionNumber);
        Assert.Equal("Annas tekst", revision.Content);
    }

    [Fact]
    public async Task ModelB_Edit_AddsRevision2AndKeepsRevision1()
    {
        var id = await AddVersionedPageAsync(Revision(1, "Annas tekst", _anna, At(10)));

        await using var db = NewDb();
        await new VersionedPageService(db).EditPageAsync(id, "Bos tekst", _bo.Id, At(12));

        await using var check = NewDb();
        var revisions = await check.PageRevisions.OrderBy(r => r.RevisionNumber).ToListAsync();

        Assert.Equal(2, revisions.Count);
        Assert.Equal("Annas tekst", revisions[0].Content);
        Assert.Equal(2, revisions[1].RevisionNumber);
        Assert.Equal("Bos tekst", revisions[1].Content);
        Assert.Equal(_bo.Id, revisions[1].CreatedBy);
    }

    [Fact]
    public async Task ModelB_GetPageAt_ReturnsVersionFromChosenTime()
    {
        var id = await AddVersionedPageAsync(
            Revision(1, "Annas tekst", _anna, At(10)),
            Revision(2, "Bos tekst", _bo, At(12)),
            Revision(3, "Carlas tekst", _carla, At(14)));

        await using var db = NewDb();
        await AssertHistoryAsync(new VersionedPageService(db), id);
    }

    // ---------- Helpers: set up data without using the services ----------

    private async Task<int> AddAuditedPageAsync()
    {
        await using var db = NewDb();
        var page = new AuditedPage
        {
            Title = "Fredagsbar",
            Content = "Annas tekst",
            UpdatedBy = _anna.Id,
            UpdatedAtUtc = At(10)
        };
        db.AuditedPages.Add(page);
        await db.SaveChangesAsync();
        return page.Id;
    }

    private static async Task ChangeAuditedPageAsync(
        int id, string content, User user, DateTime atUtc)
    {
        await using var db = NewDb();
        var page = await db.AuditedPages.SingleAsync(p => p.Id == id);
        page.Content = content;
        page.UpdatedBy = user.Id;
        page.UpdatedAtUtc = atUtc;
        await db.SaveChangesAsync();
    }

    private static PageRevision Revision(int number, string content, User user, DateTime atUtc) =>
        new()
        {
            RevisionNumber = number,
            Content = content,
            CreatedBy = user.Id,
            CreatedAtUtc = atUtc
        };

    private static async Task<int> AddVersionedPageAsync(params PageRevision[] revisions)
    {
        await using var db = NewDb();
        var page = new VersionedPage { Title = "Fredagsbar", Revisions = [.. revisions] };
        db.VersionedPages.Add(page);
        await db.SaveChangesAsync();
        return page.Id;
    }

    // Same expectations for both models
    private async Task AssertHistoryAsync(IPageHistoryService service, int id)
    {
        Assert.Null(await service.GetPageAtAsync(id, At(9)));            // not created yet
        await AssertVersionAsync(service, id, At(11), "Annas tekst", _anna, At(10));
        await AssertVersionAsync(service, id, At(12), "Bos tekst", _bo, At(12)); // exact time
        await AssertVersionAsync(service, id, At(13), "Bos tekst", _bo, At(12));
        await AssertVersionAsync(service, id, At(15), "Carlas tekst", _carla, At(14));
    }

    private static async Task AssertVersionAsync(IPageHistoryService service, int id,
        DateTime atUtc, string content, User user, DateTime editedAtUtc)
    {
        var version = await service.GetPageAtAsync(id, atUtc);

        Assert.NotNull(version);
        Assert.Equal(content, version.Content);
        Assert.Equal(user.Id, version.EditedBy);
        Assert.Equal(editedAtUtc, version.EditedAtUtc);
    }
}