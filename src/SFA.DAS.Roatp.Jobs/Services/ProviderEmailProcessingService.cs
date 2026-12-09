using Microsoft.IdentityModel.Tokens;
using SFA.DAS.Roatp.Jobs.ApiClients;
using SFA.DAS.Roatp.Jobs.ApiModels;

namespace SFA.DAS.Roatp.Jobs.Services;

public class ProviderEmailProcessingService(ICourseManagementOuterApiClient _courseManagementOuterApiClient) : IProviderEmailProcessingService
{
    private const int BatchSize = 10;
    private const int EmailThrottlingInSeconds = 1000;
    public async Task SendEmailsInBatches(IEnumerable<ProviderEmailModel> models)
    {
        if (models.IsNullOrEmpty())
        {
            return;
        }

        var batches = models.Chunk(BatchSize);

        foreach (var batch in batches) await ProcessBatch(batch);
    }

    private async Task ProcessBatch(ProviderEmailModel[] batch)
    {
        List<Task> tasks = [];
        foreach (ProviderEmailModel model in batch)
        {
            var ukprn = model.Tokens[ProviderEmailTokens.Ukprn];
            tasks.Add(_courseManagementOuterApiClient.Post($"providers/{ukprn}/emails", model));
        }

        tasks.Add(Task.Delay(EmailThrottlingInSeconds));
        await Task.WhenAll(tasks);
    }
}
