using System;
using System.ComponentModel.DataAnnotations;
namespace DatabaseProject.Models
{
    public class ItemStatistics
    {
        public long ItemID { get; set; }
        public string ItemName { get; set; }
        public int TotalPurchases { get; set; }
        public decimal TotalRevenue { get; set; }
        public int CurrentStock { get; set; }
        public DateTime DatePosted { get; set; }
        public decimal AverageRating { get; set; } // For future use
    }
}