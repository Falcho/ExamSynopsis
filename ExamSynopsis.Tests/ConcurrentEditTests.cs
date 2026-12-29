using Microsoft.EntityFrameworkCore;
using ExamSynopsis.Models;
using ExamSynopsis.Data;
using Npgsql;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace ExamSynopsis.Tests;

public class ConcurrentEditTests : IAsyncLifetime
{
    // Own database so the tests never touch the normal data
    private const string ConnectionString =
        "Host=localhost;Port=5434;Database=wiki_test;Username=wiki;Password=wiki";

    private static readonly DateTime Start = new(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);

    private readonly User _anna = new() { Name = "Anna" };
    private readonly User _bo = new() { Name = "Bo" };
    private readonly User _carla = new() { Name = "Carla" };

    private static WikiDbContext NewDb() => new(
        new DbContextOptionsBuilder<WikiDbContext>()
        .UseNpgsql(ConnectionString)
        .UseSnakeCaseNamingConvention()
        .Options);

    // Runs before each test: fresh database with three users
    public async Task InitializeAsync()
    {
        await using var db = NewDb();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        db.Users.AddRange(_anna, _bo, _carla);
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    //Model A
    //_____________________________________________________________________________________________________________
    [Fact]
    public async Task ModelA_lastSaveWins_ButLogKeppsOverwrittenText()
    {
        // Arrange: Anna creates the page, Bo and Carla both open it
        await using var db = NewDb();
        db.AuditedPages.Add(new AuditedPage
        {
            Title = "Åbningstider",
            Content = "Åbner kl. 15",
            UpdatedBy = _anna.Id,
            UpdatedAtUtc = Start
        });
        await db.SaveChangesAsync();

        await using var boDb = NewDb();
        await using var carlaDb = NewDb();
        var boPage = await boDb.AuditedPages.SingleAsync();
        var carlaPage = await carlaDb.AuditedPages.SingleAsync();

        boPage.Content = "Bos tekst";
        boPage.UpdatedBy = _bo.Id;
        boPage.UpdatedAtUtc = Start.AddHours(2);

        carlaPage.Content = "Carlas tekst";
        carlaPage.UpdatedBy = _bo.Id;
        carlaPage.UpdatedAtUtc = Start.AddHours(2);

        await Task.WhenAll(boDb.SaveChangesAsync(), carlaDb.SaveChangesAsync());

        await using var check = NewDb();
        var page = await check.AuditedPages.SingleAsync();
        var log = await check.PageAuditEntries.ToListAsync();
        var overwritten = page.Content == "Bos tekst" ? "Carlas tekst" : "Bos tekst";

        Assert.Equal(3, log.Count);
        Assert.Contains(log, e => e.OldContent == overwritten);
    }
    //_____________________________________________________________________________________________________________

    //Model B
    //_____________________________________________________________________________________________________________
    [Fact]
    public async Task ModelB_SameRevisionNumber_OnlyOneIsSaved()
    {
        // Arrange: Anna creates the page with revision 1
        await using var db = NewDb();
        var page = new VersionedPage
        {
            Title = "Åbningstider",
            Revisions =
            [
                new PageRevision{
                    RevisionNumber = 1, Content = "Åbner kl. 15",
                    CreatedBy = _anna.Id, CreatedAtUtc = Start
                }
            ]
        };
        db.VersionedPages.Add(page);
        await db.SaveChangesAsync();

        // Act: both saw revision 1, so both try to save revision 2
        var result = await Task.WhenAll(
            TrySaveRevision2(page.Id, _bo.Id, "Bos tekst"),
            TrySaveRevision2(page.Id, _carla.Id, "Carlas tekst")
        );
    }
    private static async Task<bool> TrySaveRevision2(int pageId, int userId, string content)
    {
        await using var db = NewDb();
        db.PageRevisions.Add(new PageRevision
        {
            PageId = pageId,
            RevisionNumber = 2,
            Content = content,
            CreatedBy = userId,
            CreatedAtUtc = Start.AddHours(2)
        });

        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false; // the composite key rejected the duplicate
        }
    }
    //_____________________________________________________________________________________________________________
}