using AuditApp.Api.Models;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;

namespace AuditApp.Api.Services;

public class QuestionCatalogService
{
    private readonly IReadOnlyList<AuditQuestion> _questions;
    private readonly IConfiguration _configuration;

    public QuestionCatalogService(IConfiguration configuration)
    {
        _configuration = configuration;
        _questions = LoadQuestionsFromWorkbook();
    }

    public IReadOnlyList<AuditQuestion> GetAllQuestions() => _questions;

    private IReadOnlyList<AuditQuestion> LoadQuestionsFromWorkbook()
    {
        var path = _configuration["QuestionWorkbookPath"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return Array.Empty<AuditQuestion>();

        using var document = SpreadsheetDocument.Open(path, false);
        var workbookPart = document.WorkbookPart ?? throw new InvalidOperationException("Workbook part missing");
        var workbook = workbookPart.Workbook ?? throw new InvalidOperationException("Workbook missing");
        var sharedStrings = ReadSharedStrings(workbookPart);

        var sheets = workbook.Descendants<Sheet>()
            .Where(s => s.Id != null)
            .ToList();

        var questions = new List<AuditQuestion>();
        var nextId = 1;

        foreach (var sheet in sheets)
        {
            var sheetName = sheet.Name?.Value ?? string.Empty;
            var sheetId = sheet.Id?.Value;
            if (string.IsNullOrEmpty(sheetId))
                continue;

            var worksheetPart = workbookPart.GetPartById(sheetId) as WorksheetPart;
            if (worksheetPart?.Worksheet == null)
                continue;

            var rows = worksheetPart.Worksheet.Descendants<Row>().ToList();
            var currentSection = string.Empty;
            foreach (var row in rows)
            {
                var rowIndex = row.RowIndex?.Value;
                if (!rowIndex.HasValue)
                    continue;

                var cells = row.Elements<Cell>().ToList();
                var cellA = GetCellValue(cells, "A", sharedStrings);
                var cellB = GetCellValue(cells, "B", sharedStrings);
                var description = GetCellValue(cells, "C", sharedStrings);
                var questionText = cellB?.Trim() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(questionText))
                    continue;

                if (string.IsNullOrWhiteSpace(cellA) && IsSectionHeader(questionText))
                {
                    currentSection = questionText;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(cellA))
                    continue;

                questions.Add(new AuditQuestion
                {
                    Id = nextId++,
                    DepartmentKey = sheetName,
                    SectionName = currentSection,
                    QuestionCode = cellA,
                    QuestionText = questionText,
                    Description = description,
                    Score = 0,
                    SheetName = sheetName,
                    RowNumber = (int)rowIndex.Value
                });
            }
        }

        return questions;
    }

    private static IReadOnlyList<string> ReadSharedStrings(WorkbookPart workbookPart)
    {
        if (workbookPart.SharedStringTablePart == null)
            return Array.Empty<string>();

        return workbookPart.SharedStringTablePart.SharedStringTable?
            .Elements<SharedStringItem>()
            .Select(item => string.Concat(item.Descendants<Text>().Select(t => t.Text ?? string.Empty)))
            .ToList() ?? new List<string>();
    }

    private static string GetCellValue(IEnumerable<Cell> cells, string columnName, IReadOnlyList<string> sharedStrings)
    {
        var cell = cells.FirstOrDefault(c => GetColumnName(c.CellReference?.Value) == columnName);
        if (cell == null)
            return string.Empty;

        var value = cell.CellValue?.Text ?? string.Empty;
        if (cell.DataType?.Value == CellValues.SharedString && int.TryParse(value, out var index))
            return index < sharedStrings.Count ? sharedStrings[index] : string.Empty;

        return value;
    }

    private static string GetColumnName(string? cellReference)
    {
        if (string.IsNullOrEmpty(cellReference))
            return string.Empty;

        return Regex.Match(cellReference, "^[A-Z]+")?.Value ?? string.Empty;
    }

    private static bool IsSectionHeader(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var trimmed = text.Trim();
        return trimmed.StartsWith("1.") || trimmed.StartsWith("2.") || trimmed.StartsWith("3.") || trimmed.StartsWith("4.") || trimmed.StartsWith("5.") || trimmed.StartsWith("6.") || trimmed.StartsWith("7.") || trimmed.StartsWith("8.") || trimmed.StartsWith("9.") || trimmed.StartsWith("10.");
    }
}