using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CRMProject.Models
{
    [Index(nameof(CustomerId))]
    public class CustomerNote
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string NoteText { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.Now; // Notun yazıldığı zaman
        public DateTime? UpdatedAt { get; set; } // Not düzenlendiğinde güncellenecek zaman

        // Hangi müşteriye ait?
        public int CustomerId { get; set; }
        public Customer Customer { get; set; }

        // Hangi kullanıcı (Worker/Admin) yazdı?
        public string AppUserId { get; set; }
        public AppUser AppUser { get; set; }
    }
}
