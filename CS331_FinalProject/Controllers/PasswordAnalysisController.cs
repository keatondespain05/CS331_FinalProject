using CS331_FinalProject.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CS331_FinalProject.Controllers;

[ApiController]
[Route("api/password-analysis")]
[EnableRateLimiting("password-analysis")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PasswordAnalysisController(PasswordAdviceService service) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Analyze(PasswordIndicators indicators, CancellationToken cancellationToken)
    {
        var advice = await service.AnalyzeAsync(indicators, cancellationToken);
        if (advice == null)
            return Ok(new { available = false, message = "AI feedback is unavailable right now. The local strength estimate and tips still work." });
        return Ok(new { available = true, advice.Rating, advice.Summary, advice.Tips });
    }
}
