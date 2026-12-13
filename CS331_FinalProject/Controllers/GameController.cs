using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CS331_FinalProject.Controllers;

[ApiController]
[Authorize]
[Route("api/game")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class GameController(DatabaseConnection database) : ControllerBase
{
    private const double MaximumScore = 1_000_000_000_000_000;

    [HttpGet]
    public IActionResult Get() => Update();

    [HttpPost("clicks")]
    public IActionResult Click(ClickRequest request) => Update(clicks: request.Clicks);

    [HttpPost("upgrades")]
    public IActionResult Buy(UpgradeRequest request)
    {
        if (request.Upgrade is not ("autoClicker" or "godClick"))
            return BadRequest("Unknown upgrade.");
        return Update(upgrade: request.Upgrade);
    }

    private IActionResult Update(int clicks = 0, string? upgrade = null)
    {
        var username = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        // A SQLite write transaction serializes changes, including requests from
        // multiple tabs, so simultaneous clicks/purchases cannot overwrite progress.
        using var transaction = database.Database.BeginTransaction();
        var user = database.Users.Find(username);
        if (user == null) return Unauthorized();
        var game = database.GameProgress.Find(username);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (game == null)
        {
            game = new GameProgress { Username = username, Score = Math.Max(0, user.CookieCount), UpdatedAt = now };
            database.GameProgress.Add(game);
        }
        var seconds = Math.Max(0, (now - game.UpdatedAt) / 1000.0);
        game.Score = Math.Min(MaximumScore, game.Score + seconds * game.AutoClickers);
        game.UpdatedAt = now;
        game.Score = Math.Min(MaximumScore, game.Score + clicks * (1 + 10.0 * game.GodClicks));
        if (upgrade != null)
        {
            var owned = upgrade == "autoClicker" ? game.AutoClickers : game.GodClicks;
            var cost = Cost(upgrade == "autoClicker" ? 10 : 50, owned);
            if (cost > game.Score) return BadRequest("You need more points for this upgrade.");
            game.Score -= cost;
            if (upgrade == "autoClicker") game.AutoClickers++;
            else game.GodClicks++;
        }
        database.SaveChanges();
        transaction.Commit();
        return Ok(new
        {
            username, game.Score, game.AutoClickers, game.GodClicks,
            clicksPerClick = 1 + 10 * game.GodClicks,
            clicksPerSecond = game.AutoClickers,
            autoClickerCost = Cost(10, game.AutoClickers),
            godClickCost = Cost(50, game.GodClicks)
        });
    }

    private static double Cost(int initial, int owned) =>
        Math.Min(MaximumScore + 1, Math.Ceiling(initial * Math.Pow(1.15, owned)));
}

public sealed class ClickRequest
{
    [Range(1, 100)]
    public int Clicks { get; set; }
}

public sealed class UpgradeRequest
{
    [Required]
    public string Upgrade { get; set; } = string.Empty;
}
