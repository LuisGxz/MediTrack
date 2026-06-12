using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediTrack.Domain.Enums;

namespace MediTrack.Api.Infrastructure;

/// <summary>Typed accessor over the authenticated principal's claims.</summary>
public static class CurrentUser
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? throw new InvalidOperationException("Authenticated principal has no subject claim.");
        return Guid.Parse(sub);
    }

    public static UserRole GetRole(this ClaimsPrincipal principal) =>
        Enum.Parse<UserRole>(principal.FindFirstValue(ClaimTypes.Role)
            ?? throw new InvalidOperationException("Authenticated principal has no role claim."));
}
