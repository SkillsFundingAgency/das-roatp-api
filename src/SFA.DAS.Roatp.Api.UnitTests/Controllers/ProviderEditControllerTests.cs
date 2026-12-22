using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.JsonPatch;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Api.Controllers;
using SFA.DAS.Roatp.Api.Infrastructure;
using SFA.DAS.Roatp.Api.Models;
using SFA.DAS.Roatp.Application.Mediatr.Responses;
using SFA.DAS.Roatp.Application.Providers.Commands.CreateProvider;
using SFA.DAS.Roatp.Application.Providers.Commands.PatchProvider;
using SFA.DAS.Roatp.Domain.Models;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.Api.UnitTests.Controllers;

[TestFixture]
public class ProviderEditControllerTests
{
    [Test]
    public void WhenPatchingProvider_ThenReadsUserDetailsFromHeaders()
    {
        MethodInfo method = typeof(ProviderEditController).GetMethod(nameof(ProviderEditController.PatchProvider));
        ParameterInfo userId = method.GetParameters().Single(parameter => parameter.Name == "userId");
        ParameterInfo userDisplayName = method.GetParameters().Single(parameter => parameter.Name == "userDisplayName");
        ParameterInfo request = method.GetParameters().Single(parameter => parameter.Name == "request");

        using (new AssertionScope())
        {
            userId.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.RequestHeaders.UserId);
            userDisplayName.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.RequestHeaders.UserDisplayName);
            userId.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
            userDisplayName.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
            userId.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
            userDisplayName.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
            request.GetCustomAttribute<FromBodyAttribute>().Should().NotBeNull();
        }
    }

    [Test, MoqAutoData]
    public async Task WhenPatchingProvider_ThenReturnsNoContent(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] ProviderEditController sut,
        int ukprn,
        string userId,
        string userDisplayName)
    {
        var request = new JsonPatchDocument<PatchProvider>();
        mediatorMock
            .Setup(m => m.Send(It.IsAny<PatchProviderCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidatedResponse<Unit>(Unit.Value));

        var result = await sut.PatchProvider(ukprn, request, userId, userDisplayName);

        using (new AssertionScope())
        {
            result.Should().BeOfType<NoContentResult>();
            mediatorMock.Verify(m => m.Send(It.Is<PatchProviderCommand>(c =>
                c.Ukprn == ukprn
                && c.UserId == userId
                && c.UserDisplayName == userDisplayName
                && c.Patch == request), It.IsAny<CancellationToken>()));
        }
    }

    [Test, MoqAutoData]
    public async Task WhenPatchingProvider_AndValidationFails_ThenReturnsBadRequest(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] ProviderEditController sut,
        int ukprn,
        string userId,
        string userDisplayName)
    {
        var request = new JsonPatchDocument<PatchProvider>();
        mediatorMock
            .Setup(m => m.Send(It.IsAny<PatchProviderCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidatedResponse<Unit>(
            [
                new ValidationFailure("MarketingInfo", "Must contain only valid characters")
            ]));

        var result = await sut.PatchProvider(ukprn, request, userId, userDisplayName);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Test]
    public void WhenCreatingProvider_ThenReadsUserDetailsFromBody()
    {
        MethodInfo method = typeof(ProviderEditController).GetMethod(nameof(ProviderEditController.CreateProvider));
        ParameterInfo model = method.GetParameters().Single();

        using (new AssertionScope())
        {
            model.ParameterType.Should().Be<ProviderAddModel>();
            model.GetCustomAttribute<FromBodyAttribute>().Should().NotBeNull();
            model.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
            typeof(ProviderAddModel).GetProperty(nameof(ProviderAddModel.UserId)).Should().NotBeNull();
            typeof(ProviderAddModel).GetProperty(nameof(ProviderAddModel.UserDisplayName)).Should().NotBeNull();
        }
    }

    [Test, MoqAutoData]
    public async Task WhenCreatingProvider_ThenReturnsCreated(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] ProviderEditController sut,
        ProviderAddModel model,
        int providerId)
    {
        mediatorMock.Setup(m => m.Send(It.IsAny<CreateProviderCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ValidatedResponse<int>(providerId));

        var result = await sut.CreateProvider(model);

        using (new AssertionScope())
        {
            result.Should().BeOfType<CreatedResult>();
            result.As<CreatedResult>().Location.Should().Be($"/providers/{model.Ukprn}");
            mediatorMock.Verify(m => m.Send(It.Is<CreateProviderCommand>(c =>
                c.Ukprn == model.Ukprn
                && c.UserId == model.UserId
                && c.UserDisplayName == model.UserDisplayName
                && c.LegalName == model.LegalName
                && c.TradingName == model.TradingName),
                It.IsAny<CancellationToken>()));
        }
    }
}
