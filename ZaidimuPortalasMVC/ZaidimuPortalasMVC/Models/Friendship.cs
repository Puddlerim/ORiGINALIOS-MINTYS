namespace ZaidimuPortalasMVC.Models;

public class Friendship
{
    public int Id { get; set; }
    public string FirstUserId { get; set; } = string.Empty;
    public string SecondUserId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
