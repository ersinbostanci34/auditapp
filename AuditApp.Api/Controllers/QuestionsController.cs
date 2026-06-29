using AuditApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuditApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QuestionsController : ControllerBase
{
    private readonly QuestionCatalogService _catalogService;

    public QuestionsController(QuestionCatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet]
    [Authorize]
    public IActionResult GetQuestions()
    {
        var questions = _catalogService.GetAllQuestions();
        return Ok(questions);
    }
}
