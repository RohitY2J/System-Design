using HospitalSystem.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.API.Controllers;

[ApiController]
public abstract class ApiController : ControllerBase
{
    protected IActionResult Match<T>(Result<T> result)
    {
        if (result.IsSuccess)
            return Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound    => NotFound(ToProblemDetails(result.Error)),
            ErrorType.Conflict    => Conflict(ToProblemDetails(result.Error)),
            ErrorType.Validation  => UnprocessableEntity(ToProblemDetails(result.Error)),
            ErrorType.Unauthorized => Unauthorized(ToProblemDetails(result.Error)),
            _                     => BadRequest(ToProblemDetails(result.Error))
        };
    }

    private static ProblemDetails ToProblemDetails(Error error) => new()
    {
        Title = error.Code,
        Detail = error.Description
    };
}
