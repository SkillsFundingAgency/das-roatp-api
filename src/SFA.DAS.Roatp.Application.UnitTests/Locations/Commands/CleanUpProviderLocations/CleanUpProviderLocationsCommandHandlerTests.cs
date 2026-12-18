using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Application.Locations.Commands.CleanUpProviderLocations;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Interfaces;
using SFA.DAS.Roatp.Domain.Models;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.Application.UnitTests.Locations.Commands.CleanUpProviderLocations;

[TestFixture]
public class CleanUpProviderLocationsCommandHandlerTests
{
    [Test, RecursiveMoqAutoData]
    public async Task WhenCleaningUpProviderLocations_ThenDeletesUnusedRegionalLocations(
        [Frozen] Mock<IProviderLocationsReadRepository> providerLocationsReadRepositoryMock,
        [Frozen] Mock<IProviderCourseLocationsReadRepository> providerCourseLocationsReadRepositoryMock,
        [Frozen] Mock<IProviderLocationsBulkRepository> providerLocationsBulkRepositoryMock,
        CleanUpProviderLocationsCommand command,
        CleanUpProviderLocationsCommandHandler sut,
        CancellationToken cancellationToken)
    {
        var providerId = 1;
        var regionalLocationId = 2;
        var providerLocations = new List<ProviderLocation>
        {
            new ProviderLocation { Id = 1, ProviderId = providerId, LocationType = LocationType.Provider },
            new ProviderLocation { Id = regionalLocationId, ProviderId = providerId, LocationType = LocationType.Regional },
            new ProviderLocation { Id = 3, ProviderId = providerId, LocationType = LocationType.National }
        };
        var providerCourseLocations = new List<ProviderCourseLocation> { new ProviderCourseLocation { Id = 1, ProviderCourseId = 2, ProviderLocationId = 1 } };

        providerLocationsReadRepositoryMock.Setup(r => r.GetAllProviderLocations(command.Ukprn)).ReturnsAsync(providerLocations);
        providerCourseLocationsReadRepositoryMock.Setup(r => r.GetProviderCourseLocationsByUkprn(command.Ukprn)).ReturnsAsync(providerCourseLocations);

        var response = await sut.Handle(command, cancellationToken);

        using (new AssertionScope())
        {
            providerLocationsBulkRepositoryMock.Verify(d => d.BulkDelete(It.Is<IEnumerable<int>>(x => x.Contains(regionalLocationId)), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()), Times.Once);
            response.Should().NotBeNull();
            response.Result.Should().Be(1);
        }
    }

    [Test, RecursiveMoqAutoData]
    public async Task WhenCleaningUpProviderLocations_AndNoRegionalLocationsAreUnused_ThenDeletesNothing(
        [Frozen] Mock<IProviderLocationsReadRepository> providerLocationsReadRepositoryMock,
        [Frozen] Mock<IProviderCourseLocationsReadRepository> providerCourseLocationsReadRepositoryMock,
        [Frozen] Mock<IProviderLocationsBulkRepository> providerLocationsDeleteRepositoryMock,
        CleanUpProviderLocationsCommand command,
        CleanUpProviderLocationsCommandHandler sut,
        CancellationToken cancellationToken)
    {
        var providerId = 1;
        var providerLocations = new List<ProviderLocation>
        {
            new ProviderLocation { Id = 1, ProviderId = providerId, LocationType = LocationType.Provider },
            new ProviderLocation { Id = 3, ProviderId = providerId, LocationType = LocationType.National }
        };
        var providerCourseLocations = new List<ProviderCourseLocation> { new ProviderCourseLocation { Id = 1, ProviderCourseId = 1, ProviderLocationId = 1 } };

        providerLocationsReadRepositoryMock.Setup(r => r.GetAllProviderLocations(It.IsAny<int>())).ReturnsAsync(providerLocations);
        providerCourseLocationsReadRepositoryMock.Setup(r => r.GetProviderCourseLocationsByUkprn(It.IsAny<int>())).ReturnsAsync(providerCourseLocations);

        var response = await sut.Handle(command, cancellationToken);

        using (new AssertionScope())
        {
            providerLocationsDeleteRepositoryMock.Verify(d => d.BulkDelete(It.IsAny<IEnumerable<int>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
            response.Should().NotBeNull();
            response.Result.Should().Be(0);
        }
    }
}
