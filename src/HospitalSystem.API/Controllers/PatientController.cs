using HospitalSystem.Application.Commands;
using HospitalSystem.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.API.Controllers;

[Route("api/patients")]
public class PatientController : ApiController
{
    private readonly IMediator _mediator;

    public PatientController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("admit")]
    public async Task<IActionResult> AdmitPatient(
        [FromBody] AdmitPatientRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AdmitPatientCommand(
            request.FullName,
            request.DateOfBirth,
            request.MedicareNumber,
            request.PhoneNumber,
            request.Email,
            request.WardId);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return Match(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Value }, new { id = result.Value });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetPatientByIdQuery(id), cancellationToken);
        return Match(result);
    }
}

public record AdmitPatientRequest(
    string FullName,
    DateOnly DateOfBirth,
    string MedicareNumber,
    string PhoneNumber,
    string Email,
    Guid WardId);
