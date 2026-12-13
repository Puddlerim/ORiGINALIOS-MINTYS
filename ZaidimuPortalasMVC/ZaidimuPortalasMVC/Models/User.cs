namespace ZaidimuPortalasMVC.Models;

public class User : Microsoft.AspNetCore.Identity.IdentityUser
{
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    public string FirstName { get; set; } = string.Empty;
    public DateTime? LastLoginAt { get; set; }
    public string? Description { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsPublic { get; set; } = true;
}
