using FluentValidation;
using SFA.DAS.Roatp.Application.Common;
using SFA.DAS.Roatp.Domain.Interfaces;

namespace SFA.DAS.Roatp.Application.Locations.Commands.CleanUpProviderLocations;

public class CleanUpProviderLocationsCommandValidator : AbstractValidator<CleanUpProviderLocationsCommand>
{
    public CleanUpProviderLocationsCommandValidator(IProvidersReadRepository providersReadRepository)
    {
        Include(new UkprnValidator(providersReadRepository));

        Include(new UserInfoValidator());
    }
}
