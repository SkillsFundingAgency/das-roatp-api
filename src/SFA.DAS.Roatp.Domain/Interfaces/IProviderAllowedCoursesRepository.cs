using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Models;

namespace SFA.DAS.Roatp.Domain.Interfaces;

public interface IProviderAllowedCoursesRepository
{
    Task<List<ProviderAllowedCourse>> GetProviderAllowedCourses(int ukprn, CourseType courseType, CancellationToken cancellationToken);
    Task<List<ProviderAllowedCourse>> GetProviderAllowedCoursesByLarsCode(string larsCode, CancellationToken cancellationToken);
    Task<ProviderAllowedCourse> GetProviderAllowedCourse(int ukprn, string larsCode, CancellationToken cancellationToken);
    Task<List<UkprnLarsCodeModel>> GetAllWithLastDateStartsElapsed(CancellationToken cancellationToken);
    Task CreateProviderAllowedCourse(int ukprn, string larsCode, CourseType courseType, DateTime? lastDateStarts, string userId, string userDisplayName);
    Task PutProviderAllowedCourse(int ukprn, string larsCode, DateTime? lastDateStarts, string userId, string userDisplayName);
    Task DeleteProviderAllowedCourse(int ukprn, string larscode, string userId, string userDisplayName, string userAction, CancellationToken cancellationToken);
}
