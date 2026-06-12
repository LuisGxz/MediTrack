using MediTrack.Api.Infrastructure;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Doctors;
using MediTrack.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediTrack.Api.Controllers;

[ApiController]
[Route("api/v1/doctors")]
[Authorize]
public class DoctorsController(DoctorService doctors, ActorResolver actorResolver) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<DoctorDto>>> List(CancellationToken ct) =>
        Ok(await doctors.ListActiveAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DoctorDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await doctors.GetAsync(id, ct));

    [HttpGet("{id:guid}/slots")]
    public async Task<ActionResult<List<SlotDto>>> Slots(Guid id, [FromQuery] DateTime from, [FromQuery] DateTime to, CancellationToken ct) =>
        Ok(await doctors.GetFreeSlotsAsync(id,
            DateTime.SpecifyKind(from, DateTimeKind.Utc),
            DateTime.SpecifyKind(to, DateTimeKind.Utc), ct));

    [HttpGet("{id:guid}/availability")]
    public async Task<ActionResult<List<AvailabilityBlockDto>>> GetAvailability(Guid id, CancellationToken ct) =>
        Ok(await doctors.GetAvailabilityAsync(id, ct));

    [HttpPut("{id:guid}/availability")]
    public async Task<IActionResult> SetAvailability(Guid id, SetAvailabilityRequest request, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        var isOwnProfile = actor.Role == UserRole.Doctor && actor.DoctorProfileId == id;
        if (!isOwnProfile && actor.Role != UserRole.Admin)
            throw new ForbiddenException("Only the doctor or an admin can edit availability.");

        await doctors.SetAvailabilityAsync(id, request, ct);
        return NoContent();
    }
}
