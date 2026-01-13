using System;
using System.ComponentModel.DataAnnotations;

namespace DatabaseProject.Models
{
    public class Item
    {
        public long ItemID { get; set; }
        public int CategoryID { get; set; }
        public long StoreID { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public long PostedByUserID { get; set; }
        public DateTime DatePosted { get; set; }
        public byte Status { get; set; }
        public int StockAmount { get; set; }
        public int PurchasesCount { get; set; }
    }
}