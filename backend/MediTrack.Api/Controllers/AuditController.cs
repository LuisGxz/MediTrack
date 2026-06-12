using MediTrack.Api.Infrastructure;
using MediTrack.Application.Audit;
using MediTrack.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediTrack.Api.Controllers;

[ApiController]
[Route("api/v1/audit")]
[Authorize(Roles = "Admin")]
public class AuditController(AuditQueryService audit, ActorResolver actorResolver) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<AuditEntryDto>>> Search([FromQuery] AuditQuery query, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await audit.SearchAsync(actor, query, ct));
    }
}
