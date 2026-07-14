using MediatR;
using Microsoft.AspNetCore.Mvc;
using PantauLead.Application.Features.Tracking.Commands;

namespace PantauLead.API.Controllers;

[ApiController]
[Route("r")]
public class TrackingController : ControllerBase
{
    private readonly IMediator _mediator;

    public TrackingController(IMediator mediator) => _mediator = mediator;

    /// <summary>
    /// GET /r/{slug} — logs click and redirects with UTM params
    /// </summary>
    [HttpGet("{slug}")]
    public async Task<IActionResult> TrackClick(string slug)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var result = await _mediator.Send(new LogClickCommand(slug, ipAddress, userAgent));

        // Redirect to landing page with UTM params
        var landingPageUrl = "/landing" + result.RedirectUrl;
        return Redirect(landingPageUrl);
    }
}