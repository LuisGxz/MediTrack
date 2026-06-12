using FluentValidation;
using MediTrack.Application.Auth;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using MediTrack.Infrastructure.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MediTrack.Application.Tests.Auth;

public class AuthServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 6, 12, 10, 0, 0, DateTimeKind.Utc);

    private readonly TestDb _db = new();
    private readonly FixedClock _clock = new(Now);
    private readonly AuthService _sut;
    private readonly PasswordHasherService _hasher = new();

    public AuthServiceTests()
    {
        var jwt = new JwtTokenService(Options.Create(new JwtOptions
        {
            Secret = "test-secret-key-that-is-long-enough-for-hmac-sha256!"
        }));
        _sut = new AuthService(_db.Context, _hasher, jwt, _clock,
            new RegisterValidator(), new LoginValidator(), new RefreshValidator());
    }

    public void Dispose() => _db.Dispose();

    private static RegisterRequest ValidRegister(string email = "ana@test.dev") =>
        new(email, "Passw0rdOk", "Ana Pérez", new DateOnly(1990, 5, 20), null);

    [Fact]
    public async Task Register_CreatesPatientUserWithProfileAndTokens()
    {
        var response = await _sut.RegisterAsync(ValidRegister());

        Assert.Equal("Patient", response.User.Role);
        Assert.NotNull(response.User.PatientProfileId);
        Assert.NotEmpty(response.AccessToken);
        Assert.NotEmpty(response.RefreshToken);

        var profile = await _db.Context.PatientProfiles.SingleAsync();
        Assert.Matches(@"^PT-\d{5}$", profile.PatientCode);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Conflicts()
    {
        await _sut.RegisterAsync(ValidRegister());
        await Assert.ThrowsAsync<ConflictException>(() => _sut.RegisterAsync(ValidRegister()));
    }

    [Fact]
    public async Task Register_WeakPassword_FailsValidation()
    {
        var request = ValidRegister() with { Password = "short" };
        await Assert.ThrowsAsync<ValidationException>(() => _sut.RegisterAsync(request));
    }

    [Fact]
    public async Task Login_GoodCredentials_ReturnsTokens()
    {
        await _sut.RegisterAsync(ValidRegister());
        var response = await _sut.LoginAsync(new LoginRequest("ana@test.dev", "Passw0rdOk"));
        Assert.NotEmpty(response.AccessToken);
    }

    [Fact]
    public async Task Login_WrongPassword_SameErrorAsUnknownEmail()
    {
        await _sut.RegisterAsync(ValidRegister());

        var wrongPass = await Assert.ThrowsAsync<UnauthorizedException>(
            () => _sut.LoginAsync(new LoginRequest("ana@test.dev", "WrongPass1")));
        var unknown = await Assert.ThrowsAsync<UnauthorizedException>(
            () => _sut.LoginAsync(new LoginRequest("nobody@test.dev", "WrongPass1")));

        Assert.Equal(unknown.Message, wrongPass.Message);
    }

    [Fact]
    public async Task Login_FiveFailures_LocksAccount()
    {
        await _sut.RegisterAsync(ValidRegister());

        for (var i = 0; i < User.MaxFailedLoginAttempts; i++)
            await Assert.ThrowsAsync<UnauthorizedException>(
                () => _sut.LoginAsync(new LoginRequest("ana@test.dev", "WrongPass1")));

        // Even the correct password is rejected while locked.
        var ex = await Assert.ThrowsAsync<UnauthorizedException>(
            () => _sut.LoginAsync(new LoginRequest("ana@test.dev", "Passw0rdOk")));
        Assert.Contains("locked", ex.Message, StringComparison.OrdinalIgnoreCase);

        // After the lockout window it works again.
        _clock.UtcNow = Now.Add(User.LockoutDuration).AddMinutes(1);
        var response = await _sut.LoginAsync(new LoginRequest("ana@test.dev", "Passw0rdOk"));
        Assert.NotEmpty(response.AccessToken);
    }

    [Fact]
    public async Task Refresh_RotatesToken_OldOneStopsWorking()
    {
        var first = await _sut.RegisterAsync(ValidRegister());

        var second = await _sut.RefreshAsync(new RefreshRequest(first.RefreshToken));
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _sut.RefreshAsync(new RefreshRequest(first.RefreshToken)));
    }

    [Fact]
    public async Task Refresh_ExpiredToken_Rejected()
    {
        var auth = await _sut.RegisterAsync(ValidRegister());
        _clock.UtcNow = Now.AddDays(8);
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _sut.RefreshAsync(new RefreshRequest(auth.RefreshToken)));
    }

    [Fact]
    public async Task Logout_RevokesToken_AndIsIdempotent()
    {
        var auth = await _sut.RegisterAsync(ValidRegister());

        await _sut.LogoutAsync(new RefreshRequest(auth.RefreshToken));
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _sut.RefreshAsync(new RefreshRequest(auth.RefreshToken)));

        await _sut.LogoutAsync(new RefreshRequest(auth.RefreshToken));
        await _sut.LogoutAsync(new RefreshRequest("never-existed"));
    }

    [Fact]
    public async Task AccessToken_CarriesRoleClaim()
    {
        var doctorUser = new User
        {
            Email = "doc@test.dev",
            FullName = "Dr. Walsh",
            PasswordHash = _hasher.Hash("Passw0rdOk"),
            Role = UserRole.Doctor
        };
        _db.Context.Users.Add(doctorUser);
        await _db.Context.SaveChangesAsync();

        var response = await _sut.LoginAsync(new LoginRequest("doc@test.dev", "Passw0rdOk"));
        Assert.Equal("Doctor", response.User.Role);

        var payload = System.Text.Json.JsonDocument.Parse(
            Convert.FromBase64String(PadBase64(response.AccessToken.Split('.')[1])));
        Assert.Equal("Doctor", payload.RootElement
            .GetProperty("http://schemas.microsoft.com/ws/2008/06/identity/claims/role").GetString());
    }

    private static string PadBase64(string s) =>
        (s.Replace('-', '+').Replace('_', '/') + new string('=', (4 - s.Length % 4) % 4));
}
