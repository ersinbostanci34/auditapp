using System.Text.RegularExpressions;
using AuditApp.Api.Data;
using AuditApp.Api.Models;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace AuditApp.Api.Services;

public class ExcelImportService
{
    private readonly AuditAppDbContext _dbContext;

    public ExcelImportService(AuditAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> ImportQuestionsFromWorkbookAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Excel workbook not found", filePath);

        await using var stream = File.OpenRead(filePath);
        return await ImportQuestionsFromStreamAsync(stream);
    }

    public async Task<int> ImportQuestionsFromWorkbookAsync(IFormFile workbookFile)
    {
        if (workbookFile == null)
            throw new ArgumentNullException(nameof(workbookFile));

        await using var memoryStream = new MemoryStream();
        await workbookFile.CopyToAsync(memoryStream);
        memoryStream.Position = 0;

        return await ImportQuestionsFromStreamAsync(memoryStream);
    }

    public async Task<IReadOnlyList<DepartmentSummary>> GetDepartmentSummariesAsync()
    {
        return await _dbContext.AuditQuestions
            .GroupBy(q => q.DepartmentKey)
            .Select(g => new DepartmentSummary
            {
                DepartmentKey = g.Key,
                QuestionCount = g.Count(),
                TotalScore = g.Sum(q => q.Score),
                AverageScore = g.Average(q => q.Score)
            })
            .OrderBy(s => s.DepartmentKey)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<ServiceSummary>> GetServiceSummariesAsync()
    {
        return await _dbContext.AuditQuestions
            .GroupBy(q => string.IsNullOrWhiteSpace(q.AssignedTeam) ? "Unknown" : q.AssignedTeam!)
            .Select(g => new ServiceSummary
            {
                ServiceKey = g.Key,
                QuestionCount = g.Count(),
                TotalScore = g.Sum(q => q.Score),
                AverageScore = g.Average(q => q.Score)
            })
            .OrderBy(s => s.ServiceKey)
            .ToListAsync();
    }

    private async Task<int> ImportQuestionsFromStreamAsync(Stream workbookStream)
    {
        if (workbookStream == null)
            throw new ArgumentNullException(nameof(workbookStream));

        using var document = SpreadsheetDocument.Open(workbookStream, false);
        var importCount = ImportQuestions(document);
        await _dbContext.SaveChangesAsync();
        return importCount;
    }

    private int ImportQuestions(SpreadsheetDocument document)
    {
        var workbookPart = document.WorkbookPart ?? throw new InvalidOperationException("Workbook part missing");
        var workbook = workbookPart.Workbook ?? throw new InvalidOperationException("Workbook missing");
        var sharedStrings = ReadSharedStrings(workbookPart);

        var worksheets = workbook
            .Descendants<Sheet>()
            .Where(s => s.Id != null)
            .ToList();

        var importCount = 0;

        foreach (var sheet in worksheets)
        {
            var sheetName = sheet.Name?.Value ?? string.Empty;
            var sheetId = sheet.Id?.Value;
            if (string.IsNullOrEmpty(sheetId))
                continue;

            var worksheetPart = workbookPart.GetPartById(sheetId) as WorksheetPart;
            if (worksheetPart?.Worksheet == null)
                continue;

            var rows = worksheetPart.Worksheet.Descendants<Row>().ToList();
            var headerRow = rows.FirstOrDefault(r => r.RowIndex?.Value == 5);
            if (headerRow == null)
                continue;

            string currentSection = string.Empty;
            foreach (var row in rows)
            {
                var rowIndex = row.RowIndex?.Value;
                if (!rowIndex.HasValue || rowIndex.Value <= 6)
                    continue;

                var rowNumber = (int)rowIndex.Value;

                var cells = row.Elements<Cell>().ToList();
                var cellA = GetCellValue(cells, "A", sharedStrings);
                var cellB = GetCellValue(cells, "B", sharedStrings);
                var description = GetCellValue(cells, "C", sharedStrings);
                var score = ParseScore(GetCellValue(cells, "J", sharedStrings));
                var comment = GetCellValue(cells, "I", sharedStrings);

                if (string.IsNullOrWhiteSpace(cellB))
                    continue;

                if (string.IsNullOrWhiteSpace(cellA) && IsSectionHeader(cellB))
                {
                    currentSection = TrimSection(cellB);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(cellA))
                    continue;

                var question = new AuditQuestion
                {
                    DepartmentKey = sheetName,
                    SectionName = currentSection,
                    QuestionCode = cellA,
                    QuestionText = cellB,
                    Description = description,
                    Score = score,
                    Comment = comment,
                    AssignedTeam = cellA,
                    SheetName = sheetName,
                    RowNumber = rowNumber
                };

                _dbContext.AuditQuestions.Add(question);
                importCount++;
            }
        }

        return importCount;
    }

    private static IReadOnlyList<string> ReadSharedStrings(WorkbookPart workbookPart)
    {
        if (workbookPart.SharedStringTablePart == null)
            return Array.Empty<string>();

        return workbookPart.SharedStringTablePart.SharedStringTable?
            .Elements<DocumentFormat.OpenXml.Spreadsheet.SharedStringItem>()
            .Select(item => string.Concat(item.Descendants<DocumentFormat.OpenXml.Spreadsheet.Text>().Select(t => t.Text ?? string.Empty)))
            .ToList() ?? new List<string>();
    }

    private static string GetCellValue(IEnumerable<DocumentFormat.OpenXml.Spreadsheet.Cell> cells, string columnName, IReadOnlyList<string> sharedStrings)
    {
        var cell = cells.FirstOrDefault(c => GetColumnName(c.CellReference?.Value) == columnName);
        if (cell == null)
            return string.Empty;

        var value = cell.CellValue?.Text ?? string.Empty;
        if (cell.DataType?.Value == DocumentFormat.OpenXml.Spreadsheet.CellValues.SharedString && int.TryParse(value, out var index))
            return index < sharedStrings.Count ? sharedStrings[index] : string.Empty;

        return value;
    }

    private static string GetColumnName(string? cellReference)
    {
        if (string.IsNullOrEmpty(cellReference))
            return string.Empty;

        return Regex.Match(cellReference, "^[A-Z]+")?.Value ?? string.Empty;
    }

    private static int ParseScore(string scoreText)
    {
        if (int.TryParse(scoreText, out var score))
            return score;

        return 0;
    }

    private static bool IsSectionHeader(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var trimmed = text.Trim();
        return trimmed.StartsWith("1.") || trimmed.StartsWith("2.") || trimmed.StartsWith("3.") || trimmed.StartsWith("4.") || trimmed.StartsWith("5.") || trimmed.StartsWith("6.") || trimmed.StartsWith("7.") || trimmed.StartsWith("8.") || trimmed.StartsWith("9.") || trimmed.StartsWith("10.");
    }

    private static string TrimSection(string sectionValue)
    {
        if (string.IsNullOrWhiteSpace(sectionValue))
            return string.Empty;

        return sectionValue.Trim();
    }
}
