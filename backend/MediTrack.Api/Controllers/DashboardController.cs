using MediTrack.Api.Infrastructure;
using MediTrack.Application.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediTrack.Api.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
[Authorize]
public class DashboardController(DashboardService dashboard, ActorResolver actorResolver) : ControllerBase
{
    [HttpGet("doctor")]
    [Authorize(Roles = "Doctor")]
    public async Task<ActionResult<DoctorDashboardDto>> Doctor(CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await dashboard.ForDoctorAsync(actor, ct));
    }

    [HttpGet("patient")]
    [Authorize(Roles = "Patient")]
    public async Task<ActionResult<PatientDashboardDto>> Patient(CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await dashboard.ForPatientAsync(actor, ct));
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AdminDashboardDto>> Admin(CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await dashboard.ForAdminAsync(actor, ct));
    }
}
