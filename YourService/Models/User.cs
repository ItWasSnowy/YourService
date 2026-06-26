using System.ComponentModel.DataAnnotations;

namespace YourService.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public Role Role { get; set; }

        public Client? Client { get; set; }
        public Master? Master { get; set; }
    }
}
