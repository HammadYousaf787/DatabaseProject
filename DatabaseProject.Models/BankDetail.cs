using System.ComponentModel.DataAnnotations;

namespace DatabaseProject.Models
{
    public class BankDetail
    {
        [Key]
        public long BankDetailID { get; set; }
        
        public long UserID { get; set; }
        
        [Required]
        [StringLength(200)]
        public string BankName { get; set; }
        
        [Required]
        [StringLength(64)]
        public string AccountNumber { get; set; }
        
        public bool IsPrimary { get; set; } = false;
        
        // Navigation property
        public virtual User User { get; set; }
    }
}