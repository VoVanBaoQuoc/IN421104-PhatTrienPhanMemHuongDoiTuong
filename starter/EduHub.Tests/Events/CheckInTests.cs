using EduHub.Domain.Entities;
using FluentAssertions;

namespace EduHub.Tests.Events;

public class CheckInTests
{
    private static readonly DateTime Now = new(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Verify_FirstTime_SetsIsVerifiedTrue()
    {
        // Arrange
        var checkIn = CheckIn.CreateForRegistration(Guid.NewGuid());

        // Act
        checkIn.Verify(Now);

        // Assert
        checkIn.IsVerified.Should().BeTrue();
        checkIn.CheckedInAt.Should().Be(Now);
    }

    [Fact]
    public void Verify_SecondTime_ThrowsInvalidOperation()
    {
        // Arrange
        var checkIn = CheckIn.CreateForRegistration(Guid.NewGuid());
        checkIn.Verify(Now);

        // Act
        var act = () => checkIn.Verify(Now.AddMinutes(1));

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void CreateEvent_WhenNameEmpty_ThrowsArgumentException()
    {
        // Act
        var act = () => Event.Create(" ", Guid.NewGuid(), DateTime.UtcNow, 10);

        // Assert
        act.Should().Throw<ArgumentException>();
    }
}
