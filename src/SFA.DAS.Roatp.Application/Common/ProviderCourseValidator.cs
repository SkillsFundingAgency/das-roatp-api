using FluentValidation;
using SFA.DAS.Roatp.Domain.Interfaces;

namespace SFA.DAS.Roatp.Application.Common;

public static class ProviderCourseValidator
{
    public const string InvalidLarsCodeErrorMessage = "Invalid larsCode";
    public const string MustBeAddedToTheProviderProfileValidationMessage = "The course must be added to the provider profile";

    public static IRuleBuilderOptions<T, string> MustBeAddedToTheProviderProfile<T>(this IRuleBuilder<T, string> ruleBuilder, IProviderCoursesReadRepository providerCoursesReadRepository) where T : IProviderCourseValidator
    {
        return ruleBuilder.MustAsync(async (context, larsCode, cancellation) =>
        {
            var providerCourse = await providerCoursesReadRepository.GetProviderCourseByUkprn(context.Ukprn, larsCode);

            return providerCourse != null && !providerCourse.IsDeleted;
        }).WithMessage(MustBeAddedToTheProviderProfileValidationMessage);
    }
}
