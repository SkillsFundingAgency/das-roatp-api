using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.Roatp.Api.Infrastructure;
using SFA.DAS.Roatp.Application.Locations.Commands.CleanUpProviderLocations;
using SFA.DAS.Roatp.Application.ProviderCourse.Commands.DeleteProviderCourse;
using static SFA.DAS.Roatp.Api.Infrastructure.Constants;

namespace SFA.DAS.Roatp.Api.Controllers;

[ApiController]
[ApiVersion(ApiVersionNumber.One)]
[Tags(EndpointTags.ProviderCourses)]
[Route("/providers/{ukprn}/courses/{larsCode}")]
public class ProviderCourseDeleteController : ActionResponseControllerBase
{
    private readonly ILogger<ProviderCourseDeleteController> _logger;
    private readonly IMediator _mediator;

    public ProviderCourseDeleteController(ILogger<ProviderCourseDeleteController> logger, IMediator mediator)
    {
        _logger = logger;
        _mediator = mediator;
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteProviderCourse(
        [FromRoute] int ukprn,
        [FromRoute] string larsCode,
        [Required, FromHeader(Name = RequestHeaders.UserId)] string userId,
        [Required, FromHeader(Name = RequestHeaders.UserDisplayName)] string userDisplayName)
    {
        _logger.LogInformation("Inner API: Request received to delete provider course ukprn: {Ukprn} larscode: {Larscode} userid:{Userid}", ukprn, larsCode, userId);

        var command = new DeleteProviderCourseCommand(ukprn, larsCode, userId, userDisplayName);
        await _mediator.Send(command);
        _logger.LogInformation("Deleted provider course for Ukprn:{Ukprn} LarsCode:{Larscode}", ukprn, larsCode);

        var cleanUpProviderLocationsCommand = new CleanUpProviderLocationsCommand(ukprn, userId, userDisplayName);
        var response = await _mediator.Send(cleanUpProviderLocationsCommand);

        if (response.IsValidResponse)
            _logger.LogInformation("Deleted {NumberOfRecordsDeleted} provider locations for Ukprn:{Ukprn}", response.Result, ukprn);

        return GetNoContentResponse(response);
    }
}
