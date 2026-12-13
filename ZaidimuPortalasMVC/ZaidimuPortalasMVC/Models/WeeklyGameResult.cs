namespace ZaidimuPortalasMVC.Models;

public class WeeklyGameResult
{
    public int Id { get; set; }
    public int WeeklyGameId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int AttemptCount { get; set; }
    public bool Won { get; set; } = false;
    public DateTime? CompletedAt { get; set; }
}
