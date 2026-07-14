using MediatR;
using Microsoft.AspNetCore.Mvc;
using PantauLead.Application.Features.Dashboard.Queries;

namespace PantauLead.API.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly IMediator _mediator;

    public DashboardController(IMediator mediator) => _mediator = mediator;

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var fromDate = from ?? DateTime.UtcNow.AddMonths(-1);
        var toDate = to ?? DateTime.UtcNow;
        return Ok(await _mediator.Send(new GetDashboardSummaryQuery(fromDate, toDate)));
    }
}