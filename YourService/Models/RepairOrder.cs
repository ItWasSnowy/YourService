namespace YourService.Models
{
    public class RepairOrder
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public int? MasterId { get; set; }

        public string DeviceModel { get; set; } = string.Empty;
        public string DeviceSerial { get; set; } = string.Empty;
        public string ProblemDescription { get; set; } = string.Empty;

        public RepairStatus Status { get; set; } = RepairStatus.New;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public Client Client { get; set; } = null!;
        public Master? Master { get; set; }
        public ICollection<WorkEntry> WorkEntries { get; set; } = new List<WorkEntry>();
    }
}
