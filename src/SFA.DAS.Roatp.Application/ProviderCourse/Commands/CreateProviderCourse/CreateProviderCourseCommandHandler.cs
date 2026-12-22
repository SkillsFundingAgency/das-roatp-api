using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.Roatp.Application.Mediatr.Responses;
using SFA.DAS.Roatp.Domain.Constants;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Interfaces;
using SFA.DAS.Roatp.Domain.Models;

namespace SFA.DAS.Roatp.Application.ProviderCourse.Commands.CreateProviderCourse
{
    public class CreateProviderCourseCommandHandler(
        IProviderLocationsReadRepository _providerLocationsReadRepository,
        IProvidersReadRepository _providersReadRepository,
        IProviderCoursesReadRepository _providerCoursesReadRepository,
        IProviderCoursesWriteRepository _providerCoursesWriteRepository,
        ILogger<CreateProviderCourseCommandHandler> _logger,
        IRegionsReadRepository _regionsReadRepository) : IRequestHandler<CreateProviderCourseCommand, ValidatedResponse<int>>
    {
        public async Task<ValidatedResponse<int>> Handle(CreateProviderCourseCommand request, CancellationToken cancellationToken)
        {
            var provider = await _providersReadRepository.GetByUkprn(request.Ukprn);

            _logger.LogInformation("Adding course: {LarsCode} to provider: {Ukprn} with id:{ProviderId}", request.LarsCode, request.Ukprn, provider.Id);

            var existingProviderCourse = await _providerCoursesReadRepository.GetProviderCourseByUkprn(request.Ukprn, request.LarsCode);
            var restoreDeletedCourse = existingProviderCourse != null && existingProviderCourse.IsDeleted;
            var providerCourse = restoreDeletedCourse
                ? RestoreDeletedProviderCourse(existingProviderCourse, request)
                : CreateNewProviderCourse(request, provider.Id);

            var allProviderLocations = await _providerLocationsReadRepository.GetAllProviderLocations(request.Ukprn);

            if (request.HasNationalDeliveryOption)
            {
                AddNationaLocationToProviderCourse(request, provider, allProviderLocations, providerCourse);
            }

            //It is assumed here that HasNationalDeliveryOption is false otherwise the validator will throw exception
            if (request.SubregionIds != null && request.SubregionIds.Count > 0)
            {
                await AddRegionalLocationsToProviderCourse(request, provider.Id, allProviderLocations, providerCourse);
            }

            ProcessProviderLocations(request, providerCourse, allProviderLocations);

            if (restoreDeletedCourse)
            {
                await _providerCoursesWriteRepository.RestoreProviderCourse(providerCourse, request.Ukprn, request.UserId, request.UserDisplayName, AuditEventTypes.CreateProviderCourse);
            }
            else
            {
                await _providerCoursesWriteRepository.CreateProviderCourse(providerCourse, request.Ukprn, request.UserId, request.UserDisplayName, AuditEventTypes.CreateProviderCourse);
            }

            _logger.LogInformation("Added course:{LarsCode} with id:{ProviderCourseId} for provider: {Ukprn}", request.LarsCode, providerCourse.Id, request.Ukprn);
            return new ValidatedResponse<int>(providerCourse.Id);
        }

        private static Domain.Entities.ProviderCourse CreateNewProviderCourse(CreateProviderCourseCommand request, int providerId)
        {
            Domain.Entities.ProviderCourse providerCourse = request;
            providerCourse.ProviderId = providerId;
            return providerCourse;
        }

        private static Domain.Entities.ProviderCourse RestoreDeletedProviderCourse(Domain.Entities.ProviderCourse existingProviderCourse, CreateProviderCourseCommand request)
        {
            existingProviderCourse.DeletedDate = null;
            existingProviderCourse.IsDeleted = false;
            existingProviderCourse.ContactUsEmail = request.ContactUsEmail;
            existingProviderCourse.ContactUsPhoneNumber = request.ContactUsPhoneNumber;
            existingProviderCourse.StandardInfoUrl = request.StandardInfoUrl;
            existingProviderCourse.IsApprovedByRegulator = request.IsApprovedByRegulator;
            existingProviderCourse.HasOnlineDeliveryOption = request.HasOnlineDeliveryOption;
            existingProviderCourse.Locations = [];
            return existingProviderCourse;
        }

        private async Task AddRegionalLocationsToProviderCourse(CreateProviderCourseCommand request, int providerId, List<ProviderLocation> allProviderLocations, Domain.Entities.ProviderCourse providerCourse)
        {
            var allRegions = await _regionsReadRepository.GetAllRegions();

            request.SubregionIds.ForEach(regionId =>
            {
                var providerLocation = allProviderLocations.FirstOrDefault(l => l.RegionId == regionId);
                if (providerLocation == null)
                {
                    var region = allRegions.FirstOrDefault(r => r.Id == regionId);
                    providerLocation = ProviderLocation.CreateRegionalLocation(providerId, region);
                    providerCourse.Locations.Add(new ProviderCourseLocation { NavigationId = Guid.NewGuid(), IsImported = false, Location = providerLocation });
                }
                else
                {
                    providerCourse.Locations.Add(new ProviderCourseLocation { NavigationId = Guid.NewGuid(), IsImported = false, ProviderLocationId = providerLocation.Id });
                }
            });
        }

        private void AddNationaLocationToProviderCourse(CreateProviderCourseCommand request, Provider provider, List<ProviderLocation> allProviderLocations, Domain.Entities.ProviderCourse providerCourse)
        {
            var nationalLocation = allProviderLocations.FirstOrDefault(l => l.LocationType == LocationType.National);
            if (nationalLocation == null)
            {
                _logger.LogInformation("Provider:{Ukprn} delivers course:{LarsCode} nationally, there is no national location, creating a new one", request.Ukprn, request.LarsCode);
                nationalLocation = ProviderLocation.CreateNationalLocation(provider.Id);
                providerCourse.Locations.Add(new ProviderCourseLocation { NavigationId = Guid.NewGuid(), Location = nationalLocation });
            }
            else
            {
                _logger.LogInformation("Provider:{Ukprn} delivers course:{LarsCode} nationally, existing national location id:{ProviderLocationId} will be used", request.Ukprn, request.LarsCode, nationalLocation.Id);
                providerCourse.Locations.Add(new ProviderCourseLocation { NavigationId = Guid.NewGuid(), ProviderLocationId = nationalLocation.Id });
            }
        }

        private static void ProcessProviderLocations(CreateProviderCourseCommand request, Domain.Entities.ProviderCourse providerCourse, List<ProviderLocation> allProviderLocations)
        {
            if (request.ProviderLocations != null && request.ProviderLocations.Count > 0)
            {
                foreach (var providerLocation in request.ProviderLocations)
                {
                    var providerLocationToAdd =
                        allProviderLocations.First(x => x.NavigationId == providerLocation.ProviderLocationId);
                    providerCourse.Locations.Add(new ProviderCourseLocation
                    {
                        NavigationId = Guid.NewGuid(),
                        ProviderLocationId = providerLocationToAdd.Id,
                        HasBlockReleaseDeliveryOption = providerLocation.HasBlockReleaseDeliveryOption,
                        HasDayReleaseDeliveryOption = providerLocation.HasDayReleaseDeliveryOption
                    });
                }
            }
        }
    }
}
