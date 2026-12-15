using System.Threading.Tasks;
using FluentValidation.TestHelper;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Application.Locations.Commands.CleanUpProviderLocations;
using SFA.DAS.Roatp.Domain.Interfaces;

namespace SFA.DAS.Roatp.Application.UnitTests.Locations.Commands.CleanUpProviderLocations;

[TestFixture]
public class CleanUpProviderLocationsCommandValidatorTests
{
    private readonly string _userId = "userid";
    private readonly string _userDisplayName = "userDisplayName";

    [Test]
    public async Task WhenValidatingCleanUpProviderLocations_AndUkprnIsInvalid_ThenReturnsError()
    {
        var command = new CleanUpProviderLocationsCommand(10012002, _userId, _userDisplayName);

        var sut = new CleanUpProviderLocationsCommandValidator(Mock.Of<IProvidersReadRepository>());

        var result = await sut.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(c => c.Ukprn);
    }

    [TestCase("")]
    [TestCase(null)]
    [TestCase(" ")]
    public async Task WhenValidatingCleanUpProviderLocations_AndUserIdIsEmpty_ThenReturnsError(string userId)
    {
        var command = new CleanUpProviderLocationsCommand(10012002, userId, _userDisplayName);
        var sut = new CleanUpProviderLocationsCommandValidator(Mock.Of<IProvidersReadRepository>());

        var result = await sut.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(c => c.UserId);
    }

    [TestCase("")]
    [TestCase(null)]
    [TestCase(" ")]
    public async Task WhenValidatingCleanUpProviderLocations_AndUserDisplayNameIsEmpty_ThenReturnsError(string userDisplayName)
    {
        var command = new CleanUpProviderLocationsCommand(10012002, _userId, userDisplayName);
        var sut = new CleanUpProviderLocationsCommandValidator(Mock.Of<IProvidersReadRepository>());

        var result = await sut.TestValidateAsync(command);

        result.ShouldHaveValidationErrorFor(c => c.UserDisplayName);
    }
}
