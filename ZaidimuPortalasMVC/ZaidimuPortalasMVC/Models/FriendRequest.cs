namespace ZaidimuPortalasMVC.Models;

public class FriendRequest
{
    public int Id { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string RecipientId { get; set; } = string.Empty;
    public string? Message { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public DateTime? AnsweredAt { get; set; }
    public IrasoBusena Status { get; set; } = IrasoBusena.Priimtas;
}
