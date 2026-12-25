using EduHub.Application.Common;
using EduHub.Application.Registrations;
using EduHub.Domain.Abstractions;
using EduHub.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EduHub.Tests.Registrations;

public class RegisterForEventTests
{
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IRegistrationRepository> _registrations = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly RegisterForEventCommandHandler _handler;

    public RegisterForEventTests()
    {
        _handler = new RegisterForEventCommandHandler(
            _events.Object,
            _registrations.Object,
            _uow.Object,
            NullLogger<RegisterForEventCommandHandler>.Instance);
    }

    [Fact]
    public async Task Register_Valid_AddsAndSavesOnce()
    {
        var memberId = Guid.NewGuid();
        var ev = Event.Create("Workshop", Guid.NewGuid(), DateTime.UtcNow.AddDays(1), 2);
        _events.Setup(e => e.GetByIdAsync(ev.Id, default)).ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, default)).ReturnsAsync(true);
        _registrations.Setup(r => r.ExistsAsync(memberId, ev.Id, default)).ReturnsAsync(false);
        _registrations.Setup(r => r.CountActiveByEventIdAsync(ev.Id, default)).ReturnsAsync(1);

        var dto = await _handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id));

        Assert.Equal(ev.Id, dto.EventId);
        Assert.Equal(memberId, dto.MemberId);
        Assert.Equal("Pending", dto.Status);
        _registrations.Verify(r => r.Add(It.IsAny<Registration>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Register_UnknownEvent_ThrowsNotFound()
    {
        var eventId = Guid.NewGuid();
        _events.Setup(e => e.GetByIdAsync(eventId, default)).ReturnsAsync((Event?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _handler.HandleAsync(new RegisterForEventCommand(Guid.NewGuid(), eventId)));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task Register_UnknownMember_ThrowsNotFound()
    {
        var memberId = Guid.NewGuid();
        var ev = Event.Create("Workshop", Guid.NewGuid(), DateTime.UtcNow.AddDays(1), 10);
        _events.Setup(e => e.GetByIdAsync(ev.Id, default)).ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, default)).ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id)));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task Register_Duplicate_ThrowsConflict()
    {
        var memberId = Guid.NewGuid();
        var ev = Event.Create("Workshop", Guid.NewGuid(), DateTime.UtcNow.AddDays(1), 10);
        _events.Setup(e => e.GetByIdAsync(ev.Id, default)).ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, default)).ReturnsAsync(true);
        _registrations.Setup(r => r.ExistsAsync(memberId, ev.Id, default)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(
            () => _handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id)));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task Register_WhenFull_ThrowsBusinessRule()
    {
        var memberId = Guid.NewGuid();
        var ev = Event.Create("Hackathon", Guid.NewGuid(), DateTime.UtcNow.AddDays(1), 2);
        _events.Setup(e => e.GetByIdAsync(ev.Id, default)).ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, default)).ReturnsAsync(true);
        _registrations.Setup(r => r.ExistsAsync(memberId, ev.Id, default)).ReturnsAsync(false);
        _registrations.Setup(r => r.CountActiveByEventIdAsync(ev.Id, default)).ReturnsAsync(2);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id)));
        Assert.Equal("Sự kiện đã đạt giới hạn.", ex.Message);
        _registrations.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task Cancel_ValidRegistration_SetsCancelledAndSavesOnce()
    {
        var reg = Registration.Create(Guid.NewGuid(), Guid.NewGuid());
        _registrations.Setup(r => r.GetAsync(reg.EventId, reg.Id, default)).ReturnsAsync(reg);
        var cancelHandler = new CancelRegistrationCommandHandler(
            _registrations.Object,
            _uow.Object,
            NullLogger<CancelRegistrationCommandHandler>.Instance);

        await cancelHandler.HandleAsync(reg.EventId, reg.Id);

        Assert.Equal("Cancelled", reg.Status);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }
}
