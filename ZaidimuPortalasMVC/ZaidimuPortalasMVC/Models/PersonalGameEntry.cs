
namespace ZaidimuPortalasMVC.Models
{
    public class PersonalGameEntry
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public int GameId { get; set; }

        public DateTime AddedAt { get; set; } = DateTime.Now;
        public string? StatusText {get;set;}
        public GameStatus Status { get; set; } = GameStatus.Zaidziamas;
        public int PlayTime { get; set; }
    }
}
