using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SFA.DAS.Roatp.Domain.Interfaces;
using SFA.DAS.Roatp.Domain.Models;
using SFA.DAS.Roatp.Jobs.ApiModels;
using SFA.DAS.Roatp.Jobs.Configuration;
using SFA.DAS.Roatp.Jobs.Services;

namespace SFA.DAS.Roatp.Jobs.Functions;

public class SendCourseFundingStatusChangedEmailsFunction
{
    private readonly ILogger<SendCourseFundingStatusChangedEmailsFunction> _logger;
    private readonly IProviderAllowedCoursesRepository _providerAllowedCoursesRepository;
    private readonly IAuditRepository _auditRepository;
    private readonly IStandardsReadRepository _standardsReadRepository;
    private readonly IProviderEmailProcessingService _providerEmailProcessingService;
    private readonly CourseFundingStatusChangeEmailConfiguration _courseFundingStatusChangeEmailConfiguration;

    public SendCourseFundingStatusChangedEmailsFunction(
        ILogger<SendCourseFundingStatusChangedEmailsFunction> logger,
        IProviderAllowedCoursesRepository providerAllowedCoursesRepository,
        IAuditRepository auditRepository,
        IStandardsReadRepository standardsReadRepository,
        IProviderEmailProcessingService providerEmailProcessingService,
        IOptions<CourseFundingStatusChangeEmailConfiguration> courseFundingStatusChangeEmailConfiguration)
    {
        _logger = logger;
        _providerAllowedCoursesRepository = providerAllowedCoursesRepository;
        _auditRepository = auditRepository;
        _standardsReadRepository = standardsReadRepository;
        _providerEmailProcessingService = providerEmailProcessingService;
        _courseFundingStatusChangeEmailConfiguration = courseFundingStatusChangeEmailConfiguration.Value;
    }

    [Function(nameof(SendCourseFundingStatusChangedEmailsFunction))]
    public async Task Run([TimerTrigger("%SendCourseFundingStatusChangedEmailsSchedule%", RunOnStartup = false)] TimerInfo myTimer, CancellationToken cancellationToken)
    {
        _logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.Now);

        var lastDateStartsElapsedTask = _providerAllowedCoursesRepository.GetAllWithLastDateStartsElapsed(cancellationToken);
        var lastDateStartsChangedTask = _auditRepository.GetChangesToProviderAllowedCourse(cancellationToken);
        var coursesTask = _standardsReadRepository.GetAllStandards();

        await Task.WhenAll(lastDateStartsElapsedTask, lastDateStartsChangedTask, coursesTask);

        var lastDateStartsElapsed = lastDateStartsElapsedTask.Result;
        var lastDateStartsChanged = lastDateStartsChangedTask.Result;
        var courses = coursesTask.Result;

        IEnumerable<CourseFundingStatusChangeModel> emailCandidatesToSend = lastDateStartsElapsed
            .Concat(lastDateStartsChanged)
            .DistinctBy(emailCandidates => (emailCandidates.Ukprn, emailCandidates.LarsCode))
            .Join(
                courses,
                emailCandidate => emailCandidate.LarsCode,
                course => course.LarsCode,
                (emailCandidate, course) => new CourseFundingStatusChangeModel(
                    emailCandidate.Ukprn,
                    emailCandidate.LarsCode,
                    $"{course.Title} (Level {course.Level})"));

        IEnumerable<ProviderEmailModel> models = emailCandidatesToSend.Select(emailCandidateToSend => ConvertToEmailModel(emailCandidateToSend));
        await _providerEmailProcessingService.SendEmailsInBatches(models);
    }

    private ProviderEmailModel ConvertToEmailModel(CourseFundingStatusChangeModel courseFundingStatusChange)
    {
        Dictionary<string, string> tokens = new()
        {
            { ProviderEmailTokens.LarsCode, courseFundingStatusChange.LarsCode },
            { ProviderEmailTokens.CourseName, courseFundingStatusChange.CourseName },
            { ProviderEmailTokens.Ukprn, courseFundingStatusChange.Ukprn.ToString() },
            { ProviderEmailTokens.CourseManagementWebUrl, _courseFundingStatusChangeEmailConfiguration.CourseManagementWebUrl },
            { ProviderEmailTokens.ProviderAccountWebUrl, _courseFundingStatusChangeEmailConfiguration.ProviderAccountsWebUrl }
        };

        return new(_courseFundingStatusChangeEmailConfiguration.CourseFundingStatusChangeEmailTemplateId, tokens);
    }
}