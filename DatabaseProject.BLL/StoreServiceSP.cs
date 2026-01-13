using DatabaseProject.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;           


namespace DatabaseProject.BLL
{
    public class StoreServiceSP : IStoreService
    {
        private readonly string _connectionString;
        
        public StoreServiceSP(string connectionString)
        {
            _connectionString = connectionString;
        }

        public long CreateOrder(long customerId, long sellerId, long storeId, List<OrderItemDto> items, string paymentMethod)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                var command = new SqlCommand("dbo.sp_CreateOrder", connection)
                {
                    CommandType = CommandType.StoredProcedure
                };

                
                command.Parameters.AddWithValue("@CustomerID", customerId);
                command.Parameters.AddWithValue("@SellerID", sellerId);
                command.Parameters.AddWithValue("@StoreID", storeId);
                command.Parameters.AddWithValue("@PaymentMethod", paymentMethod);


                DataTable orderItemsTable = new DataTable();
                orderItemsTable.Columns.Add("ItemID", typeof(long));
                orderItemsTable.Columns.Add("CategoryID", typeof(int));
                orderItemsTable.Columns.Add("Quantity", typeof(int));
                orderItemsTable.Columns.Add("PriceAtPurchase", typeof(decimal));

                foreach (var item in items)
                {
                    orderItemsTable.Rows.Add(item.ItemID, item.CategoryID, item.Quantity, item.PriceAtPurchase);
                }

                SqlParameter tvpParam = command.Parameters.AddWithValue("@Items", orderItemsTable);
                tvpParam.SqlDbType = SqlDbType.Structured;
                tvpParam.TypeName = "dbo.OrderItems";  

                
                object result = command.ExecuteScalar();
                
                if (result != null && result != DBNull.Value)
                {
                    return Convert.ToInt64(result);
                }
                
                throw new InvalidOperationException("Order creation failed or returned no OrderID.");
            }
        }

        public string GetUserDisplayName(long userId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                

                var command = new SqlCommand(
                    "SELECT dbo.fn_GetUserDisplayName(@userId)", 
                    connection);
                
                command.Parameters.AddWithValue("@userId", userId);
                

                var result = command.ExecuteScalar(); 
                
                return result?.ToString() ?? "User Not Found";
            }
        }
        
        public Store GetStoreById(long storeId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand("SELECT * FROM Stores WHERE StoreID = @storeId", connection);
                command.Parameters.AddWithValue("@storeId", storeId);
                
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapStoreFromReader(reader);
                    }
                }
            }
            return null;
        }
        
        public Store CreateStore(string name, long ownerUserId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    @"INSERT INTO Stores (Name, OwnerUserID, DateCreated) 
                      VALUES (@name, @ownerUserId, @dateCreated);
                      SELECT SCOPE_IDENTITY();",
                    connection);
                
                command.Parameters.AddWithValue("@name", name);
                command.Parameters.AddWithValue("@ownerUserId", ownerUserId);
                command.Parameters.AddWithValue("@dateCreated", DateTime.UtcNow);
                
                var newId = Convert.ToInt64(command.ExecuteScalar());
                
                return GetStoreById(newId);
            }
        }
        
        public bool UpdateStore(long storeId, string name)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "UPDATE Stores SET Name = @name WHERE StoreID = @storeId",
                    connection);
                
                command.Parameters.AddWithValue("@storeId", storeId);
                command.Parameters.AddWithValue("@name", name);
                
                return command.ExecuteNonQuery() > 0;
            }
        }
        
        public bool DeleteStore(long storeId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "DELETE FROM Stores WHERE StoreID = @storeId",
                    connection);
                
                command.Parameters.AddWithValue("@storeId", storeId);
                
                return command.ExecuteNonQuery() > 0;
            }
        }
        

        public IEnumerable<StoreStatistics> GetTopStores(int count)
        {
            var statsList = new List<StoreStatistics>();
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                var command = new SqlCommand(
                    
                    @"SELECT TOP(@count) * FROM dbo.vw_TopSellers 
                    ORDER BY Revenue DESC", 
                    connection);
                
                command.Parameters.AddWithValue("@count", count);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        statsList.Add(new StoreStatistics
                        {

                            StoreID = Convert.ToInt64(reader["StoreID"]),
                            StoreName = reader["StoreName"].ToString(),
                            OwnerUserID = Convert.ToInt64(reader["OwnerUserID"]),
                            OwnerName = reader["OwnerUsername"].ToString(),
                            TotalRevenue = Convert.ToDecimal(reader["Revenue"]),
                            TotalOrders = Convert.ToInt32(reader["OrdersCount"]),
                            
                            
                        });
                    }
                }
            }
            return statsList;
        }
        
        public IEnumerable<Store> GetStoresByOwner(long ownerUserId)
        {
            var stores = new List<Store>();
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "SELECT * FROM Stores WHERE OwnerUserID = @ownerUserId ORDER BY DateCreated DESC",
                    connection);
                command.Parameters.AddWithValue("@ownerUserId", ownerUserId);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        stores.Add(MapStoreFromReader(reader));
                    }
                }
            }
            return stores;
        }
        
        public IEnumerable<Store> GetAllStores()
        {
            var stores = new List<Store>();
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand("SELECT * FROM Stores ORDER BY Name", connection);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        stores.Add(MapStoreFromReader(reader));
                    }
                }
            }
            return stores;
        }
        
        public IEnumerable<Store> SearchStores(string keyword)
        {
            var stores = new List<Store>();
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "SELECT * FROM Stores WHERE Name LIKE @keyword ORDER BY Name",
                    connection);
                command.Parameters.AddWithValue("@keyword", $"%{keyword}%");
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        stores.Add(MapStoreFromReader(reader));
                    }
                }
            }
            return stores;
        }
        
        public int GetTotalStoresCount()
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand("SELECT COUNT(*) FROM Stores", connection);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }
        
        public StoreStatistics GetStoreStatistics(long storeId)
        {

            var store = GetStoreById(storeId);
            if (store == null)
                return null;
            
            return new StoreStatistics
            {
                StoreID = store.StoreID,
                StoreName = store.Name,
                OwnerUserID = store.OwnerUserID,
                DateCreated = store.DateCreated

            };
        }
        
        private Store MapStoreFromReader(SqlDataReader reader)
        {
            return new Store
            {
                StoreID = Convert.ToInt64(reader["StoreID"]),
                Name = reader["Name"].ToString(),
                OwnerUserID = Convert.ToInt64(reader["OwnerUserID"]),
                DateCreated = Convert.ToDateTime(reader["DateCreated"])
            };
        }

        
        
    }
}