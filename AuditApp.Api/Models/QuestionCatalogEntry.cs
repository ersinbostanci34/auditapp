namespace AuditApp.Api.Models;

public class QuestionCatalogEntry
{
    public int Id { get; set; }
    public string DepartmentKey { get; set; } = null!;
    public string SectionName { get; set; } = null!;
    public string QuestionCode { get; set; } = null!;
    public string QuestionText { get; set; } = null!;
    public string? Description { get; set; }
    public string? SheetName { get; set; }
    public int RowNumber { get; set; }
}
