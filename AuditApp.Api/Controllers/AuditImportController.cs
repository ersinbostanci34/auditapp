using AuditApp.Api.Data;
using AuditApp.Api.Models;
using AuditApp.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuditApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditImportController : ControllerBase
{
    private readonly ExcelImportService _excelImportService;
    private readonly AuditAppDbContext _dbContext;

    public AuditImportController(ExcelImportService excelImportService, AuditAppDbContext dbContext)
    {
        _excelImportService = excelImportService;
        _dbContext = dbContext;
    }

    [HttpPost("import-workbook")]
    public async Task<IActionResult> ImportWorkbook([FromQuery] string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return BadRequest("fileName query parameter is required.");

        var filePath = Path.IsPathRooted(fileName)
            ? fileName
            : Path.Combine(Directory.GetCurrentDirectory(), fileName);

        if (!System.IO.File.Exists(filePath))
            return NotFound($"Workbook not found: {fileName}");

        var count = await _excelImportService.ImportQuestionsFromWorkbookAsync(filePath);
        return Ok(new { ImportedQuestionCount = count });
    }

    [HttpPost("upload-workbook")]
    public async Task<IActionResult> UploadWorkbook(IFormFile workbookFile)
    {
        if (workbookFile == null || workbookFile.Length == 0)
            return BadRequest("A non-empty workbook file is required.");

        var count = await _excelImportService.ImportQuestionsFromWorkbookAsync(workbookFile);
        return Ok(new { ImportedQuestionCount = count });
    }

    [HttpGet("questions")]
    public async Task<IActionResult> GetQuestions()
    {
        var questions = await _dbContext.AuditQuestions
            .OrderBy(q => q.SheetName)
            .ThenBy(q => q.RowNumber)
            .ToListAsync();

        return Ok(questions);
    }

    [HttpGet("summaries/departments")]
    public async Task<IActionResult> GetDepartmentSummaries()
    {
        var summaries = await _excelImportService.GetDepartmentSummariesAsync();
        return Ok(summaries);
    }

    [HttpGet("summaries/services")]
    public async Task<IActionResult> GetServiceSummaries()
    {
        var summaries = await _excelImportService.GetServiceSummariesAsync();
        return Ok(summaries);
    }
}
