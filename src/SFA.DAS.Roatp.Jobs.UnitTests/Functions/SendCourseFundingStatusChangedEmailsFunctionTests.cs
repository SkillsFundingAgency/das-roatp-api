using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Interfaces;
using SFA.DAS.Roatp.Domain.Models;
using SFA.DAS.Roatp.Jobs.ApiModels;
using SFA.DAS.Roatp.Jobs.Configuration;
using SFA.DAS.Roatp.Jobs.Functions;
using SFA.DAS.Roatp.Jobs.Services;

namespace SFA.DAS.Roatp.Jobs.UnitTests.Functions;

public class SendCourseFundingStatusChangedEmailsFunctionTests
{
    private const string TemplateId = "template-id";
    private const string CourseManagementUrl = "https://courses.example.test";
    private const string ProviderAccountsUrl = "https://providers.example.test";

    private Mock<IProviderAllowedCoursesRepository> _providerAllowedCoursesRepositoryMock = null!;
    private Mock<IAuditRepository> _auditRepositoryMock = null!;
    private Mock<IStandardsReadRepository> _standardsReadRepositoryMock = null!;
    private Mock<IProviderEmailProcessingService> _providerEmailProcessingServiceMock = null!;
    private SendCourseFundingStatusChangedEmailsFunction _sut = null!;
    private List<ProviderEmailModel> _sentModels = null!;

    [SetUp]
    public void SetUp()
    {
        _providerAllowedCoursesRepositoryMock = new();
        _auditRepositoryMock = new();
        _standardsReadRepositoryMock = new();
        _providerEmailProcessingServiceMock = new();
        _sentModels = [];

        _providerAllowedCoursesRepositoryMock
            .Setup(r => r.GetAllWithLastDateStartsElapsed(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UkprnLarsCodeModel>());

        _auditRepositoryMock
            .Setup(r => r.GetChangesToProviderAllowedCourse(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UkprnLarsCodeModel>());

        _standardsReadRepositoryMock
            .Setup(r => r.GetAllStandards())
            .ReturnsAsync(new List<Standard>());

        _providerEmailProcessingServiceMock
            .Setup(s => s.SendEmailsInBatches(It.IsAny<IEnumerable<ProviderEmailModel>>()))
            .Callback<IEnumerable<ProviderEmailModel>>(models => _sentModels = models.ToList())
            .Returns(Task.CompletedTask);

        var configuration = new CourseFundingStatusChangeEmailConfiguration
        {
            CourseFundingStatusChangeEmailTemplateId = TemplateId,
            CourseManagementWebUrl = CourseManagementUrl,
            ProviderAccountsWebUrl = ProviderAccountsUrl
        };

        _sut = new SendCourseFundingStatusChangedEmailsFunction(
            Mock.Of<ILogger<SendCourseFundingStatusChangedEmailsFunction>>(),
            _providerAllowedCoursesRepositoryMock.Object,
            _auditRepositoryMock.Object,
            _standardsReadRepositoryMock.Object,
            _providerEmailProcessingServiceMock.Object,
            Options.Create(configuration));
    }

    [Test]
    public async Task WhenLastDateStartsElapsedReturnsCandidate_SendsEmailForCandidate()
    {
        const int ukprn = 10012002;
        const string larsCode = "ZSC00001";

        _providerAllowedCoursesRepositoryMock
            .Setup(r => r.GetAllWithLastDateStartsElapsed(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UkprnLarsCodeModel(ukprn, larsCode)]);

        _standardsReadRepositoryMock
            .Setup(r => r.GetAllStandards())
            .ReturnsAsync([
                new Standard { LarsCode = larsCode, Title = "Example course", Level = 3 }
            ]);

        await _sut.Run(new TimerInfo(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(_sentModels, Has.Count.EqualTo(1));
            Assert.That(_sentModels[0].Tokens[ProviderEmailTokens.Ukprn], Is.EqualTo(ukprn.ToString()));
            Assert.That(_sentModels[0].Tokens[ProviderEmailTokens.LarsCode], Is.EqualTo(larsCode));
            Assert.That(_sentModels[0].Tokens[ProviderEmailTokens.CourseName], Is.EqualTo("Example course (Level 3)"));
        });

        _providerEmailProcessingServiceMock.Verify(s => s.SendEmailsInBatches(It.IsAny<IEnumerable<ProviderEmailModel>>()), Times.Once);
    }

    [Test]
    public async Task WhenLastDateStartsChangedReturnsCandidate_SendsEmailForCandidate()
    {
        const int ukprn = 10012003;
        const string larsCode = "ZSC00002";

        _auditRepositoryMock
            .Setup(r => r.GetChangesToProviderAllowedCourse(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UkprnLarsCodeModel(ukprn, larsCode)]);

        _standardsReadRepositoryMock
            .Setup(r => r.GetAllStandards())
            .ReturnsAsync([
                new Standard { LarsCode = larsCode, Title = "Another course", Level = 4 }
            ]);

        await _sut.Run(new TimerInfo(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(_sentModels, Has.Count.EqualTo(1));
            Assert.That(_sentModels[0].Tokens[ProviderEmailTokens.Ukprn], Is.EqualTo(ukprn.ToString()));
            Assert.That(_sentModels[0].Tokens[ProviderEmailTokens.LarsCode], Is.EqualTo(larsCode));
            Assert.That(_sentModels[0].Tokens[ProviderEmailTokens.CourseName], Is.EqualTo("Another course (Level 4)"));
        });

        _providerEmailProcessingServiceMock.Verify(s => s.SendEmailsInBatches(It.IsAny<IEnumerable<ProviderEmailModel>>()), Times.Once);
    }

    [Test]
    public async Task WhenBothSourcesReturnCandidates_SendsDistinctEmailsForBothSources()
    {
        const int firstUkprn = 10012004;
        const int secondUkprn = 10012005;
        const string firstLarsCode = "ZSC00003";
        const string secondLarsCode = "ZSC00004";

        _providerAllowedCoursesRepositoryMock
            .Setup(r => r.GetAllWithLastDateStartsElapsed(It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new UkprnLarsCodeModel(firstUkprn, firstLarsCode),
                new UkprnLarsCodeModel(secondUkprn, secondLarsCode)
            ]);

        _auditRepositoryMock
            .Setup(r => r.GetChangesToProviderAllowedCourse(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UkprnLarsCodeModel(firstUkprn, firstLarsCode)]);

        _standardsReadRepositoryMock
            .Setup(r => r.GetAllStandards())
            .ReturnsAsync([
                new Standard { LarsCode = firstLarsCode, Title = "First course", Level = 2 },
                new Standard { LarsCode = secondLarsCode, Title = "Second course", Level = 5 }
            ]);

        await _sut.Run(new TimerInfo(), CancellationToken.None);

        Assert.That(_sentModels, Has.Count.EqualTo(2));

        var firstEmail = _sentModels.Single(
            model => model.Tokens[ProviderEmailTokens.Ukprn] == firstUkprn.ToString());
        Assert.That(firstEmail.Tokens[ProviderEmailTokens.LarsCode], Is.EqualTo(firstLarsCode));
        Assert.That(firstEmail.Tokens[ProviderEmailTokens.CourseName], Is.EqualTo("First course (Level 2)"));

        var secondEmail = _sentModels.Single(
            model => model.Tokens[ProviderEmailTokens.Ukprn] == secondUkprn.ToString());
        Assert.That(secondEmail.Tokens[ProviderEmailTokens.LarsCode], Is.EqualTo(secondLarsCode));
        Assert.That(secondEmail.Tokens[ProviderEmailTokens.CourseName], Is.EqualTo("Second course (Level 5)"));
    }

    [Test]
    public async Task ConvertsCandidateToEmailModelWithConfiguredTemplateAndTokens()
    {
        const int ukprn = 10012006;
        const string larsCode = "ZSC00006";

        _providerAllowedCoursesRepositoryMock
            .Setup(r => r.GetAllWithLastDateStartsElapsed(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UkprnLarsCodeModel(ukprn, larsCode)]);

        _standardsReadRepositoryMock
            .Setup(r => r.GetAllStandards())
            .ReturnsAsync([
                new Standard { LarsCode = larsCode, Title = "Course for token test", Level = 6 }
            ]);

        await _sut.Run(new TimerInfo(), CancellationToken.None);

        Assert.That(_sentModels, Has.Count.EqualTo(1));

        var model = _sentModels[0];

        Assert.Multiple(() =>
        {
            Assert.That(model.TemplateId, Is.EqualTo(TemplateId));
            Assert.That(model.Tokens[ProviderEmailTokens.Ukprn], Is.EqualTo(ukprn.ToString()));
            Assert.That(model.Tokens[ProviderEmailTokens.LarsCode], Is.EqualTo(larsCode));
            Assert.That(model.Tokens[ProviderEmailTokens.CourseName], Is.EqualTo("Course for token test (Level 6)"));
            Assert.That(model.Tokens[ProviderEmailTokens.CourseManagementWebUrl], Is.EqualTo(CourseManagementUrl));
            Assert.That(model.Tokens[ProviderEmailTokens.ProviderAccountWebUrl], Is.EqualTo(ProviderAccountsUrl));
        });
    }
}
