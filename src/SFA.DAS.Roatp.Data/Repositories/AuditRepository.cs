using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SFA.DAS.Roatp.Domain.Entities;
using SFA.DAS.Roatp.Domain.Interfaces;
using SFA.DAS.Roatp.Domain.Models;

namespace SFA.DAS.Roatp.Data.Repositories;

public class AuditRepository(RoatpDataContext _roatpDataContext) : IAuditRepository
{
    public async Task<List<UkprnLarsCodeModel>> GetChangesToProviderAllowedCourse(CancellationToken cancellationToken)
    {
        return await _roatpDataContext
            .Audits
            .Where(a => a.EntityType == nameof(ProviderAllowedCourse) && a.AuditDate.Date == DateTime.UtcNow.AddDays(-1).Date)
            .AsNoTracking()
            .Select(s => new UkprnLarsCodeModel(int.Parse(s.EntityId), s.LarsCode))
            .ToListAsync(cancellationToken);
    }
}
