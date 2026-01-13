using System;
using System.ComponentModel.DataAnnotations;

namespace DatabaseProject.Models
{
    public class Message
    {
        [Key]
        public long MessageID { get; set; }
        
        public long SenderUserID { get; set; }
        public long ReceiverUserID { get; set; }
        
        [Required]
        public string Content { get; set; }
        
        public DateTime SentAt { get; set; }
        
        // Navigation properties
        public virtual User Sender { get; set; }
        public virtual User Receiver { get; set; }
    }
}