using FluentValidation;
using SFA.DAS.Roatp.Application.Common;
using SFA.DAS.Roatp.Domain.Interfaces;

namespace SFA.DAS.Roatp.Application.ProviderCourse.Commands.DeleteProviderCourse
{
    public class DeleteProviderCourseCommandValidator : AbstractValidator<DeleteProviderCourseCommand>
    {
        public DeleteProviderCourseCommandValidator(IProvidersReadRepository providersReadRepository, IProviderCoursesReadRepository providerCoursesReadRepository)
        {
            Include(new UkprnValidator(providersReadRepository));

            RuleFor(x => x.LarsCode)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage(ProviderCourseValidator.InvalidLarsCodeErrorMessage)
                .MustBeAddedToTheProviderProfile(providerCoursesReadRepository);

            Include(new UserInfoValidator());
        }
    }
}
