using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SFA.DAS.Roatp.Domain.Constants;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Interfaces;
using SFA.DAS.Roatp.Domain.Models;

namespace SFA.DAS.Roatp.Data.Repositories;

[ExcludeFromCodeCoverage]
internal class ProviderCoursesWriteRepository : IProviderCoursesWriteRepository
{
    private readonly RoatpDataContext _roatpDataContext;
    private readonly ILogger<ProviderCoursesWriteRepository> _logger;
    public ProviderCoursesWriteRepository(RoatpDataContext context, ILogger<ProviderCoursesWriteRepository> logger)
    {
        _roatpDataContext = context;
        _logger = logger;
    }

    public async Task<ProviderCourse> PatchProviderCourse(ProviderCourse patchedProviderCourseEntity, int ukprn, string larscode, string userId, string userDisplayName, string userAction)
    {
        var providerCourse = await _roatpDataContext.ProviderCourses.FindAsync(patchedProviderCourseEntity.Id);

        var strategy = _roatpDataContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _roatpDataContext.Database.BeginTransactionAsync();
            try
            {
                Audit audit = new(typeof(ProviderCourse).Name, providerCourse.Id.ToString(), userId, userDisplayName, userAction, providerCourse, patchedProviderCourseEntity);

                _roatpDataContext.Audits.Add(audit);

                providerCourse.ContactUsEmail = patchedProviderCourseEntity.ContactUsEmail;
                providerCourse.ContactUsPhoneNumber = patchedProviderCourseEntity.ContactUsPhoneNumber;
                providerCourse.StandardInfoUrl = patchedProviderCourseEntity.StandardInfoUrl;
                providerCourse.IsApprovedByRegulator = patchedProviderCourseEntity.IsApprovedByRegulator;
                providerCourse.HasOnlineDeliveryOption = patchedProviderCourseEntity.HasOnlineDeliveryOption;

                await _roatpDataContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "ProviderCourse update failed for ukprn {Ukprn}, larscode {LarsCode} providerCourseId {ProviderCourseId} by userId {UserId}", ukprn, larscode, patchedProviderCourseEntity.Id, userId);
                throw;
            }
        });

        return providerCourse;
    }

    public async Task<ProviderCourse> CreateProviderCourse(ProviderCourse providerCourse, int ukprn, string userId, string userDisplayName, string userAction)
    {
        var strategy = _roatpDataContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _roatpDataContext.Database.BeginTransactionAsync();
            try
            {
                await _roatpDataContext.ProviderCourses.AddAsync(providerCourse);

                Audit audit = new(typeof(ProviderCourse).Name, ukprn.ToString(), userId, userDisplayName, userAction, providerCourse, null);

                _roatpDataContext.Audits.Add(audit);

                await _roatpDataContext.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "ProviderCourse Create failed for ukprn {Ukprn}, larscode {LarsCode} by userId {UserId}", ukprn, providerCourse.LarsCode, userId);
                throw;
            }
        });
        return providerCourse;
    }

    public async Task<ProviderCourse> RestoreProviderCourse(ProviderCourse providerCourse, int ukprn, string userId, string userDisplayName, string userAction)
    {
        var existingProviderCourse = await _roatpDataContext.ProviderCourses
            .Include(c => c.Locations)
            .SingleAsync(c => c.Id == providerCourse.Id);

        var strategy = _roatpDataContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _roatpDataContext.Database.BeginTransactionAsync();
            try
            {
                Audit audit = new(typeof(ProviderCourse).Name, existingProviderCourse.Id.ToString(), userId, userDisplayName, userAction, existingProviderCourse, providerCourse);

                _roatpDataContext.Audits.Add(audit);

                existingProviderCourse.DeletedDate = null;
                existingProviderCourse.ContactUsEmail = providerCourse.ContactUsEmail;
                existingProviderCourse.ContactUsPhoneNumber = providerCourse.ContactUsPhoneNumber;
                existingProviderCourse.StandardInfoUrl = providerCourse.StandardInfoUrl;
                existingProviderCourse.IsApprovedByRegulator = providerCourse.IsApprovedByRegulator;
                existingProviderCourse.HasOnlineDeliveryOption = providerCourse.HasOnlineDeliveryOption;

                foreach (var location in providerCourse.Locations)
                {
                    existingProviderCourse.Locations.Add(location);
                }

                await _roatpDataContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "ProviderCourse restore failed for Ukprn {Ukprn}, LarsCode {LarsCode} by UserId {UserId}", ukprn, providerCourse.LarsCode, userId);
                throw;
            }
        });

        return existingProviderCourse;
    }

    public async Task Delete(int ukprn, string larscode, string userId, string userDisplayName, string userAction)
    {
        var strategy = _roatpDataContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _roatpDataContext.Database.BeginTransactionAsync();
            try
            {
                var providerCourse = await _roatpDataContext.ProviderCourses
                .Where(l => l.LarsCode == larscode && l.Provider.Ukprn == ukprn && l.DeletedDate == null)
                .Include(l => l.Locations)
                .SingleAsync();

                var shortlists = await _roatpDataContext.Shortlists
                    .Where(s => s.Ukprn == ukprn && s.LarsCode == larscode)
                    .ToListAsync();

                Audit audit = new(typeof(ProviderCourse).Name, providerCourse.Id.ToString(), userId, userDisplayName, userAction, providerCourse, null);

                _roatpDataContext.Audits.Add(audit);

                providerCourse.DeletedDate = DateTime.UtcNow;
                _roatpDataContext.ProviderCoursesLocations.RemoveRange(providerCourse.Locations);
                _roatpDataContext.Shortlists.RemoveRange(shortlists);

                await _roatpDataContext.SaveChangesAsync();

                var unusedRegionalLocations = await _roatpDataContext.ProviderLocations
                    .Where(l => l.ProviderId == providerCourse.ProviderId
                        && l.LocationType == LocationType.Regional
                        && !l.ProviderCourseLocations.Any())
                    .ToListAsync();

                if (unusedRegionalLocations.Count > 0)
                {
                    Audit locationAudit = new(typeof(ProviderLocation).Name, ukprn.ToString(), userId, userDisplayName, AuditEventTypes.BulkDeleteProviderLocation, unusedRegionalLocations, null);
                    _roatpDataContext.Audits.Add(locationAudit);
                    _roatpDataContext.ProviderLocations.RemoveRange(unusedRegionalLocations);
                    await _roatpDataContext.SaveChangesAsync();
                    _logger.LogInformation("Deleted {NumberOfUnusedRegionalLocationsDeleted} provider locations for Ukprn:{Ukprn}", unusedRegionalLocations.Count, ukprn);
                }

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "ProviderCourse delete failed for Ukprn {Ukprn}, LarsCode {LarsCode} by UserId {UserId}", ukprn, larscode, userId);
                throw;
            }
        });
    }
}