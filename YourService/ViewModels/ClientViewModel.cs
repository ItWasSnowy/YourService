namespace YourService.ViewModels
{
    public class ClientViewModel
    {
        public int ClientId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public int OrderCount { get; set; }
    }
}
