namespace AuditApp.Api.Models;

public class AuditQuestion
{
    public int Id { get; set; }
    public string DepartmentKey { get; set; } = null!;
    public string SectionName { get; set; } = null!;
    public string QuestionCode { get; set; } = null!;
    public string QuestionText { get; set; } = null!;
    public string? Description { get; set; }
    public int Score { get; set; }
    public string? Comment { get; set; }
    public string? AssignedTeam { get; set; }
    public string? SheetName { get; set; }
    public int RowNumber { get; set; }
}
