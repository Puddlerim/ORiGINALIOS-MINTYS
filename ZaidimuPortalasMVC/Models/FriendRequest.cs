namespace ZaidimuPortalasMVC.Models;

public class FriendRequest
{
    public int Id { get; set; }
    public int SenderId { get; set; }
    public int RecipientId { get; set; }
    public string? Message { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public DateTime? AnsweredAt { get; set; }
    public IrasoBusena Status { get; set; } = IrasoBusena.Priimtas;
}
