using System;
using System.Collections.Generic;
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
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Api.Controllers;
using SFA.DAS.Roatp.Api.Infrastructure;
using SFA.DAS.Roatp.Application.Mediatr.Responses;
using SFA.DAS.Roatp.Application.ProviderCourseLocations.Commands.BulkDelete;
using SFA.DAS.Roatp.Application.ProviderCourseLocations.Commands.Delete;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.Api.UnitTests.Controllers
{
    [TestFixture]
    public class ProviderCourseLocationsDeleteControllerTests
    {
        [Test]
        public void WhenBulkDeletingProviderCourseLocations_ThenReadsUserDetailsFromHeaders()
        {
            MethodInfo method = typeof(ProviderCourseLocationsDeleteController).GetMethod(nameof(ProviderCourseLocationsDeleteController.BulkDeleteProviderCourseLocations));
            ParameterInfo[] parameters = method.GetParameters();

            ParameterInfo userId = parameters.Single(parameter => parameter.Name == "userId");
            ParameterInfo userDisplayName = parameters.Single(parameter => parameter.Name == "userDisplayName");

            using (new AssertionScope())
            {
                userId.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.RequestHeaders.UserId);
                userId.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
                userDisplayName.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.RequestHeaders.UserDisplayName);
                userDisplayName.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
                parameters.Single(parameter => parameter.Name == "options").GetCustomAttribute<FromQueryAttribute>().Should().NotBeNull();
            }
        }

        [Test, MoqAutoData]
        public async Task WhenBulkDeletingProviderCourseLocations_AndRequestIsValid_ThenReturnsNoContent(
            [Frozen] Mock<IMediator> mediatorMock,
            [Greedy] ProviderCourseLocationsDeleteController sut,
            int ukprn, string larsCode, DeleteProviderCourseLocationOption options, string userId, string userDisplayName)
        {
            mediatorMock.Setup(m => m.Send(It.Is<BulkDeleteProviderCourseLocationsCommand>(c =>
                    c.Ukprn == ukprn
                    && c.LarsCode == larsCode
                    && c.DeleteProviderCourseLocationOptions == options
                    && c.UserId == userId
                    && c.UserDisplayName == userDisplayName), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidatedResponse<int>(1));

            var result = await sut.BulkDeleteProviderCourseLocations(ukprn, larsCode, options, userId, userDisplayName);

            using (new AssertionScope())
            {
                mediatorMock.Verify(m => m.Send(It.Is<BulkDeleteProviderCourseLocationsCommand>(c =>
                    c.Ukprn == ukprn
                    && c.LarsCode == larsCode
                    && c.DeleteProviderCourseLocationOptions == options
                    && c.UserId == userId
                    && c.UserDisplayName == userDisplayName), It.IsAny<CancellationToken>()));
                result.Should().BeOfType<NoContentResult>();
            }
        }

        [Test, MoqAutoData]
        public async Task WhenBulkDeletingProviderCourseLocations_AndRequestIsInvalid_ThenReturnsBadRequest(
            [Frozen] Mock<IMediator> mediatorMock,
            [Greedy] ProviderCourseLocationsDeleteController sut,
            int ukprn, string larsCode, DeleteProviderCourseLocationOption options, string userId, string userDisplayName)
        {
            mediatorMock.Setup(m => m.Send(It.IsAny<BulkDeleteProviderCourseLocationsCommand>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidatedResponse<int>(new List<ValidationFailure> { new ValidationFailure("Ukprn", "invalid") }));

            var result = await sut.BulkDeleteProviderCourseLocations(ukprn, larsCode, options, userId, userDisplayName);

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Test]
        public void WhenDeletingProviderCourseLocation_ThenReadsUserDetailsFromHeaders()
        {
            MethodInfo method = typeof(ProviderCourseLocationsDeleteController).GetMethod(nameof(ProviderCourseLocationsDeleteController.DeleteProviderCourseLocation));
            ParameterInfo[] parameters = method.GetParameters();

            ParameterInfo userId = parameters.Single(parameter => parameter.Name == "userId");
            ParameterInfo userDisplayName = parameters.Single(parameter => parameter.Name == "userDisplayName");

            using (new AssertionScope())
            {
                userId.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.RequestHeaders.UserId);
                userId.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
                userDisplayName.GetCustomAttribute<FromHeaderAttribute>().Name.Should().Be(Constants.RequestHeaders.UserDisplayName);
                userDisplayName.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
            }
        }

        [Test, MoqAutoData]
        public async Task WhenDeletingProviderCourseLocation_AndRequestIsValid_ThenReturnsNoContent(
           [Frozen] Mock<IMediator> mediatorMock,
           [Greedy] ProviderCourseLocationsDeleteController sut,
           int ukprn, string larsCode, Guid id, string userId, string userDisplayName)
        {
            mediatorMock.Setup(m => m.Send(It.Is<DeleteProviderCourseLocationCommand>(c =>
                    c.Ukprn == ukprn
                    && c.LarsCode == larsCode
                    && c.LocationId == id
                    && c.UserId == userId
                    && c.UserDisplayName == userDisplayName), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidatedResponse<Unit>(Unit.Value));

            var result = await sut.DeleteProviderCourseLocation(ukprn, larsCode, id, userId, userDisplayName);

            using (new AssertionScope())
            {
                mediatorMock.Verify(m => m.Send(It.Is<DeleteProviderCourseLocationCommand>(c =>
                    c.Ukprn == ukprn
                    && c.LarsCode == larsCode
                    && c.LocationId == id
                    && c.UserId == userId
                    && c.UserDisplayName == userDisplayName), It.IsAny<CancellationToken>()));
                result.Should().BeOfType<NoContentResult>();
            }
        }

        [Test, MoqAutoData]
        public async Task WhenDeletingProviderCourseLocation_AndRequestIsInvalid_ThenReturnsBadRequest(
            [Frozen] Mock<IMediator> mediatorMock,
            [Greedy] ProviderCourseLocationsDeleteController sut,
            int ukprn, string larsCode, Guid id, string userId, string userDisplayName)
        {
            mediatorMock.Setup(m => m.Send(It.IsAny<DeleteProviderCourseLocationCommand>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidatedResponse<Unit>(new List<ValidationFailure> { new ValidationFailure("Ukprn", "invalid") }));

            var result = await sut.DeleteProviderCourseLocation(ukprn, larsCode, id, userId, userDisplayName);

            result.Should().BeOfType<BadRequestObjectResult>();
        }
    }
}
