using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Application.ProviderCourse.Commands.CreateProviderCourse;
using SFA.DAS.Roatp.Domain.Constants;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Interfaces;
using SFA.DAS.Roatp.Domain.Models;
using SFA.DAS.Testing.AutoFixture;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SFA.DAS.Roatp.Application.UnitTests.ProviderCourse.Commands.CreateProviderCourse
{
    [TestFixture]
    public class CreateProviderCourseCommandHandlerTests
    {
        [Test, RecursiveMoqAutoData]
        public async Task Handle_HasNationalDeliveryOptionOnly_AddsNewNationalLocation(
            [Frozen] Mock<IProvidersReadRepository> providersReadRepositoryMock,
            [Frozen] Mock<IProviderLocationsReadRepository> providerLocationsReadRepositoryMock,
            [Frozen] Mock<IProviderCoursesReadRepository> providerCoursesReadRepositoryMock,
            [Frozen] Mock<IProviderCoursesWriteRepository> providerCoursesWriteRepositoryMock,
            CreateProviderCourseCommandHandler sut,
            CreateProviderCourseCommand command,
            Provider provider)
        {
            command.HasNationalDeliveryOption = true;
            command.ProviderLocations = null;
            command.SubregionIds = null;
            providersReadRepositoryMock.Setup(p => p.GetByUkprn(command.Ukprn)).ReturnsAsync(provider);
            providerCoursesReadRepositoryMock.Setup(p => p.GetProviderCourseByUkprn(command.Ukprn, command.LarsCode)).ReturnsAsync((Domain.Entities.ProviderCourse)null);
            providerLocationsReadRepositoryMock.Setup(p => p.GetAllProviderLocations(command.Ukprn)).ReturnsAsync(new List<ProviderLocation>());

            await sut.Handle(command, new CancellationToken());

            providerCoursesWriteRepositoryMock.Verify(p => p.CreateProviderCourse(It.Is<Domain.Entities.ProviderCourse>(c => c.ProviderId == provider.Id && c.Locations.Count == 1 && c.Locations.First().Location.LocationType == LocationType.National && c.Locations.First().ProviderLocationId == 0), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));
        }

        [Test, RecursiveMoqAutoData]
        public async Task Handle_HasNationalDeliveryOptionOnly_AssociatesExistingNationalLocation(
            [Frozen] Mock<IProvidersReadRepository> providersReadRepositoryMock,
            [Frozen] Mock<IProviderLocationsReadRepository> providerLocationsReadRepositoryMock,
            [Frozen] Mock<IProviderCoursesReadRepository> providerCoursesReadRepositoryMock,
            [Frozen] Mock<IProviderCoursesWriteRepository> providerCoursesWriteRepositoryMock,
            CreateProviderCourseCommandHandler sut,
            CreateProviderCourseCommand command,
            Provider provider,
            ProviderLocation providerLocation)
        {
            providerLocation.LocationType = LocationType.National;
            command.HasNationalDeliveryOption = true;
            command.ProviderLocations = null;
            command.SubregionIds = null;
            providersReadRepositoryMock.Setup(p => p.GetByUkprn(command.Ukprn)).ReturnsAsync(provider);
            providerCoursesReadRepositoryMock.Setup(p => p.GetProviderCourseByUkprn(command.Ukprn, command.LarsCode)).ReturnsAsync((Domain.Entities.ProviderCourse)null);
            providerLocationsReadRepositoryMock.Setup(p => p.GetAllProviderLocations(command.Ukprn)).ReturnsAsync(new List<ProviderLocation>() { providerLocation});

            await sut.Handle(command, new CancellationToken());

            providerCoursesWriteRepositoryMock.Verify(p => p.CreateProviderCourse(It.Is<Domain.Entities.ProviderCourse>(c => c.ProviderId == provider.Id && c.Locations.Count == 1 && c.Locations.First().ProviderLocationId == providerLocation.Id), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));
        }

        [Test, RecursiveMoqAutoData]
        public async Task Handle_HasProviderLocationsOnly_AddProviderLocations(
            [Frozen] Mock<IProvidersReadRepository> providersReadRepositoryMock,
            [Frozen] Mock<IProviderLocationsReadRepository> providerLocationsReadRepositoryMock,
            [Frozen] Mock<IProviderCoursesReadRepository> providerCoursesReadRepositoryMock,
            [Frozen] Mock<IProviderCoursesWriteRepository> providerCourseEditRepositoryMock,
            CreateProviderCourseCommandHandler sut,
            CreateProviderCourseCommand command,
            Provider provider)
        {
            command.HasNationalDeliveryOption = false;
            command.SubregionIds = null;
            providersReadRepositoryMock.Setup(p => p.GetByUkprn(command.Ukprn)).ReturnsAsync(provider);
            providerCoursesReadRepositoryMock.Setup(p => p.GetProviderCourseByUkprn(command.Ukprn, command.LarsCode)).ReturnsAsync((Domain.Entities.ProviderCourse)null);
            providerLocationsReadRepositoryMock.Setup(p => p.GetAllProviderLocations(command.Ukprn)).ReturnsAsync(provider.Locations);

            command.ProviderLocations = new List<ProviderCourseLocationCommandModel>();
            foreach (var location in provider.Locations)
            {
                command.ProviderLocations.Add(new ProviderCourseLocationCommandModel { ProviderLocationId = location.NavigationId });
            }

            var numberOfLocations = provider.Locations.Count;

            await sut.Handle(command, new CancellationToken());

            using (new AssertionScope())
            {
                providerCourseEditRepositoryMock.Verify(p => p.CreateProviderCourse(It.Is<Domain.Entities.ProviderCourse>(c => c.ProviderId == provider.Id && c.Locations.Count == numberOfLocations && c.Locations.First().ProviderLocationId == provider.Locations.First().Id), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));
                providerLocationsReadRepositoryMock.Verify(p => p.GetAllProviderLocations(command.Ukprn), Times.Once);
            }
        }

        [Test, RecursiveMoqAutoData]
        public async Task WhenCreatingProviderCourse_AndCourseIsDeleted_ThenRestoresTheCourse(
            [Frozen] Mock<IProvidersReadRepository> providersReadRepositoryMock,
            [Frozen] Mock<IProviderLocationsReadRepository> providerLocationsReadRepositoryMock,
            [Frozen] Mock<IProviderCoursesReadRepository> providerCoursesReadRepositoryMock,
            [Frozen] Mock<IProviderCoursesWriteRepository> providerCoursesWriteRepositoryMock,
            CreateProviderCourseCommandHandler sut,
            CreateProviderCourseCommand command,
            Provider provider,
            ProviderLocation providerLocation)
        {
            providerLocation.LocationType = LocationType.National;
            command.HasNationalDeliveryOption = true;
            command.ProviderLocations = null;
            command.SubregionIds = null;
            var deletedProviderCourse = new Domain.Entities.ProviderCourse
            {
                Id = 42,
                ProviderId = provider.Id,
                LarsCode = command.LarsCode,
                Ukprn = command.Ukprn,
                DeletedDate = DateTime.UtcNow,
                IsDeleted = true
            };
            providersReadRepositoryMock.Setup(p => p.GetByUkprn(command.Ukprn)).ReturnsAsync(provider);
            providerCoursesReadRepositoryMock.Setup(p => p.GetProviderCourseByUkprn(command.Ukprn, command.LarsCode)).ReturnsAsync(deletedProviderCourse);
            providerLocationsReadRepositoryMock.Setup(p => p.GetAllProviderLocations(command.Ukprn)).ReturnsAsync([providerLocation]);
            providerCoursesWriteRepositoryMock
                .Setup(p => p.RestoreProviderCourse(It.IsAny<Domain.Entities.ProviderCourse>(), command.Ukprn, command.UserId, command.UserDisplayName, AuditEventTypes.CreateProviderCourse))
                .ReturnsAsync(deletedProviderCourse);

            var response = await sut.Handle(command, new CancellationToken());

            using (new AssertionScope())
            {
                response.Result.Should().Be(42);
                providerCoursesWriteRepositoryMock.Verify(p => p.RestoreProviderCourse(It.Is<Domain.Entities.ProviderCourse>(c => c.Id == 42 && c.DeletedDate == null && c.Locations.Count == 1 && c.Locations.First().ProviderLocationId == providerLocation.Id), command.Ukprn, command.UserId, command.UserDisplayName, AuditEventTypes.CreateProviderCourse), Times.Once);
                providerCoursesWriteRepositoryMock.Verify(p => p.CreateProviderCourse(It.IsAny<Domain.Entities.ProviderCourse>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
                providerLocationsReadRepositoryMock.Verify(p => p.GetAllProviderLocations(command.Ukprn), Times.Once);
            }
        }
    }
}
