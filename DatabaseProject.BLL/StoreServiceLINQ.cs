using DatabaseProject.Models;
using DatabaseProject.DAL;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DatabaseProject.BLL
{
    public class StoreServiceLINQ : IStoreService
    {
        private readonly AppDbContext _context;

        public long CreateOrder(long customerId, long sellerId, long storeId, List<OrderItemDto> items, string paymentMethod)
        {

            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    var totalPrice = items.Sum(i => i.Quantity * i.PriceAtPurchase);
                    var numberOfItems = items.Sum(i => i.Quantity);

                    var newOrder = new Order 
                    {
                        CustomerUserID = customerId,
                        SellerUserID = sellerId,
                        StoreID = storeId,
                        TotalPrice = totalPrice,
                        NumberOfItems = numberOfItems,
                        PaymentMethod = paymentMethod,
                        CreatedAt = DateTime.UtcNow 
                    };
                    _context.Orders.Add(newOrder);
                    _context.SaveChanges(); 

                    foreach (var itemDto in items)
                    {
                        var orderItem = new OrderItem 
                        {
                            OrderID = newOrder.OrderID, 
                            OrderCreatedAt = newOrder.CreatedAt,
                            ItemID = itemDto.ItemID,
                            CategoryID = itemDto.CategoryID,
                            Quantity = itemDto.Quantity,
                            PriceAtPurchase = itemDto.PriceAtPurchase
                        };
                        _context.OrderItems.Add(orderItem);

                    }
                    _context.SaveChanges();  
                    
                    transaction.Commit();
                    return newOrder.OrderID;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    throw new Exception($"LINQ Order Creation Failed (Rolled Back). Details: {ex.Message}", ex);
                }
            }
        }
        
        public StoreServiceLINQ(AppDbContext context)
        {
            _context = context;
        }

        public string GetUserDisplayName(long userId)
        {

            var displayName = _context.Users
                .Where(u => u.UserID == userId)

                .Select(u => u.Username + " (" + u.FullName + ")")
                .FirstOrDefault();

            return displayName ?? "User Not Found";
        }
        
        public Store GetStoreById(long storeId)
        {
            return _context.Stores.Find(storeId);
        }
        
        public Store CreateStore(string name, long ownerUserId)
        {
            var store = new Store
            {
                Name = name,
                OwnerUserID = ownerUserId,
                DateCreated = DateTime.UtcNow
            };
            
            _context.Stores.Add(store);
            _context.SaveChanges();
            
            return store;
        }
        
        public bool UpdateStore(long storeId, string name)
        {
            var store = _context.Stores.Find(storeId);
            if (store == null)
                return false;
            
            store.Name = name;
            _context.SaveChanges();
            
            return true;
        }
        
        public bool DeleteStore(long storeId)
        {
            var store = _context.Stores.Find(storeId);
            if (store == null)
                return false;
            
            _context.Stores.Remove(store);
            _context.SaveChanges();
            
            return true;
        }
        
       public IEnumerable<StoreStatistics> GetTopStores(int count)
        {

            var topSellerAggregates = _context.Orders
                .GroupBy(o => o.StoreID) 
                .Select(g => new
                {
                    StoreID = g.Key, 
                    Revenue = g.Sum(o => o.TotalPrice),
                    OrdersCount = g.Count()
                })
                .OrderByDescending(x => x.Revenue)
                .Take(count)
                .ToList(); 
                

            var finalStatsList = new List<StoreStatistics>();
            
            foreach (var data in topSellerAggregates)
            {
                
                var store = _context.Stores.FirstOrDefault(s => s.StoreID == data.StoreID);

                if (store == null) continue; 
                
                var user = _context.Users.FirstOrDefault(u => u.UserID == store.OwnerUserID);

                if (user == null) continue;
                
                
                long storeId = store.StoreID;
                string storeName = store.Name;
                DateTime dateCreated = store.DateCreated;

                int totalItems = _context.Items.Count(i => i.StoreID == storeId && i.Status == 1);
                int availableItems = _context.Items.Count(i => i.StoreID == storeId && i.StockAmount > 0 && i.Status == 1);

                finalStatsList.Add(new StoreStatistics
                {
                    StoreID = storeId,
                    StoreName = storeName,
                    OwnerUserID = user.UserID, 
                    OwnerName = user.Username, 
                    TotalRevenue = data.Revenue,
                    TotalOrders = data.OrdersCount,
                    DateCreated = dateCreated,
                    TotalItems = totalItems,
                    AvailableItems = availableItems,
                    AverageItemPrice = 0m
                });
            }

            return finalStatsList;
        }
        public IEnumerable<Store> GetStoresByOwner(long ownerUserId)
        {
            return _context.Stores
                .Where(s => s.OwnerUserID == ownerUserId)
                .OrderByDescending(s => s.DateCreated)
                .ToList();
        }
        
        public IEnumerable<Store> GetAllStores()
        {
            return _context.Stores
                .OrderBy(s => s.Name)
                .ToList();
        }
        
        public IEnumerable<Store> SearchStores(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return GetAllStores();
                
            return _context.Stores
                .Where(s => s.Name.Contains(keyword))
                .OrderBy(s => s.Name)
                .ToList();
        }
        
        public int GetTotalStoresCount()
        {
            return _context.Stores.Count();
        }
        
        public StoreStatistics GetStoreStatistics(long storeId)
        {
            var store = _context.Stores.Find(storeId);
            if (store == null)
                return null;
            
            
            var items = _context.Items.Where(i => i.StoreID == storeId);
            var totalItems = items.Count();
            var availableItems = items.Count(i => i.Status == 1 && i.StockAmount > 0);
            var averagePrice = items.Any() ? items.Average(i => i.Price) : 0;
            
            var totalOrders = 0; 
            var totalRevenue = 0m; 
            
            return new StoreStatistics
            {
                StoreID = store.StoreID,
                StoreName = store.Name,
                OwnerUserID = store.OwnerUserID,
                TotalItems = totalItems,
                AvailableItems = availableItems,
                TotalOrders = totalOrders,
                TotalRevenue = totalRevenue,
                AverageItemPrice = averagePrice,
                DateCreated = store.DateCreated
            };
        }
    }
}