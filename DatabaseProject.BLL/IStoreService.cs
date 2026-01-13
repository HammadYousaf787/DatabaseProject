using DatabaseProject.Models;
using System.Collections.Generic;

namespace DatabaseProject.BLL
{
    public interface IStoreService
    {
        // Basic store operations
        string GetUserDisplayName(long userId);

        long CreateOrder(long customerId, long sellerId, long storeId, List<OrderItemDto> items, string paymentMethod);

        Store GetStoreById(long storeId);
        Store CreateStore(string name, long ownerUserId);
        bool UpdateStore(long storeId, string name);
        bool DeleteStore(long storeId);
        
        // Query operations
        IEnumerable<StoreStatistics> GetTopStores(int count);
        IEnumerable<Store> GetStoresByOwner(long ownerUserId);
        IEnumerable<Store> GetAllStores();
        IEnumerable<Store> SearchStores(string keyword);
        
        // Statistics
        int GetTotalStoresCount();
        StoreStatistics GetStoreStatistics(long storeId);
        
        
    }
}