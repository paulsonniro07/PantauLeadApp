using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PantauLead.Application.Common.Interfaces;

namespace PantauLead.API.Controllers;

[ApiController]
[Route("api/rag")]
public class RagController : ControllerBase
{
    private readonly IRagQueryService _ragQueryService;

    public RagController(IRagQueryService ragQueryService)
    {
        _ragQueryService = ragQueryService;
    }

    /// <summary>
    /// POST /api/rag/query — Ask a natural-language question about leads.
    /// JWT-protected. Returns grounded answer with cited lead IDs.
    /// </summary>
    [Authorize]
    [HttpPost("query")]
    public async Task<IActionResult> Query([FromBody] RagQuery request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            return BadRequest(new { message = "Question is required" });

        var result = await _ragQueryService.AskAsync(request, ct);
        return Ok(result);
    }
}