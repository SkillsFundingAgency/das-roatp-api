using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using MediatR;
using Microsoft.AspNetCore.JsonPatch;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Api.Infrastructure;
using SFA.DAS.Roatp.Api.Controllers;
using SFA.DAS.Roatp.Api.Models;
using SFA.DAS.Roatp.Application.Mediatr.Responses;
using SFA.DAS.Roatp.Application.ProviderCourse.Commands.CreateProviderCourse;
using SFA.DAS.Roatp.Application.ProviderCourse.Commands.PatchProviderCourse;
using SFA.DAS.Roatp.Application.Standards.Queries.GetStandardForLarsCode;
using SFA.DAS.Roatp.Domain.Models;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.Api.UnitTests.Controllers
{
    [TestFixture]
    public class ProviderCourseEditControllerTests
    {
        [Test]
        public void WhenPatchingProviderCourse_ThenReadsUserDetailsFromHeaders()
        {
            MethodInfo method = typeof(ProviderCourseEditController).GetMethod(nameof(ProviderCourseEditController.PatchProviderCourse));
            ParameterInfo[] parameters = method.GetParameters();

            ParameterInfo userId = parameters.Single(parameter => parameter.Name == "userId");
            ParameterInfo userDisplayName = parameters.Single(parameter => parameter.Name == "userDisplayName");

            using (new AssertionScope())
            {
                userId.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.RequestHeaders.UserId);
                userId.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
                userId.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
                userDisplayName.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.RequestHeaders.UserDisplayName);
                userDisplayName.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
                userDisplayName.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
                parameters.Single(parameter => parameter.Name == "request").GetCustomAttribute<FromBodyAttribute>().Should().NotBeNull();
            }
        }

        [Test]
        public async Task WhenPatchingProviderCourse_ThenReturnsNoContent()
        {
            var ukprn = 10000001;
            var larsCode = "1";
            var request = new JsonPatchDocument<PatchProviderCourse>();
            var userId = "userId";
            var userDisplayName = "userDisplayName";

            var mediatorMock = new Mock<IMediator>();
            mediatorMock.Setup(m => m.Send(It.Is<PatchProviderCourseCommand>(c =>
                    c.Ukprn == ukprn
                    && c.LarsCode == larsCode
                    && c.UserId == userId
                    && c.UserDisplayName == userDisplayName
                    && c.Patch == request), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidatedResponse<bool>(true));

            var sut = new ProviderCourseEditController(mediatorMock.Object, Mock.Of<ILogger<ProviderCourseEditController>>());

            var result = await sut.PatchProviderCourse(ukprn, larsCode, request, userId, userDisplayName);

            using (new AssertionScope())
            {
                result.Should().BeOfType<NoContentResult>();
                mediatorMock.Verify(m => m.Send(It.Is<PatchProviderCourseCommand>(c =>
                    c.Ukprn == ukprn
                    && c.LarsCode == larsCode
                    && c.UserId == userId
                    && c.UserDisplayName == userDisplayName
                    && c.Patch == request), It.IsAny<CancellationToken>()));
            }
        }

        [Test, MoqAutoData]
        public async Task CreateProviderCourse_InvokesRequest(
            [Frozen] Mock<IMediator> mediatorMock,
            [Greedy] ProviderCourseEditController sut,
            int ukprn, string larsCode, ProviderCourseAddModel model, int providerCourseId, string userId, string userDisplayName)
        {
            mediatorMock.Setup(m => m.Send(It.IsAny<GetStandardForLarsCodeQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidatedResponse<GetStandardForLarsCodeQueryResult>(new GetStandardForLarsCodeQueryResult()));

            mediatorMock.Setup(m => m.Send(It.Is<CreateProviderCourseCommand>(c => c.Ukprn == ukprn && c.LarsCode == larsCode), It.IsAny<CancellationToken>())).ReturnsAsync(new ValidatedResponse<int>(providerCourseId));

            var result = await sut.CreateProviderCourse(ukprn, larsCode, model, userId, userDisplayName);

            result.As<CreatedResult>().Location.Should().Be($"/providers/{ukprn}/courses");
        }
    }
}
