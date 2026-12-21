using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using FluentValidation.TestHelper;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Application.ProviderCourse.Commands.CreateProviderCourse;

namespace SFA.DAS.Roatp.Application.UnitTests.ProviderCourse.Commands.CreateProviderCourse.CreateProviderCourseCommandValidatorTests
{
    [TestFixture]
    public class CreateProviderCourseCommandValidatorLarsCodeValidationTests : CreateProviderCourseCommandValidatorTestBase
    {
        [TestCase(ValidComboLarsCode, false, CreateProviderCourseCommandValidator.LarsCodeUkprnCombinationAlreadyExistsMessage)]
        [TestCase(RegulatedLarsCode, true, "")]
        public async Task LarsCode_Validation(string larsCode, bool isValid, string expectedErrorMessage)
        {
            var command = new CreateProviderCourseCommand { LarsCode = larsCode, Ukprn = ValidUkprn };
            var sut = GetSut();

            var result = await sut.TestValidateAsync(command);

            if (isValid)
                result.ShouldNotHaveValidationErrorFor(c => c.LarsCode);
            else
                result.ShouldHaveValidationErrorFor(c => c.LarsCode).WithErrorMessage(expectedErrorMessage);
        }

        [Test]
        public async Task WhenCreatingProviderCourse_AndExistingCourseIsDeleted_ThenValidationSucceeds()
        {
            var command = new CreateProviderCourseCommand { LarsCode = RegulatedLarsCode, Ukprn = ValidUkprn, IsApprovedByRegulator = true };
            var sut = GetSut();
            providerCoursesReadRepositoryMock.Setup(r => r.GetProviderCourseByUkprn(ValidUkprn, RegulatedLarsCode)).ReturnsAsync(new Domain.Entities.ProviderCourse { IsDeleted = true });

            var result = await sut.TestValidateAsync(command);

            using (new AssertionScope())
            {
                result.ShouldNotHaveValidationErrorFor(c => c.LarsCode);
                providerCoursesReadRepositoryMock.Verify(r => r.GetProviderCourseByUkprn(ValidUkprn, RegulatedLarsCode), Times.Once);
            }
        }
    }
}
