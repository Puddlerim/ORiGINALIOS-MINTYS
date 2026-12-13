namespace ZaidimuPortalasMVC.Models
{
    public class Complaint
    {
        public int Id { get; set; }

        public int ReviewId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public int UserId { get; set; }
        public int? AdministratorId { get; set; }
        public string Description { get; set; } = string.Empty;
        public IrasoBusena Status { get; set; } = IrasoBusena.Priimtas;
        public DateTime? DecisionDate { get; set; }
        public string? DecisionComment { get; set; }
    }
}