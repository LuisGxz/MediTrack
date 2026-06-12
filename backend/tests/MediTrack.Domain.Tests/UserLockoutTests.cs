using MediTrack.Domain.Entities;

namespace MediTrack.Domain.Tests;

public class UserLockoutTests
{
    private static readonly DateTime Now = new(2026, 6, 12, 10, 0, 0, DateTimeKind.Utc);

    private static User Create() => new()
    {
        Email = "test@meditrack.dev",
        FullName = "Test User",
        PasswordHash = "hash"
    };

    [Fact]
    public void FifthFailedLogin_LocksAccount()
    {
        var user = Create();
        for (var i = 0; i < User.MaxFailedLoginAttempts; i++)
            user.RegisterFailedLogin(Now);

        Assert.True(user.IsLockedOut(Now));
        Assert.False(user.IsLockedOut(Now.Add(User.LockoutDuration).AddSeconds(1)));
    }

    [Fact]
    public void FourFailedLogins_DoNotLock()
    {
        var user = Create();
        for (var i = 0; i < User.MaxFailedLoginAttempts - 1; i++)
            user.RegisterFailedLogin(Now);

        Assert.False(user.IsLockedOut(Now));
    }

    [Fact]
    public void SuccessfulLogin_ResetsCounterAndLockout()
    {
        var user = Create();
        for (var i = 0; i < User.MaxFailedLoginAttempts; i++)
            user.RegisterFailedLogin(Now);

        user.RegisterSuccessfulLogin();

        Assert.False(user.IsLockedOut(Now));
        Assert.Equal(0, user.FailedLoginCount);
    }
}
