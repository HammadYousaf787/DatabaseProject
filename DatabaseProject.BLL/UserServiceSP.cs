using DatabaseProject.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Data; 
using System.Linq; 

namespace DatabaseProject.BLL
{
    public class UserServiceSP : IUserService
    {
        private readonly string _connectionString;
        
        
        private Dictionary<string, int> _marketplaceStatsCache = new Dictionary<string, int>();

        public UserServiceSP(string connectionString)
        {
            _connectionString = connectionString;
        }


        private void LoadMarketplaceStats()
        {
            if (_marketplaceStatsCache.Any())
            {
                return;
            }

            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                
                var command = new SqlCommand("dbo.sp_GetMarketplaceSummary", connection)
                {
                    CommandType = CommandType.StoredProcedure
                };
                
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        
                        _marketplaceStatsCache["TotalUsers"] = reader.GetInt32(reader.GetOrdinal("TotalUsers"));
                        _marketplaceStatsCache["TotalStores"] = reader.GetInt32(reader.GetOrdinal("TotalStores"));
                        _marketplaceStatsCache["TotalItems"] = reader.GetInt32(reader.GetOrdinal("TotalItems"));
                        _marketplaceStatsCache["TotalOrders"] = reader.GetInt32(reader.GetOrdinal("TotalOrders"));
                        
                        
                        _marketplaceStatsCache["TotalRevenue"] = Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("TotalRevenue")));
                        
                        
                        _marketplaceStatsCache["TotalCategories"] = 0;
                        _marketplaceStatsCache["TotalMessages"] = 0;
                        _marketplaceStatsCache["TotalBankDetails"] = 0;
                    }
                }
            }
        }
        
        
        public int GetTotalUsersCount()
        {
            LoadMarketplaceStats();
            if (_marketplaceStatsCache.TryGetValue("TotalUsers", out int count))
            {
                return count;
            }
            return 0;
        }
        
        public int GetTotalStoresCount()
        {
            LoadMarketplaceStats();
            if (_marketplaceStatsCache.TryGetValue("TotalStores", out int count))
            {
                return count;
            }
            return 0;
        }
        
        public int GetTotalItemsCount()
        {
            LoadMarketplaceStats();
            if (_marketplaceStatsCache.TryGetValue("TotalItems", out int count))
            {
                return count;
            }
            return 0;
        }
        
        public int GetTotalOrdersCount()
        {
            LoadMarketplaceStats();
            if (_marketplaceStatsCache.TryGetValue("TotalOrders", out int count))
            {
                return count;
            }
            return 0;
        }
        
        public int GetTotalCategoriesCount()
        {
            LoadMarketplaceStats();
            if (_marketplaceStatsCache.TryGetValue("TotalCategories", out int count))
            {
                return count;
            }
            return 0;
        }
        
        public int GetTotalMessagesCount()
        {
            LoadMarketplaceStats();
            if (_marketplaceStatsCache.TryGetValue("TotalMessages", out int count))
            {
                return count;
            }
            return 0;
        }
        
        public int GetTotalBankDetailsCount()
        {
            LoadMarketplaceStats();
            if (_marketplaceStatsCache.TryGetValue("TotalBankDetails", out int count))
            {
                return count;
            }
            return 0;
        }




        public User Authenticate(string campusId, string password)
        {

             if (string.IsNullOrEmpty(campusId) || string.IsNullOrEmpty(password))
                 return null;
             
             var inputPasswordHash = HashPassword(password);
             
             using (var connection = new SqlConnection(_connectionString))
             {
                 connection.Open();
                 var command = new SqlCommand("SELECT * FROM Users WHERE CampusID = @campusId", connection);
                 command.Parameters.AddWithValue("@campusId", campusId);
                 
                 using (var reader = command.ExecuteReader())
                 {
                     if (reader.Read())
                     {
                         var storedHash = (byte[])reader["PasswordHash"];
                         
                         if (!VerifyPasswordHash(inputPasswordHash, storedHash))
                             return null;
                         
                         return MapUserFromReader(reader);
                     }
                 }
             }
             return null;
        }
        
        public User CreateUser(string campusId, string username, string password, string email, string fullName, string role)
        {

             if (role != "Student" && role != "Teacher" && role != "Admin")
                 throw new ArgumentException("Role must be Student, Teacher, or Admin");
             
             var passwordHash = HashPassword(password);
             
             using (var connection = new SqlConnection(_connectionString))
             {
                 connection.Open();
                 var command = new SqlCommand(
                     @"INSERT INTO Users (Role, FullName, Username, Email, PasswordHash, CampusID, CreatedAt) 
                       VALUES (@role, @fullName, @username, @email, @passwordHash, @campusId, @createdAt);
                       SELECT SCOPE_IDENTITY();",
                     connection);
                 
                 command.Parameters.AddWithValue("@role", role);
                 command.Parameters.AddWithValue("@fullName", fullName);
                 command.Parameters.AddWithValue("@username", username);
                 command.Parameters.AddWithValue("@email", email);
                 command.Parameters.AddWithValue("@passwordHash", passwordHash);
                 command.Parameters.AddWithValue("@campusId", campusId);
                 command.Parameters.AddWithValue("@createdAt", DateTime.UtcNow);
                 
                 var newId = Convert.ToInt64(command.ExecuteScalar());
                 
                 return GetUserById((int)newId);
             }
        }
        
        public User GetUserById(int id)
        {

             using (var connection = new SqlConnection(_connectionString))
             {
                 connection.Open();
                 var command = new SqlCommand("SELECT * FROM Users WHERE UserID = @id", connection);
                 command.Parameters.AddWithValue("@id", id);
                 
                 using (var reader = command.ExecuteReader())
                 {
                     if (reader.Read())
                     {
                         return MapUserFromReader(reader);
                     }
                 }
             }
             return null;
        }
        
        public User GetUserByCampusId(string campusId)
        {

             using (var connection = new SqlConnection(_connectionString))
             {
                 connection.Open();
                 var command = new SqlCommand("SELECT * FROM Users WHERE CampusID = @campusId", connection);
                 command.Parameters.AddWithValue("@campusId", campusId);
                 
                 using (var reader = command.ExecuteReader())
                 {
                     if (reader.Read())
                     {
                         return MapUserFromReader(reader);
                     }
                 }
             }
             return null;
        }
        
        public User GetUserByUsername(string username)
        {

             using (var connection = new SqlConnection(_connectionString))
             {
                 connection.Open();
                 var command = new SqlCommand("SELECT * FROM Users WHERE Username = @username", connection);
                 command.Parameters.AddWithValue("@username", username);
                 
                 using (var reader = command.ExecuteReader())
                 {
                     if (reader.Read())
                     {
                         return MapUserFromReader(reader);
                     }
                 }
             }
             return null;
        }
        
        public IEnumerable<User> GetAllUsers()
        {

             var users = new List<User>();
             
             using (var connection = new SqlConnection(_connectionString))
             {
                 connection.Open();
                 var command = new SqlCommand("SELECT * FROM Users ORDER BY UserID", connection);
                 
                 using (var reader = command.ExecuteReader())
                 {
                     while (reader.Read())
                     {
                         users.Add(MapUserFromReader(reader));
                     }
                 }
             }
             return users;
        }
        
        public IEnumerable<User> GetLatestUsers(int count)
        {

             var users = new List<User>();
             
             using (var connection = new SqlConnection(_connectionString))
             {
                 connection.Open();
                 var command = new SqlCommand("SELECT TOP(@count) * FROM Users ORDER BY UserID DESC", connection);
                 command.Parameters.AddWithValue("@count", count);
                 
                 using (var reader = command.ExecuteReader())
                 {
                     while (reader.Read())
                     {
                         users.Add(MapUserFromReader(reader));
                     }
                 }
             }
             return users;
        }
        
        public bool CampusIdExists(string campusId)
        {

             using (var connection = new SqlConnection(_connectionString))
             {
                 connection.Open();
                 var command = new SqlCommand("SELECT COUNT(*) FROM Users WHERE CampusID = @campusId", connection);
                 command.Parameters.AddWithValue("@campusId", campusId);
                 
                 var count = (int)command.ExecuteScalar();
                 return count > 0;
             }
        }
        
        public bool UserExists(string username)
        {

             using (var connection = new SqlConnection(_connectionString))
             {
                 connection.Open();
                 var command = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Username = @username", connection);
                 command.Parameters.AddWithValue("@username", username);
                 
                 var count = (int)command.ExecuteScalar();
                 return count > 0;
             }
        }
        
        public bool EmailExists(string email)
        {

             using (var connection = new SqlConnection(_connectionString))
             {
                 connection.Open();
                 var command = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Email = @email", connection);
                 command.Parameters.AddWithValue("@email", email);
                 
                 var count = (int)command.ExecuteScalar();
                 return count > 0;
             }
        }
        
        public bool UpdatePassword(string campusId, string oldPassword, string newPassword)
        {

            var user = GetUserByCampusId(campusId);
            if (user == null)
                return false;

            var oldPasswordHash = HashPassword(oldPassword);
            if (!VerifyPasswordHash(oldPasswordHash, user.PasswordHash))
                return false;


            var newPasswordHash = HashPassword(newPassword);

            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "UPDATE Users SET PasswordHash = @newPasswordHash WHERE CampusID = @campusId",
                    connection);

                command.Parameters.AddWithValue("@newPasswordHash", newPasswordHash);
                command.Parameters.AddWithValue("@campusId", campusId);

                return command.ExecuteNonQuery() > 0;
            }
        }

        public bool UpdateUsername(string campusId, string newUsername)
        {
            
            if (UserExists(newUsername))
                return false;

            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "UPDATE Users SET Username = @newUsername WHERE CampusID = @campusId",
                    connection);

                command.Parameters.AddWithValue("@newUsername", newUsername);
                command.Parameters.AddWithValue("@campusId", campusId);

                return command.ExecuteNonQuery() > 0;
            }
        }

        public bool UpdateEmail(string campusId, string newEmail)
        {
            
            if (EmailExists(newEmail))
                return false;

            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "UPDATE Users SET Email = @newEmail WHERE CampusID = @campusId",
                    connection);

                command.Parameters.AddWithValue("@newEmail", newEmail);
                command.Parameters.AddWithValue("@campusId", campusId);

                return command.ExecuteNonQuery() > 0;
            }
        }

        public bool UpdateProfile(string campusId, string newFullName, string newRole)
        {

            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var command = new SqlCommand(
                    "UPDATE Users SET FullName = @fullName, Role = @role WHERE CampusID = @campusId",
                    connection);

                command.Parameters.AddWithValue("@fullName", newFullName);
                command.Parameters.AddWithValue("@role", newRole);
                command.Parameters.AddWithValue("@campusId", campusId);

                return command.ExecuteNonQuery() > 0;
            }
        }
        
        

        private User MapUserFromReader(SqlDataReader reader)
        {
            return new User
            {
                UserID = Convert.ToInt64(reader["UserID"]),
                Role = reader["Role"].ToString(),
                FullName = reader["FullName"].ToString(),
                Username = reader["Username"].ToString(),
                Email = reader["Email"].ToString(),
                PasswordHash = (byte[])reader["PasswordHash"],
                CampusID = reader["CampusID"].ToString(),
                CreatedAt = Convert.ToDateTime(reader["CreatedAt"])
            };
        }
        

        private byte[] HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                return sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            }
        }
        
        private bool VerifyPasswordHash(byte[] inputHash, byte[] storedHash)
        {
            if (inputHash.Length != storedHash.Length)
                return false;
            
            for (int i = 0; i < inputHash.Length; i++)
            {
                if (inputHash[i] != storedHash[i])
                    return false;
            }
            
            return true;
        }
    }
}