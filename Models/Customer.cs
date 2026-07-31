using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CRMProject.Models
{
    [Index(nameof(State))]
    [Index(nameof(PassedBy))]
    [Index(nameof(ZipCode))]
    [Index(nameof(Level))]
    [Index(nameof(LastViewedAt))]
    [Index(nameof(TrVisit))]
    [Index(nameof(CellPhone))]
    [Index(nameof(HomePhone))]
    public class Customer
    {
        [Key]
        public int Id { get; set; } // Otomatik artan ID (1,2,3... 101, 102...)

        public string? Company { get; set; } // Görseldeki CO. alanı
        [Required(ErrorMessage = "First Name is required.")]
        public string FirstName { get; set; }
        
        [Required(ErrorMessage = "Last Name is required.")]
        public string LastName { get; set; }
        
        public string? Level { get; set; } = "Normal"; // Örn: SOLD
        public string? Type { get; set; } // Örn: CUSTOMER
        
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? ZipCode { get; set; }
        
        public string? HomePhone { get; set; }
        public string? CellPhone { get; set; }
        public string? Phone2 { get; set; }
        public string? Phone3 { get; set; }
        public string? Phone4 { get; set; }
        
        public string? Directory { get; set; } // Örn: ZEUGMA-2
        public string? PassedBy { get; set; } // Örn: HASAN UYGUN VEYA PASSED BY CUSTOMER
        
        // Google Maps entegrasyonu için eklenen alanlar
        public double? Latitude { get; set; } // Harita Enlem
        public double? Longitude { get; set; } // Harita Boylam
        public string? MapUrl { get; set; } // İsteğe bağlı direkt harita linki
        
        public string? Purchase { get; set; } = "NONE";
        
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? TrVisit { get; set; }

        public bool IsSnoozed { get; set; } = false;
        
        public DateTime? LastViewedAt { get; set; }

        // Diğer tablolarla 1'e Çok (1-N) İlişkiler
        public ICollection<CustomerNote>? Notes { get; set; }
        public ICollection<Reminder>? Reminders { get; set; }
        public ICollection<Termin>? Termins { get; set; }
    }
}
