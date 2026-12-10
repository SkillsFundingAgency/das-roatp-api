using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Api.Controllers;
using SFA.DAS.Roatp.Api.Infrastructure;
using SFA.DAS.Roatp.Application.Common;
using SFA.DAS.Roatp.Application.ProviderAllowedCourses.Commands.DeleteProviderAllowedCourse;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.Api.UnitTests.Controllers.ProviderAllowedCoursesControllerTests;

public class DeleteProviderAllowedCoursesTests
{
    [Test]
    public void WhenDeletingProviderAllowedCourse_ThenReadsUserDetailsFromHeaders()
    {
        MethodInfo method = typeof(ProviderAllowedCoursesController).GetMethod(nameof(ProviderAllowedCoursesController.DeleteProviderAllowedCourse))!;
        ParameterInfo userId = method.GetParameters().Single(parameter => parameter.Name == "userId");
        ParameterInfo userDisplayName = method.GetParameters().Single(parameter => parameter.Name == "userDisplayName");

        using (new AssertionScope())
        {
            userId.GetCustomAttribute<FromHeaderAttribute>()!.Name.Should().Be(Constants.RequestHeaders.UserId);
            userDisplayName.GetCustomAttribute<FromHeaderAttribute>()!.Name.Should().Be(Constants.RequestHeaders.UserDisplayName);
            userId.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
            userDisplayName.GetCustomAttribute<FromQueryAttribute>().Should().BeNull();
            userId.GetCustomAttribute<System.ComponentModel.DataAnnotations.RequiredAttribute>().Should().NotBeNull();
            userDisplayName.GetCustomAttribute<System.ComponentModel.DataAnnotations.RequiredAttribute>().Should().NotBeNull();
        }
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderAllowedCourse_AndUkprnAndLarsCodeAreValid_ThenReturnsNoContent(
        [Frozen] Mock<IMediator> mediatorMock,
        [Frozen] Mock<IValidator<IUkprnAndLarsCodeValidator>> validatorMock,
        [Greedy] ProviderAllowedCoursesController sut,
        int ukprn,
        string larsCode,
        string userId,
        string userDisplayName)
    {
        validatorMock
            .Setup(v => v.ValidateAsync(It.Is<IUkprnAndLarsCodeValidator>(x => x.Ukprn == ukprn && x.LarsCode == larsCode), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        mediatorMock
            .Setup(m => m.Send(It.IsAny<DeleteProviderAllowedCourseCommand>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await sut.DeleteProviderAllowedCourse(ukprn, larsCode, userId, userDisplayName);

        using (new AssertionScope())
        {
            result.Should().BeOfType<NoContentResult>();
            mediatorMock.Verify(m => m.Send(
                It.Is<DeleteProviderAllowedCourseCommand>(command =>
                    command.Ukprn == ukprn &&
                    command.LarsCode == larsCode.ToUpper().Trim() &&
                    command.UserId == userId &&
                    command.UserDisplayName == userDisplayName),
                It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderAllowedCourse_AndUkprnAndLarsCodeAreInvalid_ThenReturnsNotFound(
        [Frozen] Mock<IMediator> mediatorMock,
        [Frozen] Mock<IValidator<IUkprnAndLarsCodeValidator>> validatorMock,
        [Greedy] ProviderAllowedCoursesController sut,
        int ukprn,
        string larsCode,
        string userId,
        string userDisplayName)
    {
        validatorMock
            .Setup(v => v.ValidateAsync(It.Is<IUkprnAndLarsCodeValidator>(x => x.Ukprn == ukprn && x.LarsCode == larsCode), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(
            [
                new ValidationFailure(
                    nameof(IUkprnAndLarsCodeValidator.LarsCode),
                    ProviderCourseValidator.InvalidLarsCodeErrorMessage)
            ]));

        var result = await sut.DeleteProviderAllowedCourse(ukprn, larsCode, userId, userDisplayName);

        using (new AssertionScope())
        {
            result.Should().BeOfType<NotFoundObjectResult>();
            mediatorMock.Verify(m => m.Send(It.IsAny<DeleteProviderAllowedCourseCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
