using System;
using System.ComponentModel.DataAnnotations;


namespace DatabaseProject.Models
{
    public class StoreStatistics
    {
        public long StoreID { get; set; }
        public string StoreName { get; set; }
        public long OwnerUserID { get; set; }
        public string OwnerName { get; set; }
        public int TotalItems { get; set; }
        public int AvailableItems { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public DateTime DateCreated { get; set; }
        
        public decimal AverageItemPrice { get; set; }
        public int TotalCustomers { get; set; }
    }
}