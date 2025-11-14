using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PMO.Application.Commands.Documents;
using PMO.Application.Queries.Documents;

namespace PMO.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DocumentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(IMediator mediator, ILogger<DocumentsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost("upload")]
    [RequestSizeLimit(52428800)] // 50MB
    public async Task<IActionResult> UploadDocument([FromForm] UploadDocumentCommand command)
    {
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetDocument(Guid id)
    {
        var query = new GetDocumentDetailsQuery { DocumentId = id };
        var result = await _mediator.Send(query);
        return result != null ? Ok(result) : NotFound();
    }

    [HttpPost("{id}/extraction")]
    [AllowAnonymous] // Allow Python worker to call this
    public async Task<IActionResult> RecordExtraction(Guid id, [FromBody] RecordDocumentExtractionCommand command)
    {
        command.DocumentId = id;
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpPost("{id}/retry")]
    public async Task<IActionResult> RetryProcessing(Guid id)
    {
        var command = new RetryDocumentProcessingCommand { DocumentId = id };
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpGet("project/{projectId}")]
    public async Task<IActionResult> GetProjectDocuments(Guid projectId)
    {
        var query = new GetProjectDocumentsQuery { ProjectId = projectId };
        var result = await _mediator.Send(query);
        return Ok(result);
    }
}