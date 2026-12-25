using EduHub.Application.Common;
using EduHub.Application.Events;
using EduHub.Domain.Abstractions;
using EduHub.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EduHub.Tests.Events;

public class EventServiceTests
{
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IClubRepository> _clubs = new();
    private readonly Mock<IRegistrationRepository> _registrations = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly EventService _service;

    public EventServiceTests()
    {
        _service = new EventService(
            _events.Object,
            _clubs.Object,
            _registrations.Object,
            _uow.Object,
            NullLogger<EventService>.Instance);
    }

    [Fact]
    public async Task Create_WithExistingClub_AddsSavesAndReturnsDto()
    {
        var clubId = Guid.NewGuid();
        _clubs.Setup(c => c.ExistsAsync(clubId, default)).ReturnsAsync(true);
        var cmd = new CreateEventCommand("Workshop .NET", "Desc", clubId, "Room A1", DateTime.UtcNow.AddDays(5), 50);

        var dto = await _service.CreateAsync(cmd);

        Assert.Equal("Workshop .NET", dto.Name);
        Assert.Equal(clubId, dto.ClubId);
        Assert.Equal(50, dto.Capacity);
        _events.Verify(e => e.Add(It.IsAny<Event>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Create_WithUnknownClub_ThrowsBusinessRuleException()
    {
        var clubId = Guid.NewGuid();
        _clubs.Setup(c => c.ExistsAsync(clubId, default)).ReturnsAsync(false);
        var cmd = new CreateEventCommand("Workshop .NET", "Desc", clubId, "Room A1", DateTime.UtcNow.AddDays(5), 50);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(cmd));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task Update_WithValidCapacity_UpdatesAndSaves()
    {
        var ev = Event.Create("Old", Guid.NewGuid(), DateTime.UtcNow.AddDays(2), 10);
        _events.Setup(e => e.GetByIdAsync(ev.Id, default)).ReturnsAsync(ev);
        _registrations.Setup(r => r.CountActiveByEventIdAsync(ev.Id, default)).ReturnsAsync(3);

        var cmd = new UpdateEventCommand("New", "New desc", "B101", DateTime.UtcNow.AddDays(7), 5);
        var dto = await _service.UpdateAsync(ev.Id, cmd);

        Assert.Equal("New", dto.Name);
        Assert.Equal(5, dto.Capacity);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Update_CapacityBelowRegistered_ThrowsBusinessRuleException()
    {
        var ev = Event.Create("Old", Guid.NewGuid(), DateTime.UtcNow.AddDays(2), 10);
        _events.Setup(e => e.GetByIdAsync(ev.Id, default)).ReturnsAsync(ev);
        _registrations.Setup(r => r.CountActiveByEventIdAsync(ev.Id, default)).ReturnsAsync(5);

        var cmd = new UpdateEventCommand("New", "New desc", "B101", DateTime.UtcNow.AddDays(7), 4);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UpdateAsync(ev.Id, cmd));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task GetEventsQuery_ClampsPageAndPageSize()
    {
        _events.Setup(e => e.SearchAsync(null, "net", 0, PageRequest.MaxPageSize, default))
            .ReturnsAsync((Array.Empty<Event>(), 0));
        var handler = new GetEventsQueryHandler(_events.Object);

        var result = await handler.HandleAsync(new GetEventsQuery(null, "net", Page: 0, PageSize: 500));

        Assert.Equal(1, result.Page);
        Assert.Equal(PageRequest.MaxPageSize, result.PageSize);
        Assert.Equal(0, result.TotalPages);
        _events.Verify(e => e.SearchAsync(null, "net", 0, PageRequest.MaxPageSize, default), Times.Once);
    }
}
