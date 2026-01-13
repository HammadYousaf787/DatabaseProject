using DatabaseProject.Models;
using DatabaseProject.DAL;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DatabaseProject.BLL
{
    public class ItemServiceLINQ : IItemService
    {
        private readonly AppDbContext _context;
        
        public ItemServiceLINQ(AppDbContext context)
        {
            _context = context;
        }

        public IEnumerable<Item> GetTopRecentItemsByCategoryId(int categoryId, int count)
        {
            
            return _context.Items
                .Where(i => i.CategoryID == categoryId && i.Status == 1) 
                .OrderByDescending(i => i.DatePosted) 
                .Take(count)
                .ToList();
        }
        
        public Item GetItemById(long itemId)
        {
            return _context.Items.Find(itemId);
        }
        
        public Item CreateItem(Item item)
        {
            item.DatePosted = DateTime.UtcNow;
            item.Status = 1; 
            
            _context.Items.Add(item);
            _context.SaveChanges();
            
            return item;
        }
        
        public bool UpdateItem(long itemId, Item updatedItem)
        {
            var item = _context.Items.Find(itemId);
            if (item == null)
                return false;
            
            item.Name = updatedItem.Name;
            item.Description = updatedItem.Description;
            item.Price = updatedItem.Price;
            item.StockAmount = updatedItem.StockAmount;
            item.CategoryID = updatedItem.CategoryID;
            
            _context.SaveChanges();
            return true;
        }
        
        public bool DeleteItem(long itemId)
        {
            var item = _context.Items.Find(itemId);
            if (item == null)
                return false;
            
            item.Status = 0;
            _context.SaveChanges();
            
            return true;
        }
        
        public bool UpdateStock(long itemId, int newStockAmount)
        {
            var item = _context.Items.Find(itemId);
            if (item == null)
                return false;
            
            item.StockAmount = newStockAmount;
            _context.SaveChanges();
            
            return true;
        }

        public Item UploadItem(long userId, string itemName, string description, decimal price, 
                       int stockAmount, int categoryId, long storeId)
        {
            if (price < 0)
                throw new ArgumentException("Price cannot be negative.");
            
            if (stockAmount < 0)
                throw new ArgumentException("Stock amount cannot be negative.");
            
            var newItem = new Item
            {
                Name = itemName,
                Description = description,
                Price = price,
                StockAmount = stockAmount,
                CategoryID = categoryId,
                StoreID = storeId,
                PostedByUserID = userId,
                DatePosted = DateTime.UtcNow,
                Status = 1, // Active
                PurchasesCount = 0
            };
            
            _context.Items.Add(newItem);
            _context.SaveChanges();
            
            return newItem;
        }
        
        public IEnumerable<Item> GetItemsByStore(long storeId)
        {
            return _context.Items
                .Where(i => i.StoreID == storeId && i.Status == 1)
                .OrderByDescending(i => i.DatePosted)
                .ToList();
        }
        
        public IEnumerable<Item> GetItemsByCategory(int categoryId)
        {
            return _context.Items
                .Where(i => i.CategoryID == categoryId && i.Status == 1)
                .OrderByDescending(i => i.DatePosted)
                .ToList();
        }
        
        public IEnumerable<Item> GetLatestItems(int count)
        {
            return _context.Items
                .Where(i => i.Status == 1)
                .OrderByDescending(i => i.DatePosted)
                .Take(count)
                .ToList();
        }
        
        public IEnumerable<Item> SearchItems(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return GetLatestItems(20);
                
            return _context.Items
                .Where(i => i.Status == 1 && 
                           (i.Name.Contains(keyword) || 
                            i.Description.Contains(keyword)))
                .OrderByDescending(i => i.DatePosted)
                .Take(50)
                .ToList();
        }
        
        public IEnumerable<Item> GetItemsByPriceRange(decimal minPrice, decimal maxPrice)
        {
            return _context.Items
                .Where(i => i.Status == 1 && 
                           i.Price >= minPrice && 
                           i.Price <= maxPrice)
                .OrderBy(i => i.Price)
                .ToList();
        }
        
        public int GetTotalItemsCount()
        {
            return _context.Items.Count(i => i.Status == 1);
        }
        
        public int GetItemsCountByStore(long storeId)
        {
            return _context.Items.Count(i => i.StoreID == storeId && i.Status == 1);
        }
        
        public ItemStatistics GetItemStatistics(long itemId)
        {
            var item = _context.Items.Find(itemId);
            if (item == null)
                return null;
            
            return new ItemStatistics
            {
                ItemID = item.ItemID,
                ItemName = item.Name,
                TotalPurchases = item.PurchasesCount,
                CurrentStock = item.StockAmount,
                DatePosted = item.DatePosted
            };
        }
        
        public IEnumerable<Category> GetAllCategories()
        {
            return _context.Categories
                .OrderBy(c => c.Name)
                .ToList();
        }
        
        public Category GetCategoryById(int categoryId)
        {
            return _context.Categories.Find(categoryId);
        }
        
        public Category GetCategoryByName(string name)
        {
            return _context.Categories
                .FirstOrDefault(c => c.Name == name);
        }
    }
}