using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SFA.DAS.Roatp.Domain.Constants;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Interfaces;
using SFA.DAS.Roatp.Domain.Models;

namespace SFA.DAS.Roatp.Data.Repositories;

internal class ProviderAllowedCoursesRepository(RoatpDataContext _roatpDataContext) : IProviderAllowedCoursesRepository
{
    public async Task<List<ProviderAllowedCourse>> GetProviderAllowedCourses(int ukprn, CourseType courseType, CancellationToken cancellationToken)
    {
        var providerAllowedCourses = await _roatpDataContext.ProviderAllowedCourses
            .Include(p => p.Standard)
            .Include(p => p.ProviderCourse)
            .AsNoTracking()
            .Where(p => p.Ukprn == ukprn && p.Standard.CourseType == courseType)
            .ToListAsync(cancellationToken);
        return providerAllowedCourses;
    }

    public async Task<List<ProviderAllowedCourse>> GetProviderAllowedCoursesByLarsCode(string larsCode, CancellationToken cancellationToken)
    {
        var providerAllowedCourses = await _roatpDataContext.ProviderAllowedCourses
            .Include(x => x.Provider)
            .Where(p => p.LarsCode == larsCode)
            .AsNoTracking().ToListAsync(cancellationToken);
        return providerAllowedCourses;
    }

    public async Task<List<UkprnLarsCodeModel>> GetAllWithLastDateStartsElapsed(CancellationToken cancellationToken)
    {
        return await _roatpDataContext
            .ProviderAllowedCourses
            .Where(pac => pac.LastDateStarts == DateTime.UtcNow.AddDays(-1).Date)
            .AsNoTracking()
            .Select(s => new UkprnLarsCodeModel(s.Ukprn, s.LarsCode))
            .ToListAsync(cancellationToken);
    }

    public async Task CreateProviderAllowedCourse(int ukprn, string larsCode, CourseType courseType, DateTime? lastDateStarts, string userId, string userDisplayName)
    {
        Provider provider = await _roatpDataContext.Providers
            .Include(p => p.ProviderCourseTypes)
            .Include(c => c.ProviderAllowedCourses)
            .FirstOrDefaultAsync(p => p.Ukprn == ukprn);

        if (!provider.ProviderCourseTypes.Any(ct => ct.CourseType == courseType))
        {
            var providerCourseType = new ProviderCourseType
            {
                Ukprn = ukprn,
                CourseType = courseType
            };

            provider.ProviderCourseTypes.Add(providerCourseType);

            _roatpDataContext.Audits.Add(new Audit(
                nameof(ProviderCourseType),
                ukprn.ToString(),
                userId,
                userDisplayName,
                AuditEventTypes.CreateProviderCourseType,
                providerCourseType,
                null));
        }

        var providerAllowedCourse = new ProviderAllowedCourse
        {
            LarsCode = larsCode,
            Ukprn = ukprn,
            LastDateStarts = lastDateStarts?.Date
        };

        provider.ProviderAllowedCourses.Add(providerAllowedCourse);

        _roatpDataContext.Audits.Add(new Audit(
            nameof(ProviderAllowedCourse),
            ukprn.ToString(),
            userId,
            userDisplayName,
            AuditEventTypes.CreateProviderAllowedCourse,
            providerAllowedCourse,
            null));

        await _roatpDataContext.SaveChangesAsync();
    }

    public async Task PutProviderAllowedCourse(int ukprn, string larsCode, DateTime? lastDateStarts, string userId, string userDisplayName)
    {
        ProviderAllowedCourse providerAllowedCourse = await _roatpDataContext.ProviderAllowedCourses
            .FirstAsync(pac => pac.Ukprn == ukprn && pac.LarsCode == larsCode);

        if (providerAllowedCourse.LastDateStarts?.Date == lastDateStarts?.Date) return;

        DateTime? existingLastDateStarts = providerAllowedCourse.LastDateStarts;

        providerAllowedCourse.LastDateStarts = lastDateStarts?.Date;

        _roatpDataContext.Audits.Add(new Audit(
            nameof(ProviderAllowedCourse),
            ukprn.ToString(),
            userId,
            userDisplayName,
            AuditEventTypes.UpdateProviderAllowedCourse,
            new ProviderAllowedCourse
            {
                LarsCode = larsCode,
                Ukprn = ukprn,
                LastDateStarts = existingLastDateStarts
            },
            new ProviderAllowedCourse
            {
                LarsCode = larsCode,
                Ukprn = ukprn,
                LastDateStarts = lastDateStarts
            }));

        await _roatpDataContext.SaveChangesAsync();
    }

    [ExcludeFromCodeCoverage]
    public async Task<ProviderAllowedCourse> GetProviderAllowedCourse(int ukprn, string larsCode, CancellationToken cancellationToken)
    {
        return await _roatpDataContext.ProviderAllowedCourses
            .Include(p => p.Standard.RestrictedCourseView)
            .Include(p => p.ProviderCourse)
            .AsNoTracking()
            .FirstOrDefaultAsync(pac => pac.Ukprn == ukprn && pac.LarsCode == larsCode, cancellationToken);
    }

    public async Task DeleteProviderAllowedCourse(int ukprn, string larscode, string userId, string userDisplayName, string userAction, CancellationToken cancellationToken)
    {
        var providerAllowedCourse = await _roatpDataContext.ProviderAllowedCourses
            .SingleOrDefaultAsync(x => x.LarsCode == larscode && x.Provider.Ukprn == ukprn, cancellationToken);

        if (providerAllowedCourse is null)
        {
            return;
        }

        var audit = new Audit(
            typeof(ProviderAllowedCourse).Name,
            ukprn.ToString(),
            userId,
            userDisplayName,
            userAction,
            providerAllowedCourse,
            null);

        _roatpDataContext.Audits.Add(audit);
        _roatpDataContext.ProviderAllowedCourses.Remove(providerAllowedCourse);

        await _roatpDataContext.SaveChangesAsync(cancellationToken);
    }
}
