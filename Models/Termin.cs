using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CRMProject.Models
{
    [Index(nameof(CustomerId))]
    public class Termin : IValidatableObject
    {
        [Key]
        public int Id { get; set; }

        // Harita ve Konum bilgileri
        public bool UseAccountLocation { get; set; } = true; // True = Müşteri Adresi, False = Other Location
        
        public string? OtherAddress { get; set; } // Other location seçilirse
        public string? OtherCity { get; set; }
        public string? OtherState { get; set; }
        public string? OtherZipCode { get; set; }
        
        [Required]
        public DateTime TerminDate { get; set; }
        
        [Required]
        public TimeSpan TerminTime { get; set; }
        
        public string? Note { get; set; }
        
        [Display(Name = "Termin Result")]
        public string TerminResult { get; set; } = "Waiting";
        
        // İlişkiler
        public int? SalesmanTruckId { get; set; }
        public SalesmanTruck? SalesmanTruck { get; set; }
        
        public string AppUserId { get; set; } // Oluşturan kişi
        public AppUser AppUser { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }

        // Hangi müşterinin termini?
        public int CustomerId { get; set; }
        public Customer Customer { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // Seçilen tarih ve saati birleştir
            var terminDateTime = TerminDate.Date.Add(TerminTime);
            
            // Şu anki zamandan (5 dakikalık tolerans ile) eski mi kontrol et
            if (terminDateTime < DateTime.Now.AddMinutes(-5))
            {
                yield return new ValidationResult("Visit date and time cannot be in the past.", new[] { nameof(TerminDate), nameof(TerminTime) });
            }
        }
    }
}
