using NUnit.Framework;
using SFA.DAS.Roatp.Data.Repositories;
using SFA.DAS.Roatp.Data.UnitTests.Setup;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Models;

namespace SFA.DAS.Roatp.Data.UnitTests.Repositories.AuditRepositoryTests;

public class GetProviderCoursesWithProviderAllowedCourseAuditChangesTests
{
    [Test]
    public async Task WhenMatchingAuditsExist_ThenReturnUkprnAndLarsCode()
    {
        using var context = RoatpDataContextFactory.CreateInMemoryContext();

        var yesterday = DateTime.UtcNow.AddDays(-1).Date;

        context.Audits.AddRange(
            new Audit
            {
                EntityType = nameof(ProviderAllowedCourse),
                EntityId = "12345678",
                LarsCode = "100",
                AuditDate = yesterday,
                UserAction = "Updated",
                UserId = "test-user"
            },
            new Audit
            {
                EntityType = nameof(ProviderAllowedCourse),
                EntityId = "87654321",
                LarsCode = "200",
                AuditDate = DateTime.UtcNow.Date,
                UserAction = "Updated",
                UserId = "test-user"
            },
            new Audit
            {
                EntityType = "OtherEntity",
                EntityId = "11111111",
                LarsCode = "300",
                AuditDate = yesterday,
                UserAction = "Updated",
                UserId = "test-user"
            });

        await context.SaveChangesAsync();

        var repository = new AuditRepository(context);

        var result = await repository.GetChangesToProviderAllowedCourse(
            CancellationToken.None);

        Assert.That(result, Is.EquivalentTo(new[]
        {
            new UkprnLarsCodeModel(12345678, "100")
        }));
    }

    [Test]
    public async Task WhenNoMatchingAuditsExist_ThenReturnEmptyList()
    {
        using var context = RoatpDataContextFactory.CreateInMemoryContext();

        context.Audits.Add(
            new Audit
            {
                EntityType = "OtherEntity",
                EntityId = "12345678",
                LarsCode = "100",
                AuditDate = DateTime.UtcNow.Date,
                UserAction = "Updated",
                UserId = "test-user"
            });

        await context.SaveChangesAsync();

        var repository = new AuditRepository(context);

        var result = await repository.GetChangesToProviderAllowedCourse(
            CancellationToken.None);

        Assert.That(result, Is.Empty);
    }
}
