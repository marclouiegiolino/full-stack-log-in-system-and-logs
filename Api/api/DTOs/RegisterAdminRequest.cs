using System.ComponentModel.DataAnnotations;

namespace GunsApi.DTOs
{
    public class RegisterAdminRequest
    {
        [Required]
        [StringLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [MinLength(6), MaxLength(100)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public int UserRoleId { get; set; }
    }
}