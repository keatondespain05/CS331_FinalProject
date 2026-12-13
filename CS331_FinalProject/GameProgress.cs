using System.ComponentModel.DataAnnotations;

namespace CS331_FinalProject;

public sealed class GameProgress
{
    [Key]
    public string Username { get; set; } = string.Empty;
    public double Score { get; set; }
    public int AutoClickers { get; set; }
    public int GodClicks { get; set; }
    public long UpdatedAt { get; set; }
}
