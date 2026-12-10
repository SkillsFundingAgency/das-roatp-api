using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SFA.DAS.Roatp.Domain.Models;

namespace SFA.DAS.Roatp.Domain.Interfaces;

public interface IAuditRepository
{
    Task<List<UkprnLarsCodeModel>> GetChangesToProviderAllowedCourse(CancellationToken cancellationToken);
}
