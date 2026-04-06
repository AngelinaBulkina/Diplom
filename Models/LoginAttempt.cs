using System.ComponentModel.DataAnnotations;

namespace PetShop.Models
{
    public class LoginAttempt
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        public int FailedAttempts { get; set; }

        public DateTime? LockoutEnd { get; set; }

        public DateTime LastAttemptDate { get; set; }
    }
}