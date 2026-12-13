namespace ZaidimuPortalasMVC.Models;

public class Friendship
{
    public int Id { get; set; }
    public int FirstUserId { get; set; }
    public int SecondUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
