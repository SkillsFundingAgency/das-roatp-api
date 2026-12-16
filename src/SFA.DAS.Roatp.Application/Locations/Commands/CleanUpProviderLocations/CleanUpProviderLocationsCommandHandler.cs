using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.Roatp.Application.Mediatr.Responses;
using SFA.DAS.Roatp.Domain.Constants;
using SFA.DAS.Roatp.Domain.Interfaces;
using SFA.DAS.Roatp.Domain.Models;

namespace SFA.DAS.Roatp.Application.Locations.Commands.CleanUpProviderLocations;

public class CleanUpProviderLocationsCommandHandler(
    IProviderLocationsReadRepository _providerLocationsReadRepository,
    IProviderLocationsBulkRepository _providerLocationsBulkRepository,
    IProviderCourseLocationsReadRepository _providerCourseLocationsReadRepository,
    ILogger<CleanUpProviderLocationsCommandHandler> _logger) : IRequestHandler<CleanUpProviderLocationsCommand, ValidatedResponse<int>>
{
    public async Task<ValidatedResponse<int>> Handle(CleanUpProviderLocationsCommand command, CancellationToken cancellationToken)
    {
        var providerLocations = await _providerLocationsReadRepository.GetAllProviderLocations(command.Ukprn);
        var providerCourseLocations = await _providerCourseLocationsReadRepository.GetProviderCourseLocationsByUkprn(command.Ukprn);

        var providerLocationIdsToDelete = providerLocations
            .Where(l => l.LocationType == LocationType.Regional)
            .Select(providerLocation => providerLocation.Id)
            .Where(providerLocationId => providerCourseLocations.All(a => a.ProviderLocationId != providerLocationId)).ToList();

        if (providerLocationIdsToDelete.Count > 0)
        {
            _logger.LogInformation("{Count} {LocationType} locations will be deleted for Ukprn:{Ukprn}", providerLocationIdsToDelete.Count, LocationType.Regional, command.Ukprn);
            await _providerLocationsBulkRepository.BulkDelete(providerLocationIdsToDelete, command.UserId, command.UserDisplayName, command.Ukprn, AuditEventTypes.BulkDeleteProviderLocation);
        }
        return new ValidatedResponse<int>(providerLocationIdsToDelete.Count);
    }
}
