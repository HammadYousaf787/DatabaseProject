using System.ComponentModel.DataAnnotations;

namespace DatabaseProject.Models
{
    public class Category
    {
        [Key]
        public int CategoryID { get; set; }
        
        [Required]
        [StringLength(150)]
        public string Name { get; set; }
    }
}