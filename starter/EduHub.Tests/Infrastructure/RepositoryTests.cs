using EduHub.Domain.Entities;
using EduHub.Infrastructure.Repositories;
using EduHub.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Tests.Infrastructure;

public class RepositoryTests
{
    [Fact]
    public async Task SeedAsync_IsIdempotent()
    {
        await using var sqlite = await SqliteDb.CreateAsync();
        await sqlite.Context.SeedAsync();
        await sqlite.Context.SeedAsync();

        Assert.Equal(3, await sqlite.Context.Clubs.CountAsync());
        Assert.Equal(2, await sqlite.Context.Events.CountAsync());
        Assert.Equal(3, await sqlite.Context.Members.CountAsync());
    }

    [Fact]
    public async Task ClubRepository_Search_FiltersSortsAndPages()
    {
        await using var sqlite = await SqliteDb.CreateAsync();
        sqlite.Context.Clubs.AddRange(
            Club.Create("CLB Alpha", "a"),
            Club.Create("CLB Beta", "b"),
            Club.Create("CLB Gamma", "c"),
            Club.Create("Nhóm Âm nhạc", "d"));
        await sqlite.Context.SaveChangesAsync();

        var repo = new EfClubRepository(sqlite.Context);
        var (items, total) = await repo.SearchAsync("clb", skip: 1, take: 2);

        Assert.Equal(3, total);
        Assert.Equal(2, items.Count);
        Assert.Equal("CLB Beta", items[0].Name);
        Assert.Equal("CLB Gamma", items[1].Name);
    }

    [Fact]
    public async Task EventRepository_Search_FiltersByClubAndKeywordAndPages()
    {
        await using var sqlite = await SqliteDb.CreateAsync();
        var clubA = Club.Create("Club A", "");
        var clubB = Club.Create("Club B", "");
        sqlite.Context.Clubs.AddRange(clubA, clubB);
        var baseTime = DateTime.UtcNow.AddDays(1);
        sqlite.Context.Events.AddRange(
            Event.Create("Workshop 1", clubA.Id, baseTime.AddHours(2), 10),
            Event.Create("Workshop 2", clubA.Id, baseTime.AddHours(1), 10),
            Event.Create("Seminar", clubA.Id, baseTime.AddHours(3), 10),
            Event.Create("Workshop B", clubB.Id, baseTime, 10));
        await sqlite.Context.SaveChangesAsync();

        var repo = new EfEventRepository(sqlite.Context);
        var (items, total) = await repo.SearchAsync(clubA.Id, "workshop", skip: 0, take: 1);

        Assert.Equal(2, total);
        Assert.Single(items);
        Assert.Equal("Workshop 2", items[0].Name);
    }

    [Fact]
    public async Task RegistrationRepository_CountsActiveJoinsMembersAndEnforcesUniqueIndex()
    {
        await using var sqlite = await SqliteDb.CreateAsync();
        var club = Club.Create("Tech", "");
        var ev = Event.Create("Workshop", club.Id, DateTime.UtcNow.AddDays(1), 10);
        var m1 = Member.Create("SV1", "An", "an@dthu.edu.vn");
        var m2 = Member.Create("SV2", "Bình", "binh@dthu.edu.vn");
        sqlite.Context.Clubs.Add(club);
        sqlite.Context.Events.Add(ev);
        sqlite.Context.Members.AddRange(m1, m2);
        var r1 = Registration.Create(m1.Id, ev.Id);
        var r2 = Registration.Create(m2.Id, ev.Id);
        r2.Cancel();
        sqlite.Context.Registrations.AddRange(r1, r2);
        await sqlite.Context.SaveChangesAsync();

        var repo = new EfRegistrationRepository(sqlite.Context);
        Assert.Equal(1, await repo.CountActiveByEventIdAsync(ev.Id));
        Assert.True(await repo.ExistsAsync(m1.Id, ev.Id));
        var list = await repo.GetByEventAsync(ev.Id);
        Assert.Equal(2, list.Count);
        Assert.Equal("An", list[0].Member.FullName);

        // Unique index (MemberId, EventId)
        sqlite.Context.Registrations.Add(Registration.Create(m1.Id, ev.Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => sqlite.Context.SaveChangesAsync());
    }
}
