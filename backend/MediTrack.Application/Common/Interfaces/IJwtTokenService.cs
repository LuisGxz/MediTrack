using MediTrack.Domain.Entities;

namespace MediTrack.Application.Common.Interfaces;

public interface IJwtTokenService
{
    TimeSpan RefreshTokenLifetime { get; }
    (string AccessToken, int ExpiresInSeconds) CreateAccessToken(User user);
    (string RawToken, string TokenHash) CreateRefreshToken();
    string HashRefreshToken(string rawToken);
}
