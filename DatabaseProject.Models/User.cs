    using System;
    using System.ComponentModel.DataAnnotations;

    namespace DatabaseProject.Models
    {
        public class User
        {
            [Key]
            public long UserID { get; set; }
            
            [Required]
            [StringLength(16)]
            public string Role { get; set; }
            
            [Required]
            [StringLength(200)]
            public string FullName { get; set; }
            
            [Required]
            [StringLength(100)]
            public string Username { get; set; }
            
            [Required]
            [EmailAddress]
            [StringLength(255)]
            public string Email { get; set; }
            
            [Required]
            public byte[] PasswordHash { get; set; }
            
            [Required]  
            [StringLength(50)]
            public string CampusID { get; set; }  
            
            public DateTime CreatedAt { get; set; }
        }
    }