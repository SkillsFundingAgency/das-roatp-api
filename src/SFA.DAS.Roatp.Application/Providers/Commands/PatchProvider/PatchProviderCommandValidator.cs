using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using FluentValidation;
using SFA.DAS.Roatp.Application.Common;
using SFA.DAS.Roatp.Domain.Interfaces;

namespace SFA.DAS.Roatp.Application.Providers.Commands.PatchProvider
{
    public class PatchProviderCommandValidator : AbstractValidator<PatchProviderCommand>
    {
        public const string Replace = "replace";
        public const string NoPatchOperationsPresentErrorMessage = "There are no patch operations in this call";
        public const string PatchOperationContainsUnavailableFieldErrorMessage = "This patch operation contains an unexpected field and will not continue";
        public const string PatchOperationContainsUnavailableOperationErrorMessage = "This patch operation contains an unexpected operation and will not continue";

        public static readonly IList<string> PatchFields = new ReadOnlyCollection<string>(
            [
                "MarketingInfo",
            ]);

        public PatchProviderCommandValidator(IProvidersReadRepository providersReadRepository)
        {
            Include(new UserInfoValidator());
            Include(new UkprnValidator(providersReadRepository));

            RuleFor(c => c.Patch.Operations.Count).GreaterThan(0).WithMessage(NoPatchOperationsPresentErrorMessage);

            RuleFor(c => c.Patch.Operations.Count(operation => !PatchFields.Contains(operation.path)))
                .Equal(0)
                .WithMessage(PatchOperationContainsUnavailableFieldErrorMessage);

            RuleFor(c => c.Patch.Operations.Count(operation => !operation.op.Equals(Replace, StringComparison.CurrentCultureIgnoreCase)))
                .Equal(0)
                .WithMessage(PatchOperationContainsUnavailableOperationErrorMessage);

            RuleFor(c => c.MarketingInfo)
                .NotEmpty()
                .MaximumLength(750)
                .Matches(Constants.RegularExpressions.ProviderDescriptionValidCharactersRegex)
                .When(c => !string.IsNullOrWhiteSpace(c.MarketingInfo), ApplyConditionTo.CurrentValidator)
                .WithMessage(ValidationMessages.InvalidCharactersErrorMessage)
                .When(c => c.IsPresentMarketingInfo);
        }
    }
}
