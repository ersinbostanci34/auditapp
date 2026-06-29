namespace AuditApp.Api.Models;

public class DepartmentSummary
{
    public string DepartmentKey { get; set; } = null!;
    public int QuestionCount { get; set; }
    public int TotalScore { get; set; }
    public double AverageScore { get; set; }
}
