using System.Linq;
using System.Threading.Tasks;
using FluentValidation;
using SFA.DAS.Roatp.Application.Common;
using SFA.DAS.Roatp.Domain.Interfaces;

namespace SFA.DAS.Roatp.Application.ProviderCourse.Commands.CreateProviderCourse;

public class CreateProviderCourseCommandValidator : AbstractValidator<CreateProviderCourseCommand>
{
    public const string RegulatedStandardMustBeApprovedMessage = "The standard is regulated and you must be approved by the regulator";
    public const string RegulatorsApprovalNotRequired = "This course is not regulated, IsApprovedByRegulator should be null";
    public const string EitherNationalOrRegionalMessage = "If the national delivery option is available, then the sub-regions are not required";
    public const string AtleastOneLocationIsRequiredMessage = "National or online delivery option is not set and there are no regions or provider locations either. Any one of these is required.";
    public const string LocationIdNotFoundMessage = "At least one of the location ids was not found";
    public const string RegionIdNotFoundMessage = "At least one of the region id was not found";
    public const string LarsCodeUkprnCombinationAlreadyExistsMessage = "Ukprn and LarsCode combination already exists";
    public const string LarsCodeInvalidMessage = "Larscode must be greater than zero";

    public CreateProviderCourseCommandValidator(
        IProvidersReadRepository providersReadRepository,
        IStandardsReadRepository standardsReadRepository,
        IProviderCoursesReadRepository providerCoursesReadRepository,
        IProviderLocationsReadRepository providerLocationsReadRepository,
        IRegionsReadRepository regionsReadRepository,
        IProviderCourseTypesRepository providerCourseTypesReadRepository,
        IProviderAllowedCoursesRepository providerAllowedCoursesRepository)
    {
        Include(new UserInfoValidator());

        Include(new UkprnValidator(providersReadRepository));
        RuleFor(x => x.LarsCode)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(LarsCodeInvalidMessage)
            .MustAsync(async (model, larsCode, _) =>
            {
                var providerCourse = await providerCoursesReadRepository.GetProviderCourseByUkprn(model.Ukprn, larsCode);
                return providerCourse == null || providerCourse.IsDeleted;
            })
            .WithMessage(LarsCodeUkprnCombinationAlreadyExistsMessage)
            .When(_ => true, ApplyConditionTo.CurrentValidator);

        WhenAsync(
            async (command, _) => await IsStandardRegulated(command.LarsCode, standardsReadRepository),
            () =>
            {
                RuleFor(c => c.IsApprovedByRegulator)
                    .Equal(true)
                    .WithMessage(RegulatedStandardMustBeApprovedMessage);
            })
            .Otherwise(() =>
            {
                RuleFor(c => c.IsApprovedByRegulator)
                    .Null()
                    .WithMessage(RegulatorsApprovalNotRequired);
            });

        When((command) => command.HasNationalDeliveryOption, () =>
            {
                RuleFor((c) => c.SubregionIds)
                    .Empty()
                    .WithMessage(EitherNationalOrRegionalMessage);
            })
            .Otherwise(() =>
            {
                When((command) => !command.HasOnlineDeliveryOption && command.SubregionIds.Count == 0, () =>
                    {
                        RuleFor((c) => c.ProviderLocations)
                            .NotEmpty()
                            .WithMessage(AtleastOneLocationIsRequiredMessage)
                            .MustAsync(
                                async (command, providerLocations, _) =>
                                {
                                    var locations = await providerLocationsReadRepository.GetAllProviderLocations(command.Ukprn);
                                    return !providerLocations.Any(providerLocation => locations.All(l => l.NavigationId != providerLocation.ProviderLocationId));
                                })
                            .WithMessage(LocationIdNotFoundMessage);
                    })
                    .Otherwise(() =>
                    {
                        RuleFor((c) => c.SubregionIds)
                            .MustAsync(async (subregionIds, _) =>
                            {
                                var regions = await regionsReadRepository.GetAllRegions();
                                return subregionIds.All(id => regions.Any(r => r.Id == id));
                            })
                            .WithMessage(RegionIdNotFoundMessage);
                    });
            });

        RuleFor(c => c.ContactUsEmail)
            .NotEmpty()
            .WithMessage(c => ValidationMessages.IsRequired(nameof(c.ContactUsEmail)))
            .MustBeValidEmail();

        RuleFor(c => c.ContactUsPhoneNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(c => ValidationMessages.IsRequired(nameof(c.ContactUsPhoneNumber)))
            .Matches(Constants.RegularExpressions.ValidCharactersRegex)
            .WithMessage(ValidationMessages.InvalidCharactersErrorMessage)
            .MustBeValidPhoneNumber();

        RuleFor(c => c.StandardInfoUrl)
            .NotEmpty()
            .WithMessage(c => ValidationMessages.IsRequired(nameof(c.StandardInfoUrl)))
            .MustBeValidUrl("Website");

        Include(new CourseTypeValidator(providerCourseTypesReadRepository, standardsReadRepository, providerAllowedCoursesRepository));
    }

    private static async Task<bool> IsStandardRegulated(string larsCode, IStandardsReadRepository standardsReadRepository)
    {
        var standard = await standardsReadRepository.GetStandard(larsCode);
        var result = standard.IsRegulatedForProvider;
        return result;
    }
}
