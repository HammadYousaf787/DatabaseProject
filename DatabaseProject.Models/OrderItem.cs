using System;
using System.ComponentModel.DataAnnotations;
namespace DatabaseProject.Models
{
    public class OrderItem
    {
        [Key]
        public long OrderItemID { get; set; }
        
        public long OrderID { get; set; }
        public DateTime OrderCreatedAt { get; set; }
        public long ItemID { get; set; }
        public int CategoryID { get; set; }
        
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }
        
        [Range(0, double.MaxValue)]
        public decimal PriceAtPurchase { get; set; }
        
        // Navigation properties
        public virtual Order Order { get; set; }
        public virtual Item Item { get; set; }
    }
}