using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMProject.Models
{
    public class UserActivityLog
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string AppUserId { get; set; }

        [ForeignKey("AppUserId")]
        public AppUser AppUser { get; set; }

        [Required]
        public string ActionType { get; set; } // e.g., "View", "SnoozeToggle", "Create", "Update"

        public string EntityName { get; set; } // e.g., "Customer"

        public string EntityId { get; set; } // ID of the affected entity

        [Required]
        public string Description { get; set; } // Readable description

        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}
