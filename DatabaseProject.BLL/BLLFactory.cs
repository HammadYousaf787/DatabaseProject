using DatabaseProject.DAL;
using Microsoft.EntityFrameworkCore;

namespace DatabaseProject.BLL
{
    public static class BLLFactory
    {
        public enum BLLType
        {
            LINQ,
            StoredProcedure
        }
        
        private static BLLType _currentType = BLLType.LINQ;
        private static string _connectionString;
        
        public static void Initialize(string connectionString, BLLType type = BLLType.LINQ)
        {
            _connectionString = connectionString;
            _currentType = type;
        }
        
        public static void SwitchBLLType(BLLType type)
        {
            _currentType = type;
        }
        
        public static BLLType GetCurrentType()
        {
            return _currentType;
        }
        
        // User Service
        public static IUserService CreateUserService()
        {
            return CreateUserService(_currentType);
        }
        
        public static IUserService CreateUserService(BLLType type)
        {
            if (type == BLLType.LINQ)
            {
                var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
                optionsBuilder.UseSqlServer(_connectionString);
                
                var context = new AppDbContext(optionsBuilder.Options);
                return new UserServiceLINQ(context);
            }
            else
            {
                return new UserServiceSP(_connectionString);
            }
        }
        
        // Store Service
        public static IStoreService CreateStoreService()
        {
            return CreateStoreService(_currentType);
        }
        
        public static IStoreService CreateStoreService(BLLType type)
        {
            if (type == BLLType.LINQ)
            {
                var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
                optionsBuilder.UseSqlServer(_connectionString);
                
                var context = new AppDbContext(optionsBuilder.Options);
                return new StoreServiceLINQ(context);
            }
            else
            {
                return new StoreServiceSP(_connectionString);
            }
        }
        
        // Item Service 
        public static IItemService CreateItemService()
        {
            return CreateItemService(_currentType);
        }
        
        public static IItemService CreateItemService(BLLType type)
        {
            if (type == BLLType.LINQ)
            {
                var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
                optionsBuilder.UseSqlServer(_connectionString);
                
                var context = new AppDbContext(optionsBuilder.Options);
                return new ItemServiceLINQ(context);
            }
            else
            {
                return new ItemServiceSP(_connectionString);
            }
        }
    }
}