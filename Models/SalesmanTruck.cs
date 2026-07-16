using System.ComponentModel.DataAnnotations;

namespace CRMProject.Models
{
    public class SalesmanTruck
    {
        [Key]
        public int Id { get; set; }
        
        [Required(ErrorMessage = "İsim alanı zorunludur.")]
        public string FirstName { get; set; }
        
        [Required(ErrorMessage = "Soyisim alanı zorunludur.")]
        public string LastName { get; set; }
    }
}
