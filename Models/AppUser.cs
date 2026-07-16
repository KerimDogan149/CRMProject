using System;
using System.ComponentModel.DataAnnotations;

namespace CRMProject.Models
{
    public class AppUser
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public string? FirstName { get; set; }
        public string? LastName { get; set; }

        [Required]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }

        public string? Role { get; set; } // "Admin" veya "Worker"
    }
}
