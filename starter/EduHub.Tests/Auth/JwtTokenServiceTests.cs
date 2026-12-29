using System.IdentityModel.Tokens.Jwt;
using EduHub.Infrastructure.Auth;
using EduHub.Tests.Support;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace EduHub.Tests.Auth;

public class JwtTokenServiceTests
{
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 10, 12, 8, 0, 0, TimeSpan.Zero));

    [Fact]
    public void GenerateAccessToken_WithShortSecret_ThrowsInvalidOperationException()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["JwtSettings:Secret"] = "too-short" })
            .Build();
        var service = new JwtTokenService(config, _clock);

        Assert.Throws<InvalidOperationException>(() => service.GenerateAccessToken(TestAccounts.Member()));
    }

    [Fact]
    public void GenerateAccessToken_ContainsExpectedClaimsAndExpiry()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:Secret"] = "test-jwt-secret-key-at-least-32-bytes-long!",
                ["JwtSettings:Issuer"] = "EduHub",
                ["JwtSettings:Audience"] = "EduHub",
                ["JwtSettings:ExpiryMinutes"] = "60"
            })
            .Build();
        var account = TestAccounts.Member();
        var service = new JwtTokenService(config, _clock);

        var raw = service.GenerateAccessToken(account);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(raw);

        Assert.Equal("EduHub", jwt.Issuer);
        Assert.Contains("EduHub", jwt.Audiences);
        Assert.Equal(account.Id.ToString(), jwt.Subject);
        Assert.Equal(account.Email, jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Contains(jwt.Claims, c => c.Type == "role" && c.Value == "Member");
        Assert.Contains(jwt.Claims, c => c.Type == "permission" && c.Value == "qr.issue");
        Assert.False(string.IsNullOrEmpty(jwt.Id));
        Assert.Equal(_clock.GetUtcNow().UtcDateTime.AddMinutes(60), jwt.ValidTo);
    }
}
