using System;
using System.ComponentModel.DataAnnotations;

namespace CRMProject.Models
{
    public class Termin
    {
        [Key]
        public int Id { get; set; }

        public string? Market { get; set; }
        
        // Harita ve Konum bilgileri
        public bool UseAccountLocation { get; set; } // True = Müşteri Adresi, False = Other Location
        public string? CustomAddress { get; set; } // Other location seçilirse
        public double? Latitude { get; set; } // Harita Enlem
        public double? Longitude { get; set; } // Harita Boylam
        
        [Required]
        public DateTime TerminDate { get; set; }
        
        [Required]
        public TimeSpan TerminTime { get; set; }
        
        public string? Note { get; set; }
        public string? SalesmanTruck { get; set; }
        public string? TerminBy { get; set; } // Örn: BerkanUnal
        
        public string? PhotoPath { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Hangi müşterinin termini?
        public int CustomerId { get; set; }
        public Customer Customer { get; set; }
    }
}
