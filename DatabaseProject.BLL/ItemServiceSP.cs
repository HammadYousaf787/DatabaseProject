using DatabaseProject.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;

namespace DatabaseProject.BLL
{
    public class ItemServiceSP : IItemService
    {
        private readonly string _connectionString;
        
        public ItemServiceSP(string connectionString)
        {
            _connectionString = connectionString;
        }

        public IEnumerable<Item> GetTopRecentItemsByCategoryId(int categoryId, int count)
        {
            var items = new List<Item>();
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                
                var command = new SqlCommand(
                    @"SELECT TOP(@count) * FROM Items 
                    WHERE CategoryID = @catId AND Status = 1
                    ORDER BY DatePosted DESC", 
                    connection);
                
                command.Parameters.AddWithValue("@count", count);
                command.Parameters.AddWithValue("@catId", categoryId);

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(MapItemFromReader(reader)); 
                    }
                }
            }
            return items;
        }
        
        public Item GetItemById(long itemId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand("SELECT * FROM Items WHERE ItemID = @itemId", connection);
                command.Parameters.AddWithValue("@itemId", itemId);
                
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapItemFromReader(reader);
                    }
                }
            }
            return null;
        }
        
        public Item CreateItem(Item item)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    @"INSERT INTO Items (CategoryID, StoreID, Name, Description, Price, 
                                         PostedByUserID, DatePosted, Status, StockAmount, PurchasesCount) 
                      VALUES (@categoryId, @storeId, @name, @description, @price, 
                              @postedByUserId, @datePosted, @status, @stockAmount, @purchasesCount);
                      SELECT SCOPE_IDENTITY();",
                    connection);
                
                command.Parameters.AddWithValue("@categoryId", item.CategoryID);
                command.Parameters.AddWithValue("@storeId", item.StoreID);
                command.Parameters.AddWithValue("@name", item.Name);
                command.Parameters.AddWithValue("@description", (object)item.Description ?? DBNull.Value);
                command.Parameters.AddWithValue("@price", item.Price);
                command.Parameters.AddWithValue("@postedByUserId", item.PostedByUserID);
                command.Parameters.AddWithValue("@datePosted", DateTime.UtcNow);
                command.Parameters.AddWithValue("@status", item.Status);
                command.Parameters.AddWithValue("@stockAmount", item.StockAmount);
                command.Parameters.AddWithValue("@purchasesCount", item.PurchasesCount);
                
                var newId = Convert.ToInt64(command.ExecuteScalar());
                return GetItemById(newId);
            }
        }

        public Item UploadItem(long userId, string itemName, string description, decimal price, 
                               int stockAmount, int categoryId, long storeId)
        {
            
            if (price < 0)
                throw new ArgumentException("Price cannot be negative.");
            
            if (stockAmount < 0)
                throw new ArgumentException("Stock amount cannot be negative.");
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    @"INSERT INTO Items (CategoryID, StoreID, Name, Description, Price, 
                                         PostedByUserID, DatePosted, Status, StockAmount, PurchasesCount) 
                      VALUES (@categoryId, @storeId, @name, @description, @price, 
                              @postedByUserId, @datePosted, @status, @stockAmount, @purchasesCount);
                      SELECT SCOPE_IDENTITY();",
                    connection);
                
                command.Parameters.AddWithValue("@categoryId", categoryId);
                command.Parameters.AddWithValue("@storeId", storeId);
                command.Parameters.AddWithValue("@name", itemName);
                command.Parameters.AddWithValue("@description", (object)description ?? DBNull.Value);
                command.Parameters.AddWithValue("@price", price);
                command.Parameters.AddWithValue("@postedByUserId", userId);
                command.Parameters.AddWithValue("@datePosted", DateTime.UtcNow);
                command.Parameters.AddWithValue("@status", 1);
                command.Parameters.AddWithValue("@stockAmount", stockAmount);
                command.Parameters.AddWithValue("@purchasesCount", 0);
                
                var newId = Convert.ToInt64(command.ExecuteScalar());
                return GetItemById(newId);
            }
        }
        
        public bool UpdateItem(long itemId, Item updatedItem)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    @"UPDATE Items SET 
                        Name = @name,
                        Description = @description,
                        Price = @price,
                        StockAmount = @stockAmount,
                        CategoryID = @categoryId
                      WHERE ItemID = @itemId",
                    connection);
                
                command.Parameters.AddWithValue("@itemId", itemId);
                command.Parameters.AddWithValue("@name", updatedItem.Name);
                command.Parameters.AddWithValue("@description", (object)updatedItem.Description ?? DBNull.Value);
                command.Parameters.AddWithValue("@price", updatedItem.Price);
                command.Parameters.AddWithValue("@stockAmount", updatedItem.StockAmount);
                command.Parameters.AddWithValue("@categoryId", updatedItem.CategoryID);
                
                return command.ExecuteNonQuery() > 0;
            }
        }
        
        public bool DeleteItem(long itemId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "UPDATE Items SET Status = 0 WHERE ItemID = @itemId",
                    connection);
                
                command.Parameters.AddWithValue("@itemId", itemId);
                return command.ExecuteNonQuery() > 0;
            }
        }
        
        public bool UpdateStock(long itemId, int newStockAmount)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "UPDATE Items SET StockAmount = @stockAmount WHERE ItemID = @itemId",
                    connection);
                
                command.Parameters.AddWithValue("@itemId", itemId);
                command.Parameters.AddWithValue("@stockAmount", newStockAmount);
                
                return command.ExecuteNonQuery() > 0;
            }
        }
        
        public IEnumerable<Item> GetItemsByStore(long storeId)
        {
            var items = new List<Item>();
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "SELECT * FROM Items WHERE StoreID = @storeId AND Status = 1 ORDER BY DatePosted DESC",
                    connection);
                command.Parameters.AddWithValue("@storeId", storeId);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(MapItemFromReader(reader));
                    }
                }
            }
            return items;
        }
        
        public IEnumerable<Item> GetItemsByCategory(int categoryId)
        {
            var items = new List<Item>();
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "SELECT * FROM Items WHERE CategoryID = @categoryId AND Status = 1 ORDER BY DatePosted DESC",
                    connection);
                command.Parameters.AddWithValue("@categoryId", categoryId);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(MapItemFromReader(reader));
                    }
                }
            }
            return items;
        }
        
        public IEnumerable<Item> GetLatestItems(int count)
        {
            var items = new List<Item>();
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "SELECT TOP(@count) * FROM Items WHERE Status = 1 ORDER BY DatePosted DESC",
                    connection);
                command.Parameters.AddWithValue("@count", count);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(MapItemFromReader(reader));
                    }
                }
            }
            return items;
        }
        
        public IEnumerable<Item> SearchItems(string keyword)
        {
            var items = new List<Item>();
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    @"SELECT TOP(50) * FROM Items 
                      WHERE Status = 1 AND 
                            (Name LIKE @keyword OR Description LIKE @keyword)
                      ORDER BY DatePosted DESC",
                    connection);
                command.Parameters.AddWithValue("@keyword", $"%{keyword}%");
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(MapItemFromReader(reader));
                    }
                }
            }
            return items;
        }
        
        public IEnumerable<Item> GetItemsByPriceRange(decimal minPrice, decimal maxPrice)
        {
            var items = new List<Item>();
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    @"SELECT * FROM Items 
                      WHERE Status = 1 AND Price BETWEEN @minPrice AND @maxPrice
                      ORDER BY Price",
                    connection);
                command.Parameters.AddWithValue("@minPrice", minPrice);
                command.Parameters.AddWithValue("@maxPrice", maxPrice);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(MapItemFromReader(reader));
                    }
                }
            }
            return items;
        }
        
        public int GetTotalItemsCount()
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand("SELECT COUNT(*) FROM Items WHERE Status = 1", connection);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }
        
        public int GetItemsCountByStore(long storeId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "SELECT COUNT(*) FROM Items WHERE StoreID = @storeId AND Status = 1",
                    connection);
                command.Parameters.AddWithValue("@storeId", storeId);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }
        
        public ItemStatistics GetItemStatistics(long itemId)
        {
            var item = GetItemById(itemId);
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
            var categories = new List<Category>();
            
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand("SELECT * FROM Categories ORDER BY Name", connection);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        categories.Add(new Category
                        {
                            CategoryID = Convert.ToInt32(reader["CategoryID"]),
                            Name = reader["Name"].ToString()
                        });
                    }
                }
            }
            return categories;
        }
        
        public Category GetCategoryById(int categoryId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand("SELECT * FROM Categories WHERE CategoryID = @categoryId", connection);
                command.Parameters.AddWithValue("@categoryId", categoryId);
                
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new Category
                        {
                            CategoryID = Convert.ToInt32(reader["CategoryID"]),
                            Name = reader["Name"].ToString()
                        };
                    }
                }
            }
            return null;
        }
        
        public Category GetCategoryByName(string name)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand("SELECT * FROM Categories WHERE Name = @name", connection);
                command.Parameters.AddWithValue("@name", name);
                
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new Category
                        {
                            CategoryID = Convert.ToInt32(reader["CategoryID"]),
                            Name = reader["Name"].ToString()
                        };
                    }
                }
            }
            return null;
        }
        
        private Item MapItemFromReader(SqlDataReader reader)
        {
            return new Item
            {
                ItemID = Convert.ToInt64(reader["ItemID"]),
                CategoryID = Convert.ToInt32(reader["CategoryID"]),
                StoreID = Convert.ToInt64(reader["StoreID"]),
                Name = reader["Name"].ToString(),
                Description = reader["Description"]?.ToString(),
                Price = Convert.ToDecimal(reader["Price"]),
                PostedByUserID = Convert.ToInt64(reader["PostedByUserID"]),
                DatePosted = Convert.ToDateTime(reader["DatePosted"]),
                Status = Convert.ToByte(reader["Status"]),
                StockAmount = Convert.ToInt32(reader["StockAmount"]),
                PurchasesCount = Convert.ToInt32(reader["PurchasesCount"])
            };
        }
    }
}