using EduHub.Application.CheckIns;
using EduHub.Domain.Entities;
using EduHub.Tests.Support;
using Moq;
using Xunit;

namespace EduHub.Tests.CheckIns;

public class CheckInServiceTests
{
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 10, 12, 8, 0, 0, TimeSpan.Zero));
    private readonly Mock<IQrTokenService> _qr = new();
    private readonly Mock<ICheckInRepository> _repo = new();
    private readonly CheckInService _service;

    public CheckInServiceTests()
    {
        _service = new CheckInService(_qr.Object, _repo.Object, _clock);
    }

    [Fact]
    public async Task CheckIn_WhenEventMissing_ReturnsEventNotFound()
    {
        var eventId = Guid.NewGuid();
        _repo.Setup(r => r.EventExistsAsync(eventId, default)).ReturnsAsync(false);

        var result = await _service.CheckInAsync(Guid.NewGuid(), eventId, "any");

        Assert.Equal(CheckInOutcome.EventNotFound, result.Outcome);
    }

    [Fact]
    public async Task CheckIn_WhenQrExpired_ReturnsExpiredQr()
    {
        var eventId = Guid.NewGuid();
        Guid outId = eventId;
        _repo.Setup(r => r.EventExistsAsync(eventId, default)).ReturnsAsync(true);
        _qr.Setup(q => q.Validate("expired", out outId)).Returns(QrValidation.Expired);

        var result = await _service.CheckInAsync(Guid.NewGuid(), eventId, "expired");

        Assert.Equal(CheckInOutcome.ExpiredQr, result.Outcome);
    }

    [Fact]
    public async Task CheckIn_WhenQrForDifferentEvent_ReturnsInvalidQr()
    {
        var eventId = Guid.NewGuid();
        Guid otherId = Guid.NewGuid();
        _repo.Setup(r => r.EventExistsAsync(eventId, default)).ReturnsAsync(true);
        _qr.Setup(q => q.Validate("wrong-event", out otherId)).Returns(QrValidation.Valid);

        var result = await _service.CheckInAsync(Guid.NewGuid(), eventId, "wrong-event");

        Assert.Equal(CheckInOutcome.InvalidQr, result.Outcome);
    }

    [Fact]
    public async Task CheckIn_WhenNotRegisteredOrCancelled_ReturnsNotRegistered()
    {
        var eventId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        Guid outId = eventId;
        _repo.Setup(r => r.EventExistsAsync(eventId, default)).ReturnsAsync(true);
        _qr.Setup(q => q.Validate("valid", out outId)).Returns(QrValidation.Valid);

        var cancelled = Registration.Create(memberId, eventId);
        cancelled.Cancel();
        _repo.Setup(r => r.FindRegistrationAsync(memberId, eventId, default)).ReturnsAsync(cancelled);

        var result = await _service.CheckInAsync(memberId, eventId, "valid");

        Assert.Equal(CheckInOutcome.NotRegistered, result.Outcome);
    }

    [Fact]
    public async Task CheckIn_WhenAlreadyCheckedIn_ReturnsAlreadyCheckedIn()
    {
        var eventId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        Guid outId = eventId;
        var reg = Registration.Create(memberId, eventId);
        reg.Confirm();
        _repo.Setup(r => r.EventExistsAsync(eventId, default)).ReturnsAsync(true);
        _qr.Setup(q => q.Validate("valid", out outId)).Returns(QrValidation.Valid);
        _repo.Setup(r => r.FindRegistrationAsync(memberId, eventId, default)).ReturnsAsync(reg);
        _repo.Setup(r => r.CheckInExistsAsync(reg.Id, default)).ReturnsAsync(true);

        var result = await _service.CheckInAsync(memberId, eventId, "valid");

        Assert.Equal(CheckInOutcome.AlreadyCheckedIn, result.Outcome);
    }

    [Fact]
    public async Task CheckIn_WhenValid_SavesAndReturnsSuccess()
    {
        var eventId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        Guid outId = eventId;
        var reg = Registration.Create(memberId, eventId);
        reg.Confirm();
        _repo.Setup(r => r.EventExistsAsync(eventId, default)).ReturnsAsync(true);
        _qr.Setup(q => q.Validate("valid", out outId)).Returns(QrValidation.Valid);
        _repo.Setup(r => r.FindRegistrationAsync(memberId, eventId, default)).ReturnsAsync(reg);
        _repo.Setup(r => r.CheckInExistsAsync(reg.Id, default)).ReturnsAsync(false);

        var result = await _service.CheckInAsync(memberId, eventId, "valid");

        Assert.Equal(CheckInOutcome.Success, result.Outcome);
        Assert.Equal(_clock.GetUtcNow().UtcDateTime, result.CheckedInAt);
        _repo.Verify(r => r.AddAsync(It.Is<CheckIn>(c => c.RegistrationId == reg.Id && c.IsVerified), default), Times.Once);
    }
}
