using FluentValidation;
using SFA.DAS.Roatp.Domain.Interfaces;

namespace SFA.DAS.Roatp.Application.Common
{
    public class ProviderCourseValidator : AbstractValidator<IProviderCourseValidator>
    {
        public const string InvalidLarsCodeErrorMessage = "Invalid larsCode";
        public const string ProviderCourseNotFoundErrorMessage = "No provider course found with given ukprn and larsCode";

        public ProviderCourseValidator(IProvidersReadRepository providersReadRepository, IProviderCoursesReadRepository providerCoursesReadRepository)
        {
            RuleFor(x => x.LarsCode)
               .Cascade(CascadeMode.Stop)
               .NotEmpty().WithMessage(InvalidLarsCodeErrorMessage)
               .MustAsync(async (model, larsCode, cancellation) =>
               {
                   var provider = await providersReadRepository.GetByUkprn(model.Ukprn);
                   if (provider == null) return false;
                   var providerCourse = await providerCoursesReadRepository.GetProviderCourse(provider.Id, larsCode);
                   return providerCourse != null && !providerCourse.IsDeleted;
               })
               .WithMessage(ProviderCourseNotFoundErrorMessage);
        }
    }
}
