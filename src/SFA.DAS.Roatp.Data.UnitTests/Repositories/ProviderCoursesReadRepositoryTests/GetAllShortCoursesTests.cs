using AutoFixture;
using FluentAssertions;
using FluentAssertions.Execution;
using NUnit.Framework;
using SFA.DAS.Roatp.Data.Repositories;
using SFA.DAS.Roatp.Data.UnitTests.Setup;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Models;

namespace SFA.DAS.Roatp.Data.UnitTests.Repositories.ProviderCoursesReadRepositoryTests;

public class GetAllShortCoursesTests
{
    private Fixture _fixture = null!;

    [SetUp]
    public void Before_Each_Test()
    {
        _fixture = new();
        _fixture.Behaviors.Remove(new ThrowingRecursionBehavior());
        _fixture.Behaviors.Add(new OmitOnRecursionBehavior());
    }

    [Test]
    public async Task GetAllShortCourses_ReturnsOnlyShortCourses()
    {
        // seed data
        using var context = RoatpDataContextFactory.CreateInMemoryContext();

        var provider1 = CreateProviderWithUkprn(1001);
        var provider2 = CreateProviderWithUkprn(2001);


        Standard shortCourse1 = CreateStandardWithCourseType(CourseType.ShortCourse);
        Standard shortCourse2 = CreateStandardWithCourseType(CourseType.ShortCourse);
        Standard apprenticeship = CreateStandardWithCourseType(CourseType.Apprenticeship);

        context.ProviderCourses.AddRange(
            CreateProviderCourse(provider1, shortCourse1),
            CreateProviderCourse(provider1, shortCourse2),
            CreateProviderCourse(provider2, apprenticeship)
        );

        await context.SaveChangesAsync();

        // act

        var repo = new ProviderCoursesReadRepository(context);
        var result = await repo.GetAllShortCourses(CancellationToken.None);

        // assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count, Is.EqualTo(2));
        Assert.That(
            result.Select(r => (r.Ukprn, r.LarsCode)).ToArray(),
            Is.EquivalentTo(new[]
            {
                (Ukprn: 1001, Lars: shortCourse1.LarsCode),
                (Ukprn: 1001, Lars: shortCourse2.LarsCode)
            }));
    }

    [Test]
    public async Task GetAllShortCourses_ReturnsEmpty_WhenNoShortCourses()
    {
        using var context = RoatpDataContextFactory.CreateInMemoryContext();
        var provider = CreateProviderWithUkprn(3001);
        var longStandard = CreateStandardWithCourseType(CourseType.Apprenticeship);

        context.ProviderCourses.Add(CreateProviderCourse(provider, longStandard));

        await context.SaveChangesAsync();

        var repo = new ProviderCoursesReadRepository(context);
        var result = await repo.GetAllShortCourses(CancellationToken.None);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count, Is.EqualTo(0));
    }

    [Test]
    public async Task WhenGettingAllShortCourses_AndCourseIsDeleted_ThenDeletedCourseIsExcluded()
    {
        using var context = RoatpDataContextFactory.CreateInMemoryContext();
        var provider = CreateProviderWithUkprn(4001);
        var activeShortCourse = CreateStandardWithCourseType(CourseType.ShortCourse);
        var deletedShortCourse = CreateStandardWithCourseType(CourseType.ShortCourse);

        context.ProviderCourses.AddRange(
            CreateProviderCourse(provider, activeShortCourse),
            CreateProviderCourse(provider, deletedShortCourse, isDeleted: true)
        );

        await context.SaveChangesAsync();

        var repo = new ProviderCoursesReadRepository(context);
        var result = await repo.GetAllShortCourses(CancellationToken.None);

        using (new AssertionScope())
        {
            result.Should().ContainSingle();
            result.Single().Should().BeEquivalentTo(new { Ukprn = 4001, LarsCode = activeShortCourse.LarsCode });
        }
    }

    private Provider CreateProviderWithUkprn(int ukprn)
        => _fixture
        .Build<Provider>()
        .With(p => p.Ukprn, ukprn)
        .Without(p => p.Locations)
        .Without(p => p.Courses)
        .Without(p => p.ProviderContacts)
        .Without(p => p.ProviderAddress)
        .Without(p => p.ProviderRegistrationDetail)
        .Without(p => p.ProviderCourseTypes)
        .Create();

    private Standard CreateStandardWithCourseType(CourseType courseType)
        => _fixture
        .Build<Standard>()
        .With(s => s.CourseType, courseType)
        .Without(s => s.ProviderCourses)
        .Without(s => s.ProviderAllowedCourses)
        .Create();

    private ProviderCourse CreateProviderCourse(Provider provider, Standard course, bool isDeleted = false)
        => _fixture
        .Build<ProviderCourse>()
        .With(pc => pc.Provider, provider)
        .With(pc => pc.Standard, course)
        .With(pc => pc.IsDeleted, isDeleted)
        .With(pc => pc.DeletedDate, isDeleted ? DateTime.UtcNow : null)
        .Without(pc => pc.Locations)
        .Create();
}
