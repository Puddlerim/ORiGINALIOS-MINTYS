namespace ZaidimuPortalasMVC.Models;

public class WeeklyGame
{
    public int Id { get; set; }
    public int GameId { get; set; }
    public DateTime WeekStart { get; set; }
    public DateTime WeekEnd { get; set; }
    public string Hint { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
