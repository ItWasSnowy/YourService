namespace YourService.Models
{
    public class WorkEntry
    {
        public int Id { get; set; }
        public int RepairOrderId { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public RepairOrder RepairOrder { get; set; } = null!;
    }
}
