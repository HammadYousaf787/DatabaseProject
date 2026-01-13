namespace DatabaseProject.Models
{
    public class OrderItemDto
    {
        public long ItemID { get; set; }
        public int CategoryID { get; set; }
        public int Quantity { get; set; }
        public decimal PriceAtPurchase { get; set; }
    }
}