namespace AuditApp.Api.Models;

public class ServiceSummary
{
    public string ServiceKey { get; set; } = null!;
    public int QuestionCount { get; set; }
    public int TotalScore { get; set; }
    public double AverageScore { get; set; }
}
