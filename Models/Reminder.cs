using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace CRMProject.Models
{
    [Index(nameof(CustomerId))]
    public class Reminder
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public DateTime CallDate { get; set; } // Sadece tarih (Call Date)
        
        [Required]
        public TimeSpan CallTime { get; set; } // Sadece saat (Call Time)
        
        public string? Note { get; set; }
        public string? Status { get; set; } // Örn: Waiting
        
        public bool IsNotificationEnabled { get; set; } = true; // Varsayılan olarak bildirim açık
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }

        // Hangi müşterinin hatırlatıcısı?
        public int CustomerId { get; set; }
        public Customer Customer { get; set; }

        // Hangi kullanıcı oluşturdu?
        [Required]
        public string AppUserId { get; set; }
        public AppUser AppUser { get; set; }
    }
}
