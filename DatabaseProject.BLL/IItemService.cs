using DatabaseProject.Models;
using System.Collections.Generic;
using System;
using System.ComponentModel.DataAnnotations;
namespace DatabaseProject.BLL
{
    public interface IItemService
    {
        // Basic item operations
        Item GetItemById(long itemId);
        IEnumerable<Item> GetTopRecentItemsByCategoryId(int categoryId, int count);

        Item CreateItem(Item item);
        bool UpdateItem(long itemId, Item item);
        bool DeleteItem(long itemId);
        bool UpdateStock(long itemId, int newStockAmount);
        
        // Query operations
        IEnumerable<Item> GetItemsByStore(long storeId);
        IEnumerable<Item> GetItemsByCategory(int categoryId);
        IEnumerable<Item> GetLatestItems(int count);
        IEnumerable<Item> SearchItems(string keyword);
        IEnumerable<Item> GetItemsByPriceRange(decimal minPrice, decimal maxPrice);
        
        // Statistics
        int GetTotalItemsCount();
        int GetItemsCountByStore(long storeId);
        ItemStatistics GetItemStatistics(long itemId);
        
        Item UploadItem(long userId, string itemName, string description, decimal price, 
                int stockAmount, int categoryId, long storeId);
        // Categories
        IEnumerable<Category> GetAllCategories();
        Category GetCategoryById(int categoryId);
        Category GetCategoryByName(string name);
    }
    
    public class ItemStatistics
    {
        public long ItemID { get; set; }
        public string ItemName { get; set; }
        public int TotalPurchases { get; set; }
        public decimal TotalRevenue { get; set; }
        public int CurrentStock { get; set; }
        public DateTime DatePosted { get; set; }
    }
}