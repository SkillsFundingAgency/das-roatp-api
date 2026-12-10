using NUnit.Framework;
using SFA.DAS.Roatp.Data.Repositories;
using SFA.DAS.Roatp.Data.UnitTests.Setup;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Models;

namespace SFA.DAS.Roatp.Data.UnitTests.Repositories.ProviderAllowedCoursesRepositoryTests;

public class GetProviderAllowedCoursesByLarsCodeTests
{
    [Test]
    public async Task WhenCoursesExistForLarsCode_ThenReturnMatchingCourses()
    {
        using var context = RoatpDataContextFactory.CreateInMemoryContext();

        const string matchingLarsCode = "100";
        const string otherLarsCode = "200";

        var provider = new Provider
        {
            Ukprn = 12345678,
            LegalName = "Test Provider",
        };

        context.ProviderAllowedCourses.AddRange(
            new ProviderAllowedCourse { LarsCode = matchingLarsCode, Provider = provider },
            new ProviderAllowedCourse { LarsCode = matchingLarsCode, Provider = provider },
            new ProviderAllowedCourse { LarsCode = otherLarsCode, Provider = provider });

        await context.SaveChangesAsync();

        var repository = new ProviderAllowedCoursesRepository(context);

        var result = await repository.GetProviderAllowedCoursesByLarsCode(matchingLarsCode, CancellationToken.None);

        Assert.That(result.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task WhenNoCoursesExistForLarsCode_ThenReturnEmptyList()
    {
        using var context = RoatpDataContextFactory.CreateInMemoryContext();

        context.ProviderAllowedCourses.AddRange(
            new ProviderAllowedCourse { LarsCode = "100" },
            new ProviderAllowedCourse { LarsCode = "200" });

        await context.SaveChangesAsync();

        var repository = new ProviderAllowedCoursesRepository(context);

        var result = await repository.GetProviderAllowedCoursesByLarsCode("300", CancellationToken.None);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task WhenCoursesHaveYesterdayAsLastDateStarts_ThenReturnMatchingUkprnAndLarsCode()
    {
        using var context = RoatpDataContextFactory.CreateInMemoryContext();

        var matchingDate = DateTime.UtcNow.AddDays(-1).Date;
        var provider = new Provider { Ukprn = 12345678, LegalName = "Test Provider" };

        context.ProviderAllowedCourses.AddRange(
            new ProviderAllowedCourse
            {
                Ukprn = provider.Ukprn,
                LarsCode = "100",
                LastDateStarts = matchingDate,
                Provider = provider
            },
            new ProviderAllowedCourse
            {
                Ukprn = provider.Ukprn,
                LarsCode = "200",
                LastDateStarts = DateTime.UtcNow.Date,
                Provider = provider
            });

        await context.SaveChangesAsync();

        var repository = new ProviderAllowedCoursesRepository(context);

        var result = await repository.GetAllWithLastDateStartsElapsed(
            CancellationToken.None);

        Assert.That(result, Is.EquivalentTo(new[]
        {
            new UkprnLarsCodeModel(provider.Ukprn, "100")
        }));
    }

    [Test]
    public async Task WhenNoCoursesHaveYesterdayAsLastDateStarts_ThenReturnEmptyList()
    {
        using var context = RoatpDataContextFactory.CreateInMemoryContext();

        context.ProviderAllowedCourses.Add(
            new ProviderAllowedCourse
            {
                Ukprn = 12345678,
                LarsCode = "100",
                LastDateStarts = DateTime.UtcNow.Date
            });

        await context.SaveChangesAsync();

        var repository = new ProviderAllowedCoursesRepository(context);

        var result = await repository.GetAllWithLastDateStartsElapsed(
            CancellationToken.None);

        Assert.That(result, Is.Empty);
    }
}
