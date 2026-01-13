using System;
using System.Linq;
using DatabaseProject.BLL;
using DatabaseProject.Models;
using System.IO; 
using Microsoft.Extensions.Configuration;

namespace DatabaseProject.UI
{
    
    class Program
    {
        private static IUserService? _userService;
        private static IStoreService? _storeService;
        private static IItemService? _itemService;
        private static User? _currentUser;
        
        static void Main(string[] args)
        {

            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            string connectionString = configuration.GetConnectionString("DefaultConnection") 
                                     ?? throw new InvalidOperationException("DefaultConnection string not found.");
            
            
            BLLFactory.BLLType initialType = BLLFactory.BLLType.StoredProcedure; 
            
            
            BLLFactory.Initialize(connectionString, initialType);

            _itemService = BLLFactory.CreateItemService();
            _userService = BLLFactory.CreateUserService();
            _storeService = BLLFactory.CreateStoreService();
            
            Console.WriteLine("=========================================");
            Console.WriteLine("       LUMS MARKAZ DATABASE SYSTEM");
            Console.WriteLine($"       Using: {BLLFactory.GetCurrentType()} BLL");
            Console.WriteLine("=========================================\n");
            
            bool exitRequested = false;
            
            while (!exitRequested)
            {
                if (_currentUser == null)
                {
                    DisplayLoginMenu();
                }
                else
                {
                    DisplayMainMenu();
                }
                

                var choice = GetUserChoice("Enter your choice: ", 1, _currentUser == null ? 4 : 9);
                
                if (_currentUser == null)
                {
                    switch (choice)
                    {
                        case 1:
                            HandleLogin();
                            break;
                        case 2:
                            HandleCreateAccount();
                            break;
                        case 3:
                            SwitchBLLImplementation();
                            break;
                        case 4:
                            exitRequested = true;
                            Console.WriteLine("\nThank you for using the system. Goodbye!");
                            break;
                    }
                }
                else
                {
                    switch (choice)
                    {
                        case 1:
                            DisplayUserDashboard();
                            break;
                        case 2:
                            ShowMarketplaceMenu();
                            break;
                        case 3: 
                            CreateNewStore();
                            break;
                        case 4: 
                            UploadNewItem();
                            break;
                        case 5:
                            ManageAccountSettings();
                            break;
                        case 6: 
                            ShowDebuggingMenu();
                            break;
                        case 7:
                            SwitchBLLImplementation();
                            break;
                        case 8:
                            HandleLogout();
                            break;
                        case 9:
                            exitRequested = true;
                            Console.WriteLine("\nThank you for using the system. Goodbye!");
                            break;
                    }
                }
                
                if (!exitRequested)
                {
                    Console.WriteLine("\nPress any key to continue...");
                    Console.ReadKey();
                    Console.Clear();
                }
            }
        }
        
        static void DisplayLoginMenu()
        {
            Console.WriteLine("LOGIN MENU");
            Console.WriteLine("----------");
            Console.WriteLine("1. Login with Campus ID");
            Console.WriteLine("2. Create New Account");
            Console.WriteLine("3. Switch BLL Implementation (Current: " + BLLFactory.GetCurrentType() + ")");
            Console.WriteLine("4. Exit");
            Console.WriteLine();
        }
        
        static void DisplayMainMenu()
        {
            Console.WriteLine($"MAIN MENU - Welcome, {_currentUser.FullName}!");
            Console.WriteLine("Role: " + _currentUser.Role + " | Campus ID: " + _currentUser.CampusID);
            Console.WriteLine("----------------------------------------");
            Console.WriteLine("1. User Dashboard");
            Console.WriteLine("2. Marketplace");
            Console.WriteLine("3. Create New Store");
            Console.WriteLine("4. Upload New Item");
            Console.WriteLine("5. Manage Account Settings");
            Console.WriteLine("6. Debugging Tools"); 
            Console.WriteLine("7. Switch BLL Implementation (Current: " + BLLFactory.GetCurrentType() + ")");
            Console.WriteLine("8. Logout");
            Console.WriteLine("9. Exit");
            Console.WriteLine();
        }

        static void ShowDebuggingMenu()
        {
            Console.WriteLine("\n=== DEBUGGING TOOLS ===");
            Console.WriteLine("1. Database Statistics");
            Console.WriteLine("2. Test Database Connection");
            Console.WriteLine("3. View Latest Users");
            Console.WriteLine("4. Back to Main Menu"); 
            
            var choice = GetUserChoice("Enter your choice (1-4): ", 1, 4);
            
            switch (choice)
            {
                case 1:
                    DisplayDatabaseStatistics();
                    break;
                case 2:
                    TestDatabaseConnection();
                    break;
                case 3:
                    ViewLatestUsers();
                    break;
                case 4:
                    
                    break;
            }
        }

        static void HandleLogin()
        {
            Console.WriteLine("\n=== LOGIN WITH CAMPUS ID ===");
            
            Console.Write("Campus ID: ");
            string campusId = Console.ReadLine()?.Trim() ?? "";
            
            Console.Write("Password: ");
            string password = ReadPassword();
            
            if (string.IsNullOrWhiteSpace(campusId) || string.IsNullOrWhiteSpace(password))
            {
                Console.WriteLine("Error: Campus ID and password are required.");
                return;
            }
            
            try
            {
                var user = _userService.Authenticate(campusId, password);
                if (user != null)
                {
                    _currentUser = user;
                    Console.WriteLine($"\n✓ Login successful! Welcome, {user.FullName}!");
                    Console.WriteLine($"Role: {user.Role}");
                    Console.WriteLine($"Username: {user.Username}");
                    Console.WriteLine($"Email: {user.Email}");
                }
                else
                {
                    Console.WriteLine("\n✗ Invalid Campus ID or password.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error during authentication: {ex.Message}");
            }
        }
        
        static void HandleCreateAccount()
        {
            Console.WriteLine("\n=== CREATE NEW ACCOUNT ===");
            
            
            Console.Write("Campus ID: ");
            string campusId = Console.ReadLine()?.Trim() ?? "";
            
            if (string.IsNullOrWhiteSpace(campusId))
            {
                Console.WriteLine("Error: Campus ID cannot be empty.");
                return;
            }
            
            if (_userService.CampusIdExists(campusId))
            {
                Console.WriteLine($"✗ Campus ID '{campusId}' already exists.");
                return;
            }
            
            
            Console.Write("Username: ");
            string username = Console.ReadLine()?.Trim() ?? "";
            
            if (string.IsNullOrWhiteSpace(username))
            {
                Console.WriteLine("Error: Username cannot be empty.");
                return;
            }
            
            if (_userService.UserExists(username))
            {
                Console.WriteLine($"✗ Username '{username}' already exists.");
                return;
            }
            
            Console.Write("Password: ");
            string password = ReadPassword();
            
            Console.Write("Confirm password: ");
            string confirmPassword = ReadPassword();
            
            if (string.IsNullOrWhiteSpace(password))
            {
                Console.WriteLine("Error: Password cannot be empty.");
                return;
            }
            
            if (password != confirmPassword)
            {
                Console.WriteLine("Error: Passwords do not match.");
                return;
            }
            
            
            Console.Write("Email: ");
            string email = Console.ReadLine()?.Trim() ?? "";
            
            if (!IsValidEmail(email))
            {
                Console.WriteLine("Error: Invalid email format.");
                return;
            }
            
            if (_userService.EmailExists(email))
            {
                Console.WriteLine($"✗ Email '{email}' already exists.");
                return;
            }
            
            
            Console.Write("Full Name: ");
            string fullName = Console.ReadLine()?.Trim() ?? "";
            
            if (string.IsNullOrWhiteSpace(fullName))
            {
                Console.WriteLine("Error: Full name cannot be empty.");
                return;
            }
            
            
            Console.Write("Role (Student/Teacher/Admin): ");
            string role = Console.ReadLine()?.Trim() ?? "Student";
            
            if (role != "Student" && role != "Teacher" && role != "Admin")
            {
                Console.WriteLine("Error: Role must be Student, Teacher, or Admin.");
                return;
            }
            
            try
            {

                var newUser = _userService.CreateUser(campusId, username, password, email, fullName, role);
                
                Console.WriteLine($"\n✓ Account created successfully!");
                Console.WriteLine($"Campus ID: {newUser.CampusID}");
                Console.WriteLine($"Username: {newUser.Username}");
                Console.WriteLine($"Name: {newUser.FullName}");
                Console.WriteLine($"Role: {newUser.Role}");
                Console.WriteLine($"Email: {newUser.Email}");
                Console.WriteLine($"Created: {newUser.CreatedAt}");
                
                // Auto login after account ceration
                _currentUser = newUser;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error creating account: {ex.Message}");
            }
        }
        
        static void DisplayUserDashboard()
        {
            Console.WriteLine("\n=== USER DASHBOARD ===");
            Console.WriteLine($"Welcome, {_currentUser.FullName}!");
            Console.WriteLine("-----------------------");
            Console.WriteLine($"Campus ID: {_currentUser.CampusID}");
            Console.WriteLine($"Username: {_currentUser.Username}");
            Console.WriteLine($"Email: {_currentUser.Email}");
            Console.WriteLine($"Role: {_currentUser.Role}");
            Console.WriteLine($"Member since: {_currentUser.CreatedAt}");
            Console.WriteLine($"Authentication Method: {BLLFactory.GetCurrentType()} BLL");
            
            // Show user's stores if any
            try
            {
                var userStores = _storeService.GetStoresByOwner(_currentUser.UserID);
                if (userStores.Any())
                {
                    Console.WriteLine("\n--- Your Stores ---");
                    foreach (var store in userStores)
                    {
                        Console.WriteLine($"• {store.Name} (ID: {store.StoreID}) - Created: {store.DateCreated:yyyy-MM-dd}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nNote: Could not load store information: {ex.Message}");
            }
        }
        
        static void HandleLogout()
        {
            Console.WriteLine($"\nLogging out {_currentUser.FullName}...");
            _currentUser = null;
            Console.WriteLine("You have been logged out.");
        }
        
        static void TestDatabaseConnection()
        {
            Console.WriteLine("\n=== TESTING DATABASE CONNECTION ===");
            
            try
            {
                int userCount = _userService.GetTotalUsersCount();
                int storeCount = _storeService.GetTotalStoresCount();
                Console.WriteLine($"✓ Database connection successful!");
                Console.WriteLine($"✓ Total users in database: {userCount}");
                Console.WriteLine($"✓ Total stores in database: {storeCount}");
                Console.WriteLine($"✓ Using {BLLFactory.GetCurrentType()} BLL implementation");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }
        
        static void SwitchBLLImplementation()
        {
            Console.WriteLine("\n=== SWITCH BLL IMPLEMENTATION ===");
            Console.WriteLine("Current: " + BLLFactory.GetCurrentType());
            Console.WriteLine("\n1. LINQ / Entity Framework");
            Console.WriteLine("2. Stored Procedures");
            
            var choice = GetUserChoice("Enter your choice: ", 1, 2); 
            
            var newType = choice == 1 ? BLLFactory.BLLType.LINQ : BLLFactory.BLLType.StoredProcedure;
            BLLFactory.SwitchBLLType(newType);
            

            _userService = BLLFactory.CreateUserService();
            _storeService = BLLFactory.CreateStoreService();
            _itemService = BLLFactory.CreateItemService();

            Console.WriteLine($"\n✓ Switched to {BLLFactory.GetCurrentType()} BLL implementation");
            Console.WriteLine($"✓ All services updated");
        }
        
        static void DisplayDatabaseStatistics()
        {
            Console.WriteLine("\n=== DATABASE STATISTICS ===");
            
            try
            {
                Console.WriteLine($"Using: {BLLFactory.GetCurrentType()} BLL");
                Console.WriteLine("-----------------------");
                
                Console.WriteLine($"Users: {_userService.GetTotalUsersCount()}");
                Console.WriteLine($"Stores: {_storeService.GetTotalStoresCount()}");
                Console.WriteLine($"Items: {_userService.GetTotalItemsCount()}"); 
                Console.WriteLine($"Orders: {_userService.GetTotalOrdersCount()}");
                
                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }


        
        static void ViewLatestUsers()
        {
            Console.WriteLine("\n=== LATEST 10 USERS ===");
            
            try
            {
                var latestUsers = _userService.GetLatestUsers(10);
                Console.WriteLine($"Displaying via {BLLFactory.GetCurrentType()} BLL:");
                Console.WriteLine("==========================================");
                Console.WriteLine($"{"Campus ID",-12} {"Username",-15} {"Full Name",-20} {"Role",-10}");
                Console.WriteLine(new string('-', 60));
                
                foreach (var user in latestUsers)
                {
                    Console.WriteLine($"{user.CampusID,-12} {user.Username,-15} {user.FullName,-20} {user.Role,-10}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }

        static void ViewTopItemsByCategory()
        {
            Console.WriteLine("\n=== MARKETPLACE - TOP 10 ITEMS BY CATEGORY ===");
            
            
            var categories = _itemService.GetAllCategories();
            if (!categories.Any())
            {
                Console.WriteLine("No categories found.");
                return;
            }

            Console.WriteLine("\n--- AVAILABLE CATEGORIES ---");
            foreach (var category in categories)
            {

                Console.WriteLine($"• ID: {category.CategoryID} - {category.Name}");
            }

            
            Console.Write("\nEnter Category ID to filter by: ");
            if (!int.TryParse(Console.ReadLine(), out int categoryId))
            {
                Console.WriteLine("Invalid Category ID.");
                return;
            }
            
            if (categories.FirstOrDefault(c => c.CategoryID == categoryId) == null)
            {
                Console.WriteLine("Category ID not found.");
                return;
            }

            try
            {
                var topItems = _itemService.GetTopRecentItemsByCategoryId(categoryId, 10);
                
                string categoryName = categories.First(c => c.CategoryID == categoryId).Name;

                Console.WriteLine($"\n--- TOP 10 RECENT ITEMS IN: {categoryName} ---");
                Console.WriteLine($"Displaying via {BLLFactory.GetCurrentType()} BLL:");
                Console.WriteLine("==========================================================");
                Console.WriteLine($"{"Rank",-5} {"Item ID",-10} {"Item Name",-25} {"Price",-10} {"Date Posted",-15}");
                Console.WriteLine(new string('-', 70));

                int rank = 1;
                foreach (var item in topItems)
                {
                    Console.WriteLine($"{rank,-5} {item.ItemID,-10} {item.Name,-25} {item.Price,-10:C} {item.DatePosted:yyyy-MM-dd,-15}");
                    rank++;
                }

                Console.WriteLine($"\nTotal items found in category: {topItems.Count()}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error retrieving items: {ex.Message}");
            }
        }

        static void ShowMarketplaceMenu()
        {
            Console.WriteLine("\n=== MARKETPLACE ===");
            Console.WriteLine("1. View Top 5 Stores");
            Console.WriteLine("2. View Top 10 Recent Items (Overall)");
            Console.WriteLine("3. View Top 10 Items by Category"); 
            Console.WriteLine("4. Create New Order (Test Trigger)"); // <-- NEW OPTION
            Console.WriteLine("5. Back to Main Menu"); // Max choice is now 5

            var choice = GetUserChoice("Enter your choice (1-5): ", 1, 5); // <-- MAX CHOICE 5

            switch (choice)
            {
                case 1:
                    ViewTopStores();
                    break;
                case 2:
                    ViewTopItems(); 
                    break;
                case 3:
                    ViewTopItemsByCategory();
                    break;
                case 4: // New Case
                    CreateOrderTest();
                    break;
                case 5:
                    // Return to main menu
                    break;
            }
        }
        static void ViewTopItems()
        {
            Console.WriteLine("\n=== MARKETPLACE - TOP 10 ITEMS ===");

            try
            {
                var topItems = _itemService.GetLatestItems(10);

                if (!topItems.Any())
                {
                    Console.WriteLine("No items found in the database.");
                    return;
                }

                Console.WriteLine($"Displaying via {BLLFactory.GetCurrentType()} BLL:");
                Console.WriteLine("==========================================================");
                Console.WriteLine($"{"Item ID",-10} {"Item Name",-25} {"Price",-10} {"Stock",-8} {"Store ID",-10}");
                Console.WriteLine(new string('-', 65));

                int rank = 1;
                foreach (var item in topItems)
                {
                    Console.WriteLine($"{rank}. {item.ItemID,-8} {item.Name,-25} {item.Price,-10:C} {item.StockAmount,-8} {item.StoreID,-10}");
                    rank++;
                }

                Console.WriteLine($"\nTotal items displayed: {topItems.Count()}");

                Console.Write("\nEnter Item ID to view details (or 0 to skip): ");
                if (long.TryParse(Console.ReadLine(), out long itemId) && itemId > 0)
                {
                    ViewItemDetails(itemId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error retrieving items: {ex.Message}");
            }
        }

        static void CreateOrderTest()
        {
            Console.WriteLine("\n=== CREATE ORDER TEST (Trigger Verification) ===");

            if (_currentUser == null)
            {
                Console.WriteLine("Error: Must be logged in to create an order.");
                return;
            }

            
            long customerId = _currentUser.UserID;
            long testSellerId = 1; 
            long testStoreId = 1;  
            
            
            var testItems = new List<OrderItemDto>
            {
                new OrderItemDto { ItemID = 1, CategoryID = 1, Quantity = 2, PriceAtPurchase = 100.00m }, // Check if this item ID exists
            };
            
            Console.WriteLine($"Placing order for Customer ID: {customerId}");
            Console.WriteLine($"Using BLL: {BLLFactory.GetCurrentType()}");
            Console.WriteLine($"Items: {testItems.Count}, Total Items: {testItems.Sum(i => i.Quantity)}");
            Console.WriteLine("------------------------------------------");
            
            try
            {
                long newOrderId = _storeService.CreateOrder(
                    customerId, 
                    testSellerId, 
                    testStoreId, 
                    testItems, 
                    "Card"
                );

                Console.WriteLine($"\n SUCCESS! Order placed (ID: {newOrderId}).");
                Console.WriteLine($"The underlying INSERT INTO OrderItems command successfully executed the 'trg_AfterOrderItems_Insert' trigger, updating item stock.");
                

            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nFAILURE: Order could not be created.");
                Console.WriteLine($"Error Details: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        static void ViewItemDetails(long itemId)
        {
            try
            {
                var item = _itemService.GetItemById(itemId);
                if (item == null)
                {
                    Console.WriteLine($"Item with ID {itemId} not found.");
                    return;
                }
                
                string storeName = "N/A";
                string categoryName = "N/A";
                
                
                var store = _storeService.GetStoreById(item.StoreID);
                if (store != null)
                {
                    storeName = store.Name;
                }
                

                var category = _itemService.GetCategoryById(item.CategoryID); 
                if (category != null)
                {
                    categoryName = category.Name;
                }


                Console.WriteLine($"\n=== ITEM DETAILS: {item.Name} ===");
                Console.WriteLine($"Item ID: {item.ItemID}");
                Console.WriteLine($"Name: {item.Name}");
                Console.WriteLine($"Description: {item.Description}");
                Console.WriteLine($"Price: {item.Price:C}");
                Console.WriteLine($"Stock Available: {item.StockAmount}");
                

                Console.WriteLine($"Store Name: {storeName} (ID: {item.StoreID})");
                Console.WriteLine($"Category Name: {categoryName} (ID: {item.CategoryID})");
                
                Console.WriteLine($"Posted By User ID: {item.PostedByUserID}");
                Console.WriteLine($"Date Posted: {item.DatePosted:yyyy-MM-dd}");
                Console.WriteLine($"Status: {(item.Status == 1 ? "Active" : "Inactive")}");
                Console.WriteLine($"Total Purchases: {item.PurchasesCount}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error loading item details: {ex.Message}");
            }
        }
        
        static void CreateNewStore()
        {
            Console.WriteLine("\n=== CREATE NEW STORE ===");

            Console.Write("Enter store name: ");
            string storeName = Console.ReadLine()?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(storeName))
            {
                Console.WriteLine("Error: Store name cannot be empty.");
                return;
            }

            try
            {

                var newStore = _storeService.CreateStore(storeName, _currentUser.UserID);

                Console.WriteLine($"\n✓ Store created successfully!");
                Console.WriteLine($"Store ID: {newStore.StoreID}");
                Console.WriteLine($"Store Name: {newStore.Name}");
                Console.WriteLine($"Owner: {_currentUser.FullName} (ID: {_currentUser.UserID})");
                Console.WriteLine($"Created: {newStore.DateCreated}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error creating store: {ex.Message}");
            }
        }
        
        static void ViewTopStores()
        {
            Console.WriteLine("\n=== MARKETPLACE - TOP 5 STORES ===");

            try
            {
                var topStores = _storeService.GetTopStores(5); 

                if (!topStores.Any())
                {
                    Console.WriteLine("No stores found in the database.");
                    return;
                }

                Console.WriteLine($"Displaying via {BLLFactory.GetCurrentType()} BLL (Ranked by Revenue):");
                Console.WriteLine("========================================================================");
                
                Console.WriteLine($"{"Rank",-5} {"Store Name",-25} {"Seller Name",-15} {"Revenue",-15} {"Orders",-10}");
                Console.WriteLine(new string('-', 75));

                int rank = 1;
                foreach (var stats in topStores) 
                {
                    Console.WriteLine(
                        $"{rank,-5} {stats.StoreName,-25} {stats.OwnerName,-15} {stats.TotalRevenue,-15:C} {stats.TotalOrders,-10}");
                    rank++;
                }

                Console.WriteLine($"\nTotal stores in database: {_storeService.GetTotalStoresCount()}");
                Console.WriteLine($"Stores displayed: {topStores.Count()}");

                Console.Write("\nEnter Store ID to view details (or 0 to skip): ");
                if (long.TryParse(Console.ReadLine(), out long storeId) && storeId > 0)
                {
                    ViewStoreDetails(storeId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error retrieving stores: {ex.Message}");
            }
        }

        static void UploadNewItem()
        {
            Console.WriteLine("\n=== UPLOAD NEW ITEM ===");
            
            if (_currentUser == null)
            {
                Console.WriteLine("Error: You must be logged in to upload an item.");
                return;
            }

            try
            {

                var userStores = _storeService.GetStoresByOwner(_currentUser.UserID);
                if (!userStores.Any())
                {
                    Console.WriteLine("You don't own any stores. Create a store first.");
                    Console.WriteLine("Redirecting to Create Store...");
                    CreateNewStore();
                    return;
                }
                
                Console.WriteLine("\n--- YOUR STORES ---");
                Console.WriteLine($"{"ID",-8} {"Store Name",-25} {"Items Count",-12}");
                Console.WriteLine(new string('-', 50));
                
                foreach (var store in userStores)
                {
                    
                    int itemCount = _itemService.GetItemsCountByStore(store.StoreID); 
                    Console.WriteLine($"{store.StoreID,-8} {store.Name,-25} {itemCount,-12} items");
                }
                
                Console.Write("\nEnter Store ID to upload item to: ");
                if (!long.TryParse(Console.ReadLine(), out long storeId))
                {
                    Console.WriteLine("Invalid Store ID.");
                    return;
                }
                
                var selectedStore = userStores.FirstOrDefault(s => s.StoreID == storeId);
                if (selectedStore == null)
                {
                    Console.WriteLine("You don't own this store.");
                    return;
                }
                
                
                Console.WriteLine($"\n--- ITEM DETAILS (Uploading to: {selectedStore.Name}) ---");
                
                Console.Write("Item Name: ");
                string itemName = Console.ReadLine()?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(itemName))
                {
                    Console.WriteLine("Item name is required.");
                    return;
                }
                
                Console.Write("Description (optional): ");
                string description = Console.ReadLine()?.Trim() ?? "";
                
                Console.Write("Price: $");
                if (!decimal.TryParse(Console.ReadLine(), out decimal price) || price < 0)
                {
                    Console.WriteLine("Invalid price.");
                    return;
                }
                
                Console.Write("Initial Stock Amount: ");
                if (!int.TryParse(Console.ReadLine(), out int stock) || stock < 0)
                {
                    Console.WriteLine("Invalid stock amount.");
                    return;
                }
                
                // Display categories
                var categories = _itemService.GetAllCategories();
                Console.WriteLine("\n--- AVAILABLE CATEGORIES ---");
                foreach (var category in categories)
                {
                    
                    int itemsInCategory = _itemService.GetItemsByCategory(category.CategoryID).Count(); 
                    Console.WriteLine($"• ID: {category.CategoryID} - {category.Name} ({itemsInCategory} items)");
                }
                
                Console.Write("\nEnter Category ID: ");
                if (!int.TryParse(Console.ReadLine(), out int categoryId))
                {
                    Console.WriteLine("Invalid Category ID.");
                    return;
                }
                
                // Verify category exists
                var selectedCategory = categories.FirstOrDefault(c => c.CategoryID == categoryId);
                if (selectedCategory == null)
                {
                    Console.WriteLine("Invalid category ID.");
                    return;
                }
                
                // Confirm upload
                Console.WriteLine("\n--- CONFIRM UPLOAD ---");
                Console.WriteLine($"Store: {selectedStore.Name} (ID: {selectedStore.StoreID})");
                Console.WriteLine($"Item: {itemName}");
                Console.WriteLine($"Description: {(string.IsNullOrEmpty(description) ? "(none)" : description)}");
                Console.WriteLine($"Price: ${price:F2}");
                Console.WriteLine($"Stock: {stock}");
                Console.WriteLine($"Category: {selectedCategory.Name}");
                
                Console.Write("\nUpload this item? (yes/no): ");
                string confirm = Console.ReadLine()?.Trim().ToLower() ?? "";
                
                if (confirm != "yes" && confirm != "y")
                {
                    Console.WriteLine("Upload cancelled.");
                    return;
                }
                
                // Upload item using the new method
                var uploadedItem = _itemService.UploadItem(
                    _currentUser.UserID, 
                    itemName, 
                    description, 
                    price, 
                    stock, 
                    categoryId, 
                    storeId
                );
                
                Console.WriteLine($"\n ITEM UPLOADED SUCCESSFULLY!");
                Console.WriteLine($"Item ID: {uploadedItem.ItemID}");
                Console.WriteLine($"Store: {selectedStore.Name}");
                Console.WriteLine($"Name: {uploadedItem.Name}");
                Console.WriteLine($"Price: ${uploadedItem.Price:F2}");
                Console.WriteLine($"Stock: {uploadedItem.StockAmount}");
                Console.WriteLine($"Category: {selectedCategory.Name}");
                Console.WriteLine($"Uploaded: {uploadedItem.DatePosted}");
                
                
                int totalItemsInStore = _itemService.GetItemsCountByStore(storeId);
                Console.WriteLine($"\n📊 Store '{selectedStore.Name}' now has {totalItemsInStore} items total.");
                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error uploading item: {ex.Message}");
            }
        }
        
        static void ViewStoreDetails(long storeId)
        {
            try
            {
                var store = _storeService.GetStoreById(storeId);
                if (store == null)
                {
                    Console.WriteLine($"Store with ID {storeId} not found.");
                    return;
                }
                
                Console.WriteLine($"\n=== STORE DETAILS: {store.Name} ===");
                Console.WriteLine($"Store ID: {store.StoreID}");
                Console.WriteLine($"Name: {store.Name}");
                Console.WriteLine($"Owner User ID: {store.OwnerUserID}");
                Console.WriteLine($"Date Created: {store.DateCreated}");
                
                
                var stats = _storeService.GetStoreStatistics(storeId);
                if (stats != null)
                {
                    Console.WriteLine($"\n--- Store Statistics ---");
                    Console.WriteLine($"Total Items: {stats.TotalItems}");
                    Console.WriteLine($"Available Items: {stats.AvailableItems}");
                    Console.WriteLine($"Average Item Price: {stats.AverageItemPrice:C}");
                    Console.WriteLine($"Total Orders: {stats.TotalOrders}");
                    Console.WriteLine($"Total Revenue: {stats.TotalRevenue:C}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error loading store details: {ex.Message}");
            }
        }
        
        // Helper methods
        static string ReadPassword()
        {
            string password = "";
            ConsoleKeyInfo key;
            
            do
            {
                key = Console.ReadKey(true);
                
                if (key.Key != ConsoleKey.Backspace && key.Key != ConsoleKey.Enter)
                {
                    password += key.KeyChar;
                    Console.Write("*");
                }
                else if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                {
                    password = password.Substring(0, password.Length - 1);
                    Console.Write("\b \b");
                }
            } while (key.Key != ConsoleKey.Enter);
            
            Console.WriteLine();
            return password;
        }
        
        static void ManageAccountSettings()
        {
            if (_currentUser == null)
            {
                Console.WriteLine("\nError: Must be logged in to view settings.");
                return;
            }
            
            string displayName = "";
            try
            {
                // UDF/LINQ Equivalence Test Logic
                displayName = _storeService.GetUserDisplayName(_currentUser.UserID);
            }
            catch (Exception ex)
            {
                displayName = $"Error loading name: {ex.Message}";
            }

            Console.WriteLine("\n=== ACCOUNT SETTINGS ===");
            Console.WriteLine("------------------------------------------");
            // Display the output of the UDF/LINQ logic
            Console.WriteLine($"Current User ID: {_currentUser.UserID}");
            Console.WriteLine($"Display Name: {displayName}"); 
            Console.WriteLine("------------------------------------------");
            
            // --- Existing Menu Logic ---
            Console.WriteLine("1. Change Password");
            Console.WriteLine("2. Change Username");
            Console.WriteLine("3. Change Email");
            Console.WriteLine("4. Update Profile Information");
            Console.WriteLine("5. Delete Account (Permanent)");
            Console.WriteLine("6. Back to Main Menu");
            
            var choice = GetUserChoice("Enter your choice (1-6): ", 1, 6); 
            
            switch (choice)
            {
                case 1:
                    ChangePassword();
                    break;
                case 2:
                    ChangeUsername();
                    break;
                case 3:
                    ChangeEmail();
                    break;
                case 4:
                    UpdateProfile();
                    break;
                case 5:

                    Console.WriteLine("\nDelete Account logic not implemented.");
                    break;
                case 6:
                    
                    break;
            }
        }
        
        static void ChangePassword()
        {
            Console.WriteLine("\n=== CHANGE PASSWORD ===");
            
            Console.Write("Enter current password: ");
            string oldPassword = ReadPassword();
            
            Console.Write("Enter new password: ");
            string newPassword = ReadPassword();
            
            Console.Write("Confirm new password: ");
            string confirmPassword = ReadPassword();
            
            if (newPassword != confirmPassword)
            {
                Console.WriteLine("Error: New passwords do not match.");
                return;
            }
            
            if (string.IsNullOrWhiteSpace(newPassword))
            {
                Console.WriteLine("Error: New password cannot be empty.");
                return;
            }
            
            try
            {
                bool success = _userService.UpdatePassword(_currentUser.CampusID, oldPassword, newPassword);
                if (success)
                {
                    Console.WriteLine("✓ Password updated successfully!");
                }
                else
                {
                    Console.WriteLine("✗ Failed to update password. Please check your current password.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }
        
        static void ChangeUsername()
        {
            Console.WriteLine("\n=== CHANGE USERNAME ===");
            
            Console.Write("Enter new username: ");
            string newUsername = Console.ReadLine()?.Trim() ?? "";
            
            if (string.IsNullOrWhiteSpace(newUsername))
            {
                Console.WriteLine("Error: Username cannot be empty.");
                return;
            }
            
            try
            {
                bool success = _userService.UpdateUsername(_currentUser.CampusID, newUsername);
                if (success)
                {
                    _currentUser.Username = newUsername;
                    Console.WriteLine($"✓ Username updated to: {newUsername}");
                }
                else
                {
                    Console.WriteLine("✗ Failed to update username. Username may already be taken.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }
        
        static void ChangeEmail()
        {
            Console.WriteLine("\n=== CHANGE EMAIL ===");
            
            Console.Write("Enter new email: ");
            string newEmail = Console.ReadLine()?.Trim() ?? "";
            
            if (!IsValidEmail(newEmail))
            {
                Console.WriteLine("Error: Invalid email format.");
                return;
            }
            
            try
            {
                bool success = _userService.UpdateEmail(_currentUser.CampusID, newEmail);
                if (success)
                {
                    _currentUser.Email = newEmail;
                    Console.WriteLine($"✓ Email updated to: {newEmail}");
                }
                else
                {
                    Console.WriteLine("✗ Failed to update email. Email may already be in use.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }
        
        static void UpdateProfile()
        {
            Console.WriteLine("\n=== UPDATE PROFILE ===");
            
            Console.Write($"Current Full Name [{_currentUser.FullName}]: ");
            string newFullName = Console.ReadLine()?.Trim() ?? _currentUser.FullName;
            
            Console.Write($"Current Role [{_currentUser.Role}]: ");
            string newRole = Console.ReadLine()?.Trim() ?? _currentUser.Role;
            
            if (newRole != "Student" && newRole != "Teacher" && newRole != "Admin")
            {
                Console.WriteLine("Error: Role must be Student, Teacher, or Admin.");
                return;
            }
            
            try
            {
                bool success = _userService.UpdateProfile(_currentUser.CampusID, newFullName, newRole);
                if (success)
                {
                    _currentUser.FullName = newFullName;
                    _currentUser.Role = newRole;
                    Console.WriteLine("✓ Profile updated successfully!");
                    Console.WriteLine($"New Full Name: {newFullName}");
                    Console.WriteLine($"New Role: {newRole}");
                }
                else
                {
                    Console.WriteLine("✗ Failed to update profile.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }

        static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;
            
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
        
        static int GetUserChoice(string prompt, int minValue, int maxValue)
        {
            int choice;
            bool isValid;
            
            do
            {
                Console.Write(prompt);
                isValid = int.TryParse(Console.ReadLine(), out choice);
                
                if (!isValid || choice < minValue || choice > maxValue)
                {
                    Console.WriteLine($"Please enter a number between {minValue} and {maxValue}.");
                    isValid = false;
                }
            } while (!isValid);
            
            return choice;
        }
    }
}


