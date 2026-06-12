using MediTrack.Api.Infrastructure;
using MediTrack.Application.Appointments;
using MediTrack.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediTrack.Api.Controllers;

[ApiController]
[Route("api/v1/appointments")]
[Authorize]
public class AppointmentsController(AppointmentService appointments, ActorResolver actorResolver) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> Book(BookAppointmentRequest request, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        var dto = await appointments.BookAsync(actor, request, ct);
        return CreatedAtAction(nameof(Get), new { id = dto.Id }, dto);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<AppointmentDto>>> List([FromQuery] AppointmentQuery query, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await appointments.ListAsync(actor, query, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentDto>> Get(Guid id, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await appointments.GetAsync(actor, id, ct));
    }

    [HttpPatch("{id:guid}/confirm")]
    public async Task<ActionResult<AppointmentDto>> Confirm(Guid id, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await appointments.ConfirmAsync(actor, id, ct));
    }

    [HttpPatch("{id:guid}/complete")]
    public async Task<ActionResult<AppointmentDto>> Complete(Guid id, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await appointments.CompleteAsync(actor, id, ct));
    }

    [HttpPatch("{id:guid}/cancel")]
    public async Task<ActionResult<AppointmentDto>> Cancel(Guid id, CancelAppointmentRequest request, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await appointments.CancelAsync(actor, id, request, ct));
    }

    [HttpPatch("{id:guid}/no-show")]
    public async Task<ActionResult<AppointmentDto>> NoShow(Guid id, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await appointments.MarkNoShowAsync(actor, id, ct));
    }

    [HttpPatch("{id:guid}/reschedule")]
    public async Task<ActionResult<AppointmentDto>> Reschedule(Guid id, RescheduleAppointmentRequest request, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await appointments.RescheduleAsync(actor, id, request, ct));
    }
}
