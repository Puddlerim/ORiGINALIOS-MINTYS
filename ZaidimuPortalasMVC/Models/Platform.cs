namespace ZaidimuPortalasMVC.Models;

public class Platform
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public DateTime? ReleaseDate { get; set; }
}
