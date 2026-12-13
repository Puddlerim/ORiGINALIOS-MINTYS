
namespace ZaidimuPortalasMVC.Models
{
    public class PersonalGameEntry
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public int GameId { get; set; }

        public DateTime AddedAt { get; set; } = DateTime.Now;
        public GameStatus Status { get; set; } = GameStatus.Zaidziamas;
        public int PlayTime { get; set; }
    }
}
