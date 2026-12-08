using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using Asp.Versioning;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.Roatp.Api.Infrastructure;
using SFA.DAS.Roatp.Api.Models;
using SFA.DAS.Roatp.Application.Common;
using SFA.DAS.Roatp.Application.ProviderAllowedCourses.Commands.CreateProviderAllowedCourse;
using SFA.DAS.Roatp.Application.ProviderAllowedCourses.Commands.DeleteProviderAllowedCourse;
using SFA.DAS.Roatp.Application.ProviderAllowedCourses.Commands.PutProviderAllowedCourse;
using SFA.DAS.Roatp.Application.ProviderAllowedCourses.Queries.GetProviderAllowedCourse;
using SFA.DAS.Roatp.Application.ProviderAllowedCourses.Queries.GetProviderAllowedCourses;
using SFA.DAS.Roatp.Domain.Models;
using static SFA.DAS.Roatp.Api.Infrastructure.Constants;

namespace SFA.DAS.Roatp.Api.Controllers;

[ApiController]
[ApiVersion(ApiVersionNumber.One)]
[Tags(EndpointTags.ProviderAllowedCourses)]
[Route("providers/{ukprn}/allowed-courses")]
public class ProviderAllowedCoursesController(IMediator _mediator, ILogger<ProviderAllowedCoursesController> _logger, IValidator<IUkprnAndLarsCodeValidator> _validator, IValidator<IUkprn> _ukprnValidator) : ActionResponseControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(GetProviderAllowedCoursesQueryResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAllowedCourses([FromRoute] int ukprn, [FromQuery] CourseType? courseType = null, CancellationToken cancellationToken = default)
    {
        var model = new UkprnValidatorModel { Ukprn = ukprn };

        var validationResult = await _ukprnValidator.ValidateAsync(model, cancellationToken);

        if (!validationResult.IsValid)
        {
            return NotFound(FormatErrors(validationResult.Errors));
        }

        GetProviderAllowedCoursesQuery query = new(ukprn, courseType);
        GetProviderAllowedCoursesQueryResult result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{larsCode}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddProviderAllowedCourse([FromRoute] int ukprn, [FromRoute] string larsCode, [FromBody] CreateProviderAllowedCourseModel request)
    {
        _logger.LogInformation("Request to add provider allowed course for Ukprn {Ukprn} and LarsCode {LarsCode}", ukprn, larsCode);

        var model = new UkrpnAndLarsCodeModel
        {
            Ukprn = ukprn,
            LarsCode = larsCode
        };

        var result = await _validator.ValidateAsync(model);

        if (!result.IsValid)
        {
            return NotFound(FormatErrors(result.Errors));
        }

        CreateProviderAllowedCourseCommand command = new()
        {
            Ukprn = ukprn,
            LarsCode = larsCode.ToUpper().Trim(),
            UserId = request.UserId,
            UserDisplayName = request.UserDisplayName,
            LastDateStarts = request.LastDateStarts,
            IsStartRestricted = request.IsStartRestricted
        };

        var response = await _mediator.Send(command);

        return GetNoContentResponse(response);
    }

    [HttpPut("{larsCode}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> PutProviderAllowedCourse([FromRoute] int ukprn, [FromRoute] string larsCode, [FromBody] PutProviderAllowedCourseModel request)
    {
        _logger.LogInformation("Request to put provider allowedCourse for Ukprn {Ukprn} and LarsCode {LarsCode}", ukprn, larsCode);

        var model = new UkrpnAndLarsCodeModel
        {
            Ukprn = ukprn,
            LarsCode = larsCode
        };

        var result = await _validator.ValidateAsync(model);

        if (!result.IsValid)
        {
            return NotFound(FormatErrors(result.Errors));
        }

        PutProviderAllowedCourseCommand command = new()
        {
            Ukprn = ukprn,
            LarsCode = larsCode.ToUpper().Trim(),
            UserId = request.UserId,
            UserDisplayName = request.UserDisplayName,
            LastDateStarts = request.LastDateStarts
        };

        var response = await _mediator.Send(command);

        return GetNoContentResponse(response);
    }

    [HttpGet("{larsCode}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(GetProviderAllowedCourseDetailsQueryResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProviderAllowedCourseDetails([FromRoute] int ukprn, [FromRoute] string larsCode, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Request to get provider allowed course for Ukprn {Ukprn} and LarsCode {LarsCode}", ukprn, larsCode);
        var model = new UkrpnAndLarsCodeModel
        {
            Ukprn = ukprn,
            LarsCode = larsCode
        };
        var result = await _validator.ValidateAsync(model, cancellationToken);
        if (!result.IsValid)
        {
            return NotFound(FormatErrors(result.Errors));
        }
        GetProviderAllowedCourseDetailsQuery query = new(ukprn, larsCode);
        var response = await _mediator.Send(query, cancellationToken);
        if (response == null)
        {
            return NoContent();
        }
        return Ok(response);
    }

    [HttpDelete("{larsCode}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteProviderAllowedCourse(
        [FromRoute] int ukprn,
        [FromRoute] string larsCode,
        [Required, FromHeader(Name = RequestHeaders.UserId)] string userId,
        [Required, FromHeader(Name = RequestHeaders.UserDisplayName)] string userDisplayName)
    {
        _logger.LogInformation("Request to delete provider allowedCourse for Ukprn {Ukprn} and LarsCode {LarsCode}", ukprn, larsCode);

        var model = new UkrpnAndLarsCodeModel
        {
            Ukprn = ukprn,
            LarsCode = larsCode
        };

        var result = await _validator.ValidateAsync(model);

        if (!result.IsValid)
        {
            return NotFound(FormatErrors(result.Errors));
        }

        DeleteProviderAllowedCourseCommand command = new()
        {
            Ukprn = ukprn,
            LarsCode = larsCode.ToUpper().Trim(),
            UserId = userId,
            UserDisplayName = userDisplayName
        };

        await _mediator.Send(command);

        return NoContent();
    }
}
