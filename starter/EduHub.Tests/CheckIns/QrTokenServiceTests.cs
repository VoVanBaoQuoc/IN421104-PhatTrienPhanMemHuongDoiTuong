using EduHub.Application.CheckIns;
using EduHub.Infrastructure.Auth;
using EduHub.Tests.Support;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace EduHub.Tests.CheckIns;

public class QrTokenServiceTests
{
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 10, 12, 8, 0, 0, TimeSpan.Zero));
    private readonly QrTokenService _service;

    public QrTokenServiceTests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["QrSettings:Secret"] = "test-qr-secret-key-at-least-32-bytes-long!"
            })
            .Build();
        _service = new QrTokenService(config, _clock);
    }

    [Fact]
    public void Validate_FreshToken_IsValidAndReturnsEventId()
    {
        var eventId = Guid.NewGuid();
        var qr = _service.Generate(eventId);

        var status = _service.Validate(qr.Payload, out var parsedEventId);

        Assert.Equal(QrValidation.Valid, status);
        Assert.Equal(eventId, parsedEventId);
    }

    [Fact]
    public void Validate_After15Minutes_IsExpired()
    {
        var eventId = Guid.NewGuid();
        var qr = _service.Generate(eventId);

        _clock.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(1));
        var status = _service.Validate(qr.Payload, out _);

        Assert.Equal(QrValidation.Expired, status);
    }

    [Fact]
    public void Validate_TamperedBody_IsInvalid()
    {
        var qr1 = _service.Generate(Guid.NewGuid());
        var qr2 = _service.Generate(Guid.NewGuid());
        var tampered = $"{qr1.Payload.Split('.')[0]}.{qr2.Payload.Split('.')[1]}";

        var status = _service.Validate(tampered, out var parsedEventId);

        Assert.Equal(QrValidation.Invalid, status);
        Assert.Equal(Guid.Empty, parsedEventId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("no-dot-here")]
    [InlineData("not!base64.also!bad")]
    [InlineData("a.b.c")]
    public void Validate_MalformedPayload_ReturnsInvalid(string payload)
    {
        var status = _service.Validate(payload, out var parsedEventId);

        Assert.Equal(QrValidation.Invalid, status);
        Assert.Equal(Guid.Empty, parsedEventId);
    }
}
