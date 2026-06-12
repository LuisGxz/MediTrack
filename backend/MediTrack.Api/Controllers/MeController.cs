using MediTrack.Api.Infrastructure;
using MediTrack.Application.Auth;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Api.Controllers;

[ApiController]
[Route("api/v1/me")]
[Authorize]
public class MeController(IAppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<UserDto>> Get(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var user = await db.Users
            .Include(u => u.DoctorProfile)
            .Include(u => u.PatientProfile)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("User not found.");

        return Ok(UserDto.From(user));
    }
}
