using MediTrack.Api.Infrastructure;
using MediTrack.Application.Prescriptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediTrack.Api.Controllers;

[ApiController]
[Route("api/v1/prescriptions")]
[Authorize(Roles = "Doctor")]
public class PrescriptionsController(PrescriptionService prescriptions, ActorResolver actorResolver) : ControllerBase
{
    [HttpPatch("{id:guid}/sign")]
    public async Task<ActionResult<PrescriptionDto>> Sign(Guid id, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await prescriptions.SignAsync(actor, id, ct));
    }
}
