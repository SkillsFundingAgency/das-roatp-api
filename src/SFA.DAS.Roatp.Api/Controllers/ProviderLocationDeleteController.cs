using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.Roatp.Api.Infrastructure;
using SFA.DAS.Roatp.Application.Locations.Commands.DeleteLocation;
using static SFA.DAS.Roatp.Api.Infrastructure.Constants;

namespace SFA.DAS.Roatp.Api.Controllers;

[ApiController]
[ApiVersion(ApiVersionNumber.One)]
[Tags(EndpointTags.ProviderLocations)]
[Route("/providers/{ukprn}/locations/{id}")]
public class ProviderLocationDeleteController : ActionResponseControllerBase
{
    private readonly ILogger<ProviderLocationDeleteController> _logger;
    private readonly IMediator _mediator;


    public ProviderLocationDeleteController(IMediator mediator, ILogger<ProviderLocationDeleteController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProviderLocation(
        [FromRoute] int ukprn,
        [FromRoute] Guid id,
        [Required, FromHeader(Name = RequestHeaders.UserId)] string userId,
        [Required, FromHeader(Name = RequestHeaders.UserDisplayName)] string userDisplayName)
    {
        _logger.LogInformation("Inner API: Request received to delete provider location ukprn: {Ukprn} Id: {Id} userid:{UserId}", ukprn, id, userId);

        var command = new DeleteProviderLocationCommand(ukprn, id, userId, userDisplayName);
        var response = await _mediator.Send(command);

        switch (response)
        {
            case { Result: false, IsValidResponse: true }:
                _logger.LogInformation("Deleted provider location for Ukprn:{Ukprn} id:{Id} has no matching id", ukprn, id);
                return NotFound();
            default:
                return GetNoContentResponse(response);
        }
    }
}
