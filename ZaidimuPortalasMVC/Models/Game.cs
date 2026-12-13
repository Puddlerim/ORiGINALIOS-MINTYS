namespace ZaidimuPortalasMVC.Models
{
    public class Game
    {
        public int Id { get; set; }

        public string Pavadinimas { get; set; } = string.Empty;

        public string Aprasymas { get; set; } = string.Empty;

        public DateTime? IsleidimoData { get; set; }

        public List<string> KurejuPavadinimai { get; set; } = new();
        public string Kurejas { get; set; } = string.Empty;

        public string Leidejas { get; set; } = string.Empty;

        public string AmziausReitingas { get; set; } = string.Empty;

        public string VirselioUrl { get; set; } = string.Empty;

        public List<string> Zanrai { get; set; } = new();

        public List<string> Platformos { get; set; } = new();
        public DateTime? AtnaujinimoData { get; set; }
        public string? OficialiSvetaine { get; set; }
        public int ZaidejuSkaicius { get; set; }
        public int? PublisherId { get; set; }
        public List<Developer> Developers { get; set; } = new();
        public List<Genre> Genres { get; set; } = new();
        public List<Platform> Platforms { get; set; } = new();
    }
}