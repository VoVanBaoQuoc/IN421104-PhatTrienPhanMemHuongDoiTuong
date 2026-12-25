using EduHub.Domain.Entities;
using EduHub.Infrastructure.Reports;
using EduHub.Tests.Support;

namespace EduHub.Tests.Infrastructure;

public class DapperReportTests
{
    [Fact]
    public async Task GetRegistrationSummaryAsync_IncludesEmptyExcludesCancelledAndFiltersMinRegistered()
    {
        await using var sqlite = await SqliteDb.CreateAsync();
        var club = Club.Create("CLB AI", "");
        var fullEvent = Event.Create("Hackathon", club.Id, DateTime.UtcNow.AddDays(5), 2);
        var emptyEvent = Event.Create("Workshop", club.Id, DateTime.UtcNow.AddDays(10), 10);
        var m1 = Member.Create("SV1", "An", "an@dthu.edu.vn");
        var m2 = Member.Create("SV2", "Bình", "binh@dthu.edu.vn");
        var m3 = Member.Create("SV3", "Chi", "chi@dthu.edu.vn");
        sqlite.Context.Clubs.Add(club);
        sqlite.Context.Events.AddRange(fullEvent, emptyEvent);
        sqlite.Context.Members.AddRange(m1, m2, m3);
        var cancelled = Registration.Create(m3.Id, fullEvent.Id);
        cancelled.Cancel();
        sqlite.Context.Registrations.AddRange(
            Registration.Create(m1.Id, fullEvent.Id),
            Registration.Create(m2.Id, fullEvent.Id),
            cancelled);
        await sqlite.Context.SaveChangesAsync();

        var query = new DapperEventReportQuery(sqlite.Context);

        var allRows = await query.GetRegistrationSummaryAsync(0);
        Assert.Equal(2, allRows.Count);
        Assert.Equal("Hackathon", allRows[0].EventName);
        Assert.Equal(2, allRows[0].Registered);
        Assert.Equal(100.0, allRows[0].FillRate);
        Assert.Equal("Workshop", allRows[1].EventName);
        Assert.Equal(0, allRows[1].Registered);
        Assert.Equal(0.0, allRows[1].FillRate);

        var filtered = await query.GetRegistrationSummaryAsync(1);
        Assert.Single(filtered);
        Assert.Equal("Hackathon", filtered[0].EventName);
    }
}
