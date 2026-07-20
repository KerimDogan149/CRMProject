using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRMProject.Models
{
    public class UserSession
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string AppUserId { get; set; }
        
        [ForeignKey("AppUserId")]
        public AppUser AppUser { get; set; }

        public DateTime SessionStart { get; set; }
        
        public DateTime LastPingTime { get; set; }
        
        [NotMapped]
        public double ActiveMinutes => (LastPingTime - SessionStart).TotalMinutes;
    }
}
