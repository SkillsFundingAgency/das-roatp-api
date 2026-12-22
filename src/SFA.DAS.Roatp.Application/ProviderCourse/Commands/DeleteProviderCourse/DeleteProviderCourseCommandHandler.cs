using MediatR;
using Microsoft.Extensions.Logging;
using SFA.DAS.Roatp.Domain.Constants;
using SFA.DAS.Roatp.Domain.Interfaces;
using System.Threading;
using System.Threading.Tasks;
using SFA.DAS.Roatp.Application.Mediatr.Responses;

namespace SFA.DAS.Roatp.Application.ProviderCourse.Commands.DeleteProviderCourse
{
    public class DeleteProviderCourseCommandHandler(
        IProviderCoursesWriteRepository _providerCoursesWriteRepository,
        ILogger<DeleteProviderCourseCommandHandler> _logger) : IRequestHandler<DeleteProviderCourseCommand, ValidatedResponse<bool>>
    {
        public async Task<ValidatedResponse<bool>> Handle(DeleteProviderCourseCommand command, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Provider course will be deleted for Ukprn:{Ukprn} LarsCode:{LarsCode} by User {UserId}", command.Ukprn, command.LarsCode, command.UserId);
            await _providerCoursesWriteRepository.Delete(command.Ukprn, command.LarsCode, command.UserId, command.UserDisplayName, AuditEventTypes.DeleteProviderCourse);
            return new ValidatedResponse<bool>(true);
        }
    }
}
