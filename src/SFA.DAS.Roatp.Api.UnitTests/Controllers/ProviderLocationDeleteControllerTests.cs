using System;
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
using SFA.DAS.Roatp.Application.Locations.Commands.DeleteLocation;
using SFA.DAS.Roatp.Application.Mediatr.Responses;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.Api.UnitTests.Controllers;

[TestFixture]
public class ProviderLocationDeleteControllerTests
{
    [Test]
    public void WhenDeletingProviderLocation_ThenReadsUserDetailsFromHeaders()
    {
        MethodInfo method = typeof(ProviderLocationDeleteController).GetMethod(nameof(ProviderLocationDeleteController.DeleteProviderLocation));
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
    public async Task WhenDeletingProviderLocation_ThenReturnsNoContent(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] ProviderLocationDeleteController sut,
        int ukprn,
        Guid navigationId,
        string userId,
        string userDisplayName)
    {
        mediatorMock.Setup(m => m.Send(It.Is<DeleteProviderLocationCommand>(c => c.Ukprn == ukprn && c.Id == navigationId), It.IsAny<CancellationToken>())).ReturnsAsync(new ValidatedResponse<bool>(true));

        var result = await sut.DeleteProviderLocation(ukprn, navigationId, userId, userDisplayName);

        using (new AssertionScope())
        {
            result.Should().BeOfType<NoContentResult>();
            mediatorMock.Verify(m => m.Send(It.Is<DeleteProviderLocationCommand>(c => c.Ukprn == ukprn && c.Id == navigationId && c.UserId == userId && c.UserDisplayName == userDisplayName), It.IsAny<CancellationToken>()));
        }
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderLocation_AndLocationIsNotFound_ThenReturnsNotFound(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] ProviderLocationDeleteController sut,
        int ukprn,
        Guid navigationId,
        string userId,
        string userDisplayName)
    {
        mediatorMock.Setup(m => m.Send(It.Is<DeleteProviderLocationCommand>(c => c.Ukprn == ukprn && c.Id == navigationId), It.IsAny<CancellationToken>())).ReturnsAsync(new ValidatedResponse<bool>(false));

        var result = await sut.DeleteProviderLocation(ukprn, navigationId, userId, userDisplayName);

        using (new AssertionScope())
        {
            result.Should().BeOfType<NotFoundResult>();
            mediatorMock.Verify(m => m.Send(It.Is<DeleteProviderLocationCommand>(c => c.Ukprn == ukprn && c.Id == navigationId && c.UserId == userId && c.UserDisplayName == userDisplayName), It.IsAny<CancellationToken>()));
        }
    }
}
