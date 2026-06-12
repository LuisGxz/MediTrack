using MediTrack.Domain.Entities;

namespace MediTrack.Application.Auth;

public record RegisterRequest(string Email, string Password, string FullName, DateOnly DateOfBirth, string? Phone);

public record LoginRequest(string Email, string Password);

public record RefreshRequest(string RefreshToken);

public record UserDto(Guid Id, string Email, string FullName, string Role, Guid? DoctorProfileId, Guid? PatientProfileId)
{
    public static UserDto From(User user) => new(
        user.Id, user.Email, user.FullName, user.Role.ToString(),
        user.DoctorProfile?.Id, user.PatientProfile?.Id);
}

public record AuthResponse(string AccessToken, string RefreshToken, int ExpiresInSeconds, UserDto User);
