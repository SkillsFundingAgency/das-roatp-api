namespace SFA.DAS.Roatp.Jobs.Configuration;

public class EmailConfiguration
{
    public const int ForecastGraceDays = -14;
    public string InitialForecastEmailTemplateId { get; set; }
    public string ForecastPeriodicalReminderEmailTemplateId { get; set; }
    public string CourseFundingStatusChangedEmailTemplateId { get; set; }
    public string CourseManagementWebUrl { get; set; }
    public string ProviderAccountsWebUrl { get; set; }
}
