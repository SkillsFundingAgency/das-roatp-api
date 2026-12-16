using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Api.Controllers;
using SFA.DAS.Roatp.Api.Infrastructure;
using SFA.DAS.Roatp.Application.Locations.Commands.BulkDelete;
using SFA.DAS.Roatp.Application.Mediatr.Responses;
using SFA.DAS.Roatp.Application.ProviderCourse.Commands.DeleteProviderCourse;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.Api.UnitTests.Controllers
{
    [TestFixture]
    public class ProviderCourseDeleteControllerTests
    {
        [Test]
        public void WhenDeletingProviderCourse_ThenReadsUserDetailsFromHeaders()
        {
            MethodInfo method = typeof(ProviderCourseDeleteController).GetMethod(nameof(ProviderCourseDeleteController.DeleteProviderCourse));
            ParameterInfo userId = method.GetParameters().Single(parameter => parameter.Name == "userId");
            ParameterInfo userDisplayName = method.GetParameters().Single(parameter => parameter.Name == "userDisplayName");

            using (new AssertionScope())
            {
                userId.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.RequestHeaders.UserId);
                userDisplayName.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.RequestHeaders.UserDisplayName);
                userId.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
                userDisplayName.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
                userId.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
                userDisplayName.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
            }
        }

        [Test, MoqAutoData]
        public async Task WhenDeletingProviderCourse_ThenReturnsNoContent(
            [Frozen] Mock<IMediator> mediatorMock,
            [Greedy] ProviderCourseDeleteController sut,
            int ukprn,
            string larsCode,
            string userId,
            string userDisplayName)
        {
            mediatorMock.Setup(m => m.Send(It.Is<DeleteProviderCourseCommand>(c => c.Ukprn == ukprn && c.LarsCode == larsCode), It.IsAny<CancellationToken>())).ReturnsAsync(new ValidatedResponse<bool>(true));
            mediatorMock.Setup(m => m.Send(It.Is<BulkDeleteProviderLocationsCommand>(c => c.Ukprn == ukprn && c.UserId == userId && c.UserDisplayName == userDisplayName), It.IsAny<CancellationToken>())).ReturnsAsync(new ValidatedResponse<int>(1));

            var result = await sut.DeleteProviderCourse(ukprn, larsCode, userId, userDisplayName);

            using (new AssertionScope())
            {
                result.Should().BeOfType<NoContentResult>();
                mediatorMock.Verify(m => m.Send(It.Is<DeleteProviderCourseCommand>(c => c.Ukprn == ukprn && c.LarsCode == larsCode && c.UserId == userId && c.UserDisplayName == userDisplayName), It.IsAny<CancellationToken>()));
                mediatorMock.Verify(m => m.Send(It.Is<BulkDeleteProviderLocationsCommand>(c => c.Ukprn == ukprn && c.UserId == userId && c.UserDisplayName == userDisplayName), It.IsAny<CancellationToken>()));
            }
        }
    }
}
