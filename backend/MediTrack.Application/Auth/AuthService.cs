using System.Security.Cryptography;
using FluentValidation;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using MediTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Auth;

public class AuthService(
    IAppDbContext db,
    IPasswordHasherService hasher,
    IJwtTokenService jwt,
    IClock clock,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IValidator<RefreshRequest> refreshValidator)
{
    /// <summary>Self-service registration is for patients only; doctors and admins are provisioned by an admin.</summary>
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await registerValidator.ValidateAndThrowAsync(request, ct);
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("An account with this email already exists.");

        var user = new User
        {
            Email = email,
            FullName = request.FullName.Trim(),
            PasswordHash = hasher.Hash(request.Password),
            PatientProfile = null
        };
        db.Users.Add(user);
        var profile = new PatientProfile
        {
            UserId = user.Id,
            PatientCode = await GeneratePatientCodeAsync(ct),
            DateOfBirth = request.DateOfBirth,
            Phone = request.Phone
        };
        db.PatientProfiles.Add(profile);

        var response = Issue(user, doctorProfileId: null, patientProfileId: profile.Id);
        await db.SaveChangesAsync(ct);
        return response;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);
        var normalized = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users
            .Include(u => u.DoctorProfile)
            .Include(u => u.PatientProfile)
            .FirstOrDefaultAsync(u => u.Email == normalized, ct);

        // Same error for unknown email and wrong password: do not leak which accounts exist.
        if (user is null)
            throw new UnauthorizedException("Invalid email or password.");

        if (user.IsLockedOut(clock.UtcNow))
            throw new UnauthorizedException("Account temporarily locked. Try again later.");

        if (!hasher.Verify(user.PasswordHash, request.Password))
        {
            user.RegisterFailedLogin(clock.UtcNow);
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedException("Invalid email or password.");
        }

        user.RegisterSuccessfulLogin();
        var response = Issue(user, user.DoctorProfile?.Id, user.PatientProfile?.Id);
        await db.SaveChangesAsync(ct);
        return response;
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        await refreshValidator.ValidateAndThrowAsync(request, ct);
        var hash = jwt.HashRefreshToken(request.RefreshToken);
        var stored = await db.RefreshTokens
            .Include(t => t.User!).ThenInclude(u => u.DoctorProfile)
            .Include(t => t.User!).ThenInclude(u => u.PatientProfile)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (stored?.User is null || !stored.IsActive(clock.UtcNow))
            throw new UnauthorizedException("Invalid or expired refresh token.");

        var response = Issue(stored.User, stored.User.DoctorProfile?.Id, stored.User.PatientProfile?.Id);
        stored.Revoke(clock.UtcNow, replacedByTokenHash: jwt.HashRefreshToken(response.RefreshToken));
        await db.SaveChangesAsync(ct);
        return response;
    }

    public async Task LogoutAsync(RefreshRequest request, CancellationToken ct = default)
    {
        var hash = jwt.HashRefreshToken(request.RefreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (stored is not null && stored.IsActive(clock.UtcNow))
        {
            stored.Revoke(clock.UtcNow);
            await db.SaveChangesAsync(ct);
        }
        // Unknown/already-revoked tokens are a no-op: logout must be idempotent.
    }

    private AuthResponse Issue(User user, Guid? doctorProfileId, Guid? patientProfileId)
    {
        var (accessToken, expiresIn) = jwt.CreateAccessToken(user);
        var (rawRefresh, refreshHash) = jwt.CreateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAtUtc = clock.UtcNow.Add(jwt.RefreshTokenLifetime)
        });

        var dto = new UserDto(user.Id, user.Email, user.FullName, user.Role.ToString(), doctorProfileId, patientProfileId);
        return new AuthResponse(accessToken, rawRefresh, expiresIn, dto);
    }

    private async Task<string> GeneratePatientCodeAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var code = $"PT-{RandomNumberGenerator.GetInt32(10000, 100000)}";
            if (!await db.PatientProfiles.AnyAsync(p => p.PatientCode == code, ct))
                return code;
        }
        throw new InvalidOperationException("Could not generate a unique patient code.");
    }
}
