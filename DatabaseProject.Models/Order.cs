using System;
using System.ComponentModel.DataAnnotations;

namespace DatabaseProject.Models
{
    public class Order
    {
        public long OrderID { get; set; }
        public long CustomerUserID { get; set; }
        public long SellerUserID { get; set; }
        public int NumberOfItems { get; set; }

        public long StoreID { get; set; }
        public decimal TotalPrice { get; set; }
        public string PaymentMethod { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}