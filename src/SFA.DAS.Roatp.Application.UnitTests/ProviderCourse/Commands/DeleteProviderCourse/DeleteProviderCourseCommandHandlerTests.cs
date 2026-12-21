using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.Application.ProviderCourse.Commands.DeleteProviderCourse;
using SFA.DAS.Roatp.Domain.Constants;
using SFA.DAS.Roatp.Domain.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.Application.UnitTests.ProviderCourse.Commands.DeleteProviderCourse
{
    [TestFixture]
    public class DeleteProviderCourseCommandHandlerTests
    {
        [Test, RecursiveMoqAutoData()]
        public async Task WhenDeletingProviderCourse_ThenDeletesTheCourse(
            [Frozen] Mock<IProviderCoursesWriteRepository> providerCourseDeleteRepositoryMock,
            DeleteProviderCourseCommand command,
            DeleteProviderCourseCommandHandler sut,
            CancellationToken cancellationToken)
        {
            var response = await sut.Handle(command, cancellationToken);

            using (new AssertionScope())
            {
                providerCourseDeleteRepositoryMock.Verify(d => d.Delete(command.Ukprn, command.LarsCode, command.UserId, command.UserDisplayName, AuditEventTypes.DeleteProviderCourse), Times.Once);
                response.Result.Should().BeTrue();
            }
        }
    }
}
