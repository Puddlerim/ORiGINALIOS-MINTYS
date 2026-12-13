
namespace ZaidimuPortalasMVC.Models
{
    public class PersonalGameEntry
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public int GameId { get; set; }

        public DateTime AddedAt { get; set; } = DateTime.Now;
        public string? StatusText {get;set;}
        public string DisplayStatus => StatusLabel(StatusText);
        public static string StatusLabel(string? status) => status switch { "zaidziamas" => "Žaidžiamas", "pabaigtas" => "Pabaigtas", "pertrauka" => "Pertrauka", "nebezaidziamas" => "Nebežaidžiamas", _ => "-" };
        public GameStatus Status { get; set; } = GameStatus.Zaidziamas;
        public int PlayTime { get; set; }
    }
}
