using MediTrack.Api.Infrastructure;
using MediTrack.Application.Common;
using MediTrack.Application.Patients;
using MediTrack.Application.Prescriptions;
using MediTrack.Application.Records;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediTrack.Api.Controllers;

[ApiController]
[Route("api/v1/patients")]
[Authorize]
public class PatientsController(
    PatientService patients,
    RecordService records,
    PrescriptionService prescriptions,
    ActorResolver actorResolver) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<PatientSummaryDto>>> Search([FromQuery] PatientQuery query, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await patients.SearchAsync(actor, query, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PatientDetailDto>> Get(Guid id, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await patients.GetAsync(actor, id, ct));
    }

    [HttpGet("{id:guid}/records")]
    public async Task<ActionResult<List<RecordEntryDto>>> Records(Guid id, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await records.ListForPatientAsync(actor, id, ct));
    }

    [HttpPost("{id:guid}/records")]
    public async Task<ActionResult<RecordEntryDto>> CreateRecord(Guid id, CreateRecordRequest request, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await records.CreateAsync(actor, id, request, ct));
    }

    [HttpGet("{id:guid}/prescriptions")]
    public async Task<ActionResult<List<PrescriptionDto>>> Prescriptions(Guid id, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await prescriptions.ListForPatientAsync(actor, id, ct));
    }

    [HttpPost("{id:guid}/prescriptions")]
    public async Task<ActionResult<PrescriptionDto>> CreatePrescription(Guid id, CreatePrescriptionRequest request, CancellationToken ct)
    {
        var actor = await actorResolver.ResolveAsync(User, ct);
        return Ok(await prescriptions.CreateAsync(actor, id, request, ct));
    }
}
