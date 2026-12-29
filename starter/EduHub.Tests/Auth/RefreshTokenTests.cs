using EduHub.Application.Abstractions;
using EduHub.Application.Auth;
using EduHub.Tests.Support;
using Moq;
using Xunit;

namespace EduHub.Tests.Auth;

public class RefreshTokenTests
{
    private readonly Account _account = TestAccounts.Member();
    private readonly InMemoryRefreshTokenStore _store = new();
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 10, 12, 8, 0, 0, TimeSpan.Zero));
    private readonly LoginCommandHandler _loginHandler;
    private readonly RefreshCommandHandler _refreshHandler;

    public RefreshTokenTests()
    {
        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(a => a.FindByEmailAsync(_account.Email, default)).ReturnsAsync(_account);
        accounts.Setup(a => a.FindByIdAsync(_account.Id, default)).ReturnsAsync(_account);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify(It.IsAny<string>(), _account.PasswordHash)).Returns(true);

        var tokens = new Mock<ITokenService>();
        tokens.Setup(t => t.ExpiresInSeconds).Returns(3600);
        tokens.Setup(t => t.RefreshTokenDays).Returns(7);
        tokens.Setup(t => t.GenerateAccessToken(_account)).Returns("jwt-access-token");

        _loginHandler = new LoginCommandHandler(accounts.Object, hasher.Object, tokens.Object, _store, _clock);
        _refreshHandler = new RefreshCommandHandler(accounts.Object, tokens.Object, _store, _clock);
    }

    [Fact]
    public async Task Refresh_WithValidToken_ReturnsNewPairAndRevokesOld()
    {
        var first = await _loginHandler.HandleAsync(new LoginCommand(_account.Email, "pass"));
        var storedA = _store.Tokens[0];

        var second = await _refreshHandler.HandleAsync(new RefreshCommand(first.RefreshToken));

        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        Assert.True(storedA.IsRevoked);
        Assert.Equal(2, _store.Tokens.Count);
        Assert.False(_store.Tokens[1].IsRevoked);
    }

    [Fact]
    public async Task Refresh_ReusingOldToken_RevokesWholeSession()
    {
        var first = await _loginHandler.HandleAsync(new LoginCommand(_account.Email, "pass"));
        var second = await _refreshHandler.HandleAsync(new RefreshCommand(first.RefreshToken));

        // Reuse revoked token A -> throws and revokes token B too
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _refreshHandler.HandleAsync(new RefreshCommand(first.RefreshToken)));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _refreshHandler.HandleAsync(new RefreshCommand(second.RefreshToken)));

        Assert.All(_store.Tokens, t => Assert.True(t.IsRevoked));
    }

    [Fact]
    public async Task Refresh_AfterExpiry_IsRejected()
    {
        var first = await _loginHandler.HandleAsync(new LoginCommand(_account.Email, "pass"));
        _clock.Advance(TimeSpan.FromDays(8));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _refreshHandler.HandleAsync(new RefreshCommand(first.RefreshToken)));
    }

    [Fact]
    public async Task Logout_RevokesTokenAndUnknownTokenDoesNotThrow()
    {
        var first = await _loginHandler.HandleAsync(new LoginCommand(_account.Email, "pass"));

        await _refreshHandler.LogoutAsync(new RefreshCommand(first.RefreshToken));
        Assert.True(_store.Tokens[0].IsRevoked);

        // Unknown token should succeed silently
        await _refreshHandler.LogoutAsync(new RefreshCommand("non-existent-token"));
    }
}
