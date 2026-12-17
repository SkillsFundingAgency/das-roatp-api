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
using SFA.DAS.Roatp.Api.Controllers;
using SFA.DAS.Roatp.Api.Models;
using SFA.DAS.Roatp.Application.Mediatr.Responses;
using SFA.DAS.Roatp.Application.Providers.Commands.CreateProvider;
using SFA.DAS.Roatp.Application.Providers.Commands.PatchProvider;
using SFA.DAS.Roatp.Domain.Models;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.Api.UnitTests.Controllers;

public class ProviderEditControllerTests
{
    [Test]
    public async Task PatchProvider_InvokesRequest()
    {
        var ukprn = 10000001;
        var request = new JsonPatchDocument<PatchProvider>();
        var userId = "userId";
        var userDisplayName = "userDisplayName";

        var mediatorMock = new Mock<IMediator>();
        mediatorMock
            .Setup(m => m.Send(It.IsAny<PatchProviderCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidatedResponse<Unit>(Unit.Value));
        var sut = new ProviderEditController(mediatorMock.Object, Mock.Of<ILogger<ProviderEditController>>());

        var result = await sut.PatchProvider(ukprn, request, userId, userDisplayName);

        (result as NoContentResult).Should().NotBeNull();

        mediatorMock.Verify(m => m.Send(It.Is<PatchProviderCommand>(c => c.Ukprn == ukprn), It.IsAny<CancellationToken>()));
    }

    [Test]
    public async Task PatchProvider_WhenValidationFails_ReturnsBadRequest()
    {
        var ukprn = 10000001;
        var request = new JsonPatchDocument<PatchProvider>();
        var userId = "userId";
        var userDisplayName = "userDisplayName";

        var mediatorMock = new Mock<IMediator>();
        mediatorMock
            .Setup(m => m.Send(It.IsAny<PatchProviderCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidatedResponse<Unit>(
            [
                new FluentValidation.Results.ValidationFailure("MarketingInfo", "Must contain only valid characters")
            ]));
        var sut = new ProviderEditController(mediatorMock.Object, Mock.Of<ILogger<ProviderEditController>>());

        var result = await sut.PatchProvider(ukprn, request, userId, userDisplayName);

        (result as BadRequestObjectResult).Should().NotBeNull();
    }

    [Test]
    public void WhenCreatingProvider_ThenReadsUserDetailsFromBody()
    {
        MethodInfo method = typeof(ProviderEditController).GetMethod(nameof(ProviderEditController.CreateProvider));
        ParameterInfo model = method.GetParameters().Single();

        using (new AssertionScope())
        {
            model.ParameterType.Should().Be(typeof(ProviderAddModel));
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
