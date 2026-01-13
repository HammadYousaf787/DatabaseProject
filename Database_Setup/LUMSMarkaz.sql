USE master;
GO


IF EXISTS (SELECT * FROM sys.databases WHERE name = 'LUMSMarkaz')
BEGIN
    PRINT 'Dropping existing database...';
    ALTER DATABASE LUMSMarkaz SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE LUMSMarkaz;
    PRINT 'Database dropped successfully.';
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE DATABASE LUMSMarkaz

ON PRIMARY (
    NAME = N'LUMSMarkaz_Data',
    FILENAME = N'/var/opt/mssql/data/LUMSMarkaz.mdf',
    SIZE = 200MB,
    MAXSIZE = UNLIMITED,
    FILEGROWTH = 64MB
)

LOG ON (
    NAME = N'LUMSMarkaz_Log',
    FILENAME = N'/var/opt/mssql/data/LUMSMarkaz.ldf',
    SIZE = 128MB,
    MAXSIZE = 1024GB,
    FILEGROWTH = 64MB
);
GO

USE LUMSMarkaz;
GO


IF DB_NAME() <> 'LUMSMarkaz'
BEGIN
    DECLARE @msg NVARCHAR(100) = 'ERROR: Could not switch to LUMSMarkaz. Aborting to prevent master pollution.';
    RAISERROR(@msg, 20, 1) WITH LOG;
END
GO




-- Schema – Tables + PK/FK + Constraints



-- TABLE: Users
-- FEATURES:
--   PK (UserID)
--   CHECK constraint on Role
--   Unique constraints on Username/Email
-- PURPOSE: Core user table.


CREATE TABLE dbo.Users (
    UserID BIGINT IDENTITY(1,1) PRIMARY KEY,
    Role NVARCHAR(16) NOT NULL CHECK (Role IN ('Student','Teacher','Admin')),
    FullName NVARCHAR(200) NOT NULL,
    Username NVARCHAR(100) NOT NULL UNIQUE,
    Email NVARCHAR(255) NOT NULL UNIQUE,
    PasswordHash VARBINARY(256) NOT NULL,
    CampusID NVARCHAR(50) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO


-- TABLE: Stores
-- FEATURE: FK + INDEX
-- PURPOSE: Store belongs to OwnerUserID


CREATE TABLE dbo.Stores (


    StoreID BIGINT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    OwnerUserID BIGINT NOT NULL,
    DateCreated DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT FK_Stores_Users
        FOREIGN KEY (OwnerUserID)
        REFERENCES dbo.Users(UserID) ON DELETE CASCADE


);


-- FEATURE: NONCLUSTERED INDEX
-- PURPOSE: Fast lookups of stores by owner
CREATE INDEX IX_Stores_Owner ON dbo.Stores(OwnerUserID);
GO


-- TABLE: Categories
-- PURPOSE: Normalized category table
-- FEATURE: UNIQUE constraint


CREATE TABLE dbo.Categories (
    CategoryID INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(150) NOT NULL UNIQUE
);
GO


-- PARTITIONING for Items table (by CategoryID)
-- FEATURE: Partition Function + Partition Scheme
-- PURPOSE: Distribute items across partitions by category

CREATE PARTITION FUNCTION PF_Items_Category (INT)
AS RANGE RIGHT FOR VALUES (2, 3, 4, 5, 6, 7);

CREATE PARTITION SCHEME PS_Items_Category
AS PARTITION PF_Items_Category ALL TO ([PRIMARY]);
GO


-- TABLE: Items
-- FEATURES:
--   Multiple FKs
--   CLUSTERED index
--   Filtered index (Status = 1)
--   Partitioned by CategoryID
-- PURPOSE: Avoids table scan on available stock


CREATE TABLE dbo.Items (
    ItemID BIGINT IDENTITY(1,1),
    CategoryID INT NOT NULL,
    StoreID BIGINT NOT NULL,
    Name NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    Price DECIMAL(12,2) NOT NULL CHECK (Price >= 0),
    PostedByUserID BIGINT NOT NULL,
    DatePosted DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Status TINYINT NOT NULL DEFAULT 1,
    StockAmount INT NOT NULL DEFAULT 0 CHECK (StockAmount >= 0),
    PurchasesCount INT NOT NULL DEFAULT 0 CHECK (PurchasesCount >= 0),

    CONSTRAINT PK_Items PRIMARY KEY (ItemID, CategoryID),
    CONSTRAINT FK_Items_Categories FOREIGN KEY (CategoryID) REFERENCES dbo.Categories(CategoryID),
    CONSTRAINT FK_Items_Stores     FOREIGN KEY (StoreID)     REFERENCES dbo.Stores(StoreID),
    CONSTRAINT FK_Items_Users      FOREIGN KEY (PostedByUserID) REFERENCES dbo.Users(UserID)
) ON PS_Items_Category(CategoryID);

-- FEATURE: CLUSTERED INDEX
-- PURPOSE: Optimize common Store+Category lookups
CREATE NONCLUSTERED INDEX IX_Items_Store_Category ON dbo.Items(StoreID, CategoryID, ItemID) ON PS_Items_Category(CategoryID);

-- FEATURE: NONCLUSTERED INDEX
-- PURPOSE: Fast price filtering/sorting
CREATE NONCLUSTERED INDEX IX_Items_Price ON dbo.Items(Price) ON PS_Items_Category(CategoryID);

-- FEATURE: FILTERED INDEX
-- PURPOSE: Improve queries for available items
CREATE NONCLUSTERED INDEX IX_Items_Available_Stock
ON dbo.Items(StockAmount)
WHERE Status = 1;
GO


-- TABLE: Messages
-- FEATURE: Two FKs + index on SentAt
-- PURPOSE: Messaging system


CREATE TABLE dbo.Messages (


    MessageID BIGINT IDENTITY(1,1) PRIMARY KEY,
    SenderUserID BIGINT NOT NULL,
    ReceiverUserID BIGINT NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    SentAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT FK_Messages_Sender 
        FOREIGN KEY (SenderUserID) 
        REFERENCES dbo.Users(UserID) 

        ON DELETE CASCADE,
        
    CONSTRAINT FK_Messages_Receiver 
        FOREIGN KEY (ReceiverUserID) 
        REFERENCES dbo.Users(UserID) 

        ON DELETE NO ACTION  
);


CREATE INDEX IX_Messages_SentOn ON dbo.Messages(SentAt);
GO


-- PARTITIONING (Order table)
-- FEATURE: Partition Function + Partition Scheme
-- PURPOSE: Distribute orders across partitions by date




-- Partition functino
CREATE PARTITION FUNCTION PF_Orders_Date (DATETIME2)
AS RANGE LEFT FOR VALUES ('2023-01-01', '2023-07-01', '2024-01-01', '2024-07-01', '2025-01-01');

-- Partition scheme
CREATE PARTITION SCHEME PS_Orders_Date
AS PARTITION PF_Orders_Date ALL TO ([PRIMARY]);
GO


-- Orders table (partitioned on CreatedAt)


CREATE TABLE dbo.Orders (


    OrderID BIGINT IDENTITY(1,1),      
    CustomerUserID BIGINT NOT NULL,
    SellerUserID BIGINT NOT NULL,
    StoreID BIGINT NOT NULL,
    NumberOfItems INT NOT NULL CHECK (NumberOfItems >= 0),
    TotalPrice DECIMAL(18,2) NOT NULL CHECK (TotalPrice >= 0),
    PaymentMethod NVARCHAR(50) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_Orders PRIMARY KEY (OrderID, CreatedAt),
    CONSTRAINT FK_Orders_Customer FOREIGN KEY (CustomerUserID) REFERENCES dbo.Users(UserID),
    CONSTRAINT FK_Orders_Seller   FOREIGN KEY (SellerUserID)   REFERENCES dbo.Users(UserID),
    CONSTRAINT FK_Orders_Store    FOREIGN KEY (StoreID)        REFERENCES dbo.Stores(StoreID)
) ON PS_Orders_Date(CreatedAt);  
GO

-- Indexes for Orders
CREATE NONCLUSTERED INDEX IX_Orders_CreatedAt ON dbo.Orders(CreatedAt) ON PS_Orders_Date(CreatedAt);
CREATE INDEX IX_Orders_Customer  ON dbo.Orders(CustomerUserID);
CREATE INDEX IX_Orders_Store     ON dbo.Orders(StoreID);
GO


-- OrderItems table


CREATE TABLE dbo.OrderItems (
    OrderItemID BIGINT IDENTITY(1,1) PRIMARY KEY,
    OrderID BIGINT NOT NULL,
    OrderCreatedAt DATETIME2 NOT NULL,
    ItemID BIGINT NOT NULL,
    CategoryID INT NOT NULL,
    Quantity INT NOT NULL CHECK (Quantity > 0),
    PriceAtPurchase DECIMAL(12,2) NOT NULL CHECK (PriceAtPurchase >= 0),

    CONSTRAINT FK_OrderItems_Order FOREIGN KEY (OrderID, OrderCreatedAt) REFERENCES dbo.Orders(OrderID, CreatedAt) ON DELETE CASCADE,
    CONSTRAINT FK_OrderItems_Item  FOREIGN KEY (ItemID, CategoryID)  REFERENCES dbo.Items(ItemID, CategoryID)
);
CREATE INDEX IX_OrderItems_Order ON dbo.OrderItems(OrderID);
GO




-- TABLE: BankDetails
-- FEATURE: Filtered UNIQUE index
-- PURPOSE: Allows 1 primary bank account per user

CREATE TABLE dbo.BankDetails (
    BankDetailID BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserID BIGINT NOT NULL,
    BankName NVARCHAR(200) NOT NULL,
    AccountNumber NVARCHAR(64) NOT NULL,
    IsPrimary BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_BankDetails_User FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID) ON DELETE CASCADE
);
CREATE UNIQUE INDEX UQ_BankDetails_User_Primary
ON dbo.BankDetails(UserID)
WHERE IsPrimary = 1;
GO





--  Functions


-- FUNCTION: Get a display name for a user combining username and full name
CREATE OR ALTER FUNCTION dbo.fn_GetUserDisplayName(@UserID BIGINT)
RETURNS NVARCHAR(300)
AS
BEGIN
    DECLARE @name NVARCHAR(300);
    SELECT @name = CONCAT(Username, ' (', FullName, ')') 
    FROM dbo.Users 
    WHERE UserID = @UserID;
    RETURN ISNULL(@name, 'Unknown');
END;
GO

-- FUNCTION: Calculate total price of an order
CREATE OR ALTER FUNCTION dbo.fn_CalcOrderTotal(@OrderID BIGINT)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @total DECIMAL(18,2) = 0;
    SELECT @total = SUM(Quantity * PriceAtPurchase) 
    FROM dbo.OrderItems 
    WHERE OrderID = @OrderID;
    RETURN ISNULL(@total, 0);
END;
GO

-- FUNCTION (table-valued): Get recent items for a given category
CREATE OR ALTER FUNCTION dbo.tvf_RecentItemsByCategory(@CatID INT, @Top INT)
RETURNS TABLE
AS
RETURN
(
    SELECT TOP(@Top) ItemID, Name, Price, DatePosted
    FROM dbo.Items
    WHERE CategoryID = @CatID
    ORDER BY DatePosted DESC
);
GO



-- Stored Procedures



-- TYPE: Table type for passing order items ot the SP
IF TYPE_ID(N'dbo.OrderItems') IS NULL
BEGIN
    CREATE TYPE dbo.OrderItems AS TABLE (
        ItemID BIGINT,
        CategoryID INT,
        Quantity INT,
        PriceAtPurchase DECIMAL(12,2)
    );
END
GO


-- SP: Create a new order and insert order items transactionally
CREATE OR ALTER PROCEDURE dbo.sp_CreateOrder
    @CustomerID BIGINT,
    @SellerID BIGINT,
    @StoreID BIGINT,
    @PaymentMethod NVARCHAR(50),
    @Items dbo.OrderItems READONLY
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRAN;

    
    DECLARE @newOrderID BIGINT;
    DECLARE @orderCreatedAt DATETIME2 = SYSUTCDATETIME();
    
    INSERT INTO dbo.Orders (CustomerUserID, SellerUserID, StoreID, NumberOfItems, TotalPrice, PaymentMethod, CreatedAt)
    VALUES (@CustomerID, @SellerID, @StoreID, 0, 0, @PaymentMethod, @orderCreatedAt);

    SET @newOrderID = SCOPE_IDENTITY();

    
    INSERT INTO dbo.OrderItems (OrderID, OrderCreatedAt, ItemID, CategoryID, Quantity, PriceAtPurchase)
    SELECT @newOrderID, @orderCreatedAt, ItemID, CategoryID, Quantity, PriceAtPurchase 
    FROM @Items;

    
    UPDATE dbo.Orders
    SET NumberOfItems = (SELECT SUM(Quantity) FROM dbo.OrderItems WHERE OrderID = @newOrderID),
        TotalPrice = (SELECT SUM(Quantity * PriceAtPurchase) FROM dbo.OrderItems WHERE OrderID = @newOrderID)
    WHERE OrderID = @newOrderID;

    COMMIT;

    
    SELECT @newOrderID AS OrderID;
END;
GO




-- SP: Marketplace summary (counts of users, stores, items, orders, revenue)
CREATE OR ALTER PROCEDURE dbo.sp_GetMarketplaceSummary
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        (SELECT COUNT(*)   FROM dbo.Users)  AS TotalUsers,
        (SELECT COUNT(*)   FROM dbo.Stores) AS TotalStores,
        (SELECT COUNT(*)   FROM dbo.Items)  AS TotalItems,
        (SELECT COUNT(*)   FROM dbo.Orders) AS TotalOrders,
        (SELECT SUM(TotalPrice) FROM dbo.Orders) AS TotalRevenue;
END;
GO



-- Views

-- VIEW: Item overview with category, store, and poster info
CREATE OR ALTER VIEW dbo.vw_ItemOverview
AS
SELECT
    i.ItemID,
    i.Name,
    i.Price,
    i.StockAmount,
    c.Name AS CategoryName,
    s.Name AS StoreName,
    u.Username AS PostedBy
FROM dbo.Items i
JOIN dbo.Categories c ON i.CategoryID = c.CategoryID
JOIN dbo.Stores s ON i.StoreID = s.StoreID
JOIN dbo.Users u ON i.PostedByUserID = u.UserID;
GO

CREATE OR ALTER VIEW dbo.vw_TopSellers
AS
WITH StoreSales AS (
    SELECT 
        StoreID,
        SUM(TotalPrice) AS Revenue,
        COUNT(*) AS OrdersCount
    FROM dbo.Orders
    GROUP BY StoreID
)
SELECT 
    s.StoreID,
    s.Name AS StoreName,
    u.UserID AS OwnerUserID,
    u.Username AS OwnerUsername, 
    ss.Revenue, 
    ss.OrdersCount
FROM StoreSales ss
JOIN dbo.Stores s ON s.StoreID = ss.StoreID
JOIN dbo.Users u ON u.UserID = s.OwnerUserID
GO



-- Triggers


-- Update item stock and purchase count after order items inserted

CREATE OR ALTER TRIGGER trg_AfterOrderItems_Insert
ON dbo.OrderItems
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE i
    SET i.StockAmount = CASE 
                            WHEN i.StockAmount - x.TotalQty < 0 THEN 0
                            ELSE i.StockAmount - x.TotalQty
                        END,
        i.PurchasesCount = i.PurchasesCount + x.TotalQty
    FROM dbo.Items i
    JOIN (
        SELECT ItemID, SUM(Quantity) AS TotalQty
        FROM inserted
        GROUP BY ItemID
    ) x ON x.ItemID = i.ItemID;
END;
GO

-- VIEW + INSTEAD OF TRIGGER: Message insert abstraction
CREATE OR ALTER VIEW dbo.vw_InsertMessage
AS
SELECT NULL AS MessageID,
       CAST(0 AS BIGINT) AS SenderUserID,
       CAST(0 AS BIGINT) AS ReceiverUserID,
       CAST('' AS NVARCHAR(MAX)) AS Content,
       CAST(NULL AS DATETIME2) AS SentAt
FROM sys.objects WHERE 1 = 0;
GO

CREATE OR ALTER TRIGGER trg_InsteadOfInsert_MessageView
ON dbo.vw_InsertMessage
INSTEAD OF INSERT
AS
BEGIN
    INSERT INTO dbo.Messages (SenderUserID, ReceiverUserID, Content)
    SELECT SenderUserID, ReceiverUserID, Content
    FROM inserted;
END;
GO


-- ============================================================================
-- DATA INTEGRITY TRIGGER: Ensure sellers must own the store they're selling from
-- ============================================================================

CREATE OR ALTER TRIGGER trg_Orders_ValidateSeller
ON dbo.Orders
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Check if seller owns the store in the order
    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN dbo.Stores s ON s.StoreID = i.StoreID
        WHERE s.OwnerUserID != i.SellerUserID
    )
    BEGIN
        DECLARE @BadSellerID BIGINT;
        DECLARE @BadStoreID BIGINT;
        
        SELECT TOP 1 
            @BadSellerID = i.SellerUserID,
            @BadStoreID = i.StoreID
        FROM inserted i
        JOIN dbo.Stores s ON s.StoreID = i.StoreID
        WHERE s.OwnerUserID != i.SellerUserID;
        
        DECLARE @ErrorMsg NVARCHAR(500) = 
            CONCAT('Cannot create order: User ', @BadSellerID, ' does not own Store ', @BadStoreID);
        
        ROLLBACK TRANSACTION;
        THROW 50001, @ErrorMsg, 1;
    END
END;
GO

-- ============================================================================
-- DATA INTEGRITY TRIGGER: Prevent store deletion if it has orders
-- Note: Using AFTER trigger because INSTEAD OF conflicts with CASCADE DELETE
-- ============================================================================

CREATE OR ALTER TRIGGER trg_Stores_PreventDeleteWithOrders
ON dbo.Stores
FOR DELETE
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Check if any store being deleted has orders
    IF EXISTS (
        SELECT 1
        FROM deleted d
        JOIN dbo.Orders o ON o.SellerUserID = d.OwnerUserID
    )
    BEGIN
        DECLARE @StoreID BIGINT;
        DECLARE @StoreName NVARCHAR(200);
        
        SELECT TOP 1 
            @StoreID = d.StoreID,
            @StoreName = d.Name
        FROM deleted d
        JOIN dbo.Orders o ON o.SellerUserID = d.OwnerUserID;
        
        DECLARE @ErrorMsg NVARCHAR(500) = 
            CONCAT('Cannot delete store "', @StoreName, '" (ID: ', @StoreID, '): It has existing orders.');
        
        ROLLBACK TRANSACTION;
        THROW 50002, @ErrorMsg, 1;
    END
END;
GO



--  Data generation (1M+ rows)


USE LUMSMarkaz;
GO


-- Categories
INSERT INTO dbo.Categories (Name)
VALUES ('Electronics'), ('Books'), ('Clothing'),
       ('Stationery'), ('Furniture'), ('Sports'), ('Toys');
GO

-- Users (10,000 users)
;WITH Tally AS (
    SELECT TOP (10000)
           ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_columns a CROSS JOIN sys.all_columns b
)


INSERT INTO dbo.Users (Role, FullName, Username, Email, PasswordHash, CampusID)
SELECT
    CASE WHEN n % 10 = 0 THEN 'Teacher' ELSE 'Student' END,
    CONCAT('User ', n),
    CONCAT('user', n),
    CONCAT('user', n, '@example.com'),
    HASHBYTES('SHA2_256', CONCAT('pass', n)),
    CONCAT('CAMP', RIGHT('00000' + CAST(n AS VARCHAR(5)),5))
FROM Tally;
GO

-- Stores (5,000 stores)
;WITH Tally AS (
    SELECT TOP (5000)
           ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_columns a CROSS JOIN sys.all_columns b
)
INSERT INTO dbo.Stores (Name, OwnerUserID)
SELECT CONCAT('Store ', n),
       ABS(CHECKSUM(NEWID())) % (SELECT COUNT(*) FROM dbo.Users) + 1
FROM Tally;
GO

-- Items (800,000 items)
DECLARE @TargetItems BIGINT = 800000;

;WITH Tally AS (
    SELECT TOP (@TargetItems)
           ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_columns a CROSS JOIN sys.all_columns b CROSS JOIN sys.all_columns c
)
INSERT INTO dbo.Items (CategoryID, StoreID, Name, Description, Price, PostedByUserID, DatePosted, Status, StockAmount)
SELECT
    (ABS(CHECKSUM(NEWID())) % (SELECT COUNT(*) FROM dbo.Categories)) + 1,
    (ABS(CHECKSUM(NEWID())) % (SELECT COUNT(*) FROM dbo.Stores)) + 1,
    CONCAT('Item ', n),
    CONCAT('Description for item ', n),
    CAST((ABS(CHECKSUM(NEWID())) % 10000) / 100.0 AS DECIMAL(12,2)),
    (ABS(CHECKSUM(NEWID())) % (SELECT COUNT(*) FROM dbo.Users)) + 1,
    DATEADD(MINUTE, - (ABS(CHECKSUM(NEWID())) % 1000000), SYSUTCDATETIME()),
    1,
    (ABS(CHECKSUM(NEWID())) % 100) + 1
FROM Tally;
GO

-- Orders (200,000 orders) - Each order tied to a specific store
DECLARE @TargetOrders INT = 200000;

-- 1. Create a temporary table of all Stores with a sequential RowNumber
SELECT StoreID, OwnerUserID, 
       ROW_NUMBER() OVER (ORDER BY StoreID) AS StoreRank
INTO #StoreRanks
FROM dbo.Stores;

DECLARE @StoreCount INT = (SELECT COUNT(*) FROM #StoreRanks);
DECLARE @TotalUserCount INT = (SELECT COUNT(*) FROM dbo.Users);

WITH Numbers AS (
    SELECT TOP (@TargetOrders)
        ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS rn
    FROM sys.all_columns a CROSS JOIN sys.all_columns b
)

INSERT INTO dbo.Orders (CustomerUserID, SellerUserID, StoreID, NumberOfItems, TotalPrice, PaymentMethod, CreatedAt)
SELECT
   (ABS(CHECKSUM(NEWID())) % @TotalUserCount) + 1, -- Random customer
    s.OwnerUserID, -- Seller is the store owner
    s.StoreID, -- The specific store
    0, 0,
    CASE (ABS(CHECKSUM(NEWID())) % 3)
    WHEN 0 THEN 'Cash' WHEN 1 THEN 'BankTransfer' ELSE 'Card'
    END,
    DATEADD(DAY, - (ABS(CHECKSUM(NEWID())) % 1000), SYSUTCDATETIME())
FROM Numbers n
-- 2. Select the StoreID based on the Order's RowNumber (rn)
JOIN #StoreRanks s ON s.StoreRank = (n.rn % @StoreCount) + 1;
GO

-- 3. Cleanup temp table
DROP TABLE #StoreRanks;
GO



INSERT INTO dbo.OrderItems (OrderID, OrderCreatedAt, ItemID, CategoryID, Quantity, PriceAtPurchase)
SELECT 
    o.OrderID,
    o.CreatedAt,
    x.ItemID,
    x.CategoryID,
    x.Quantity,
    i.Price
FROM dbo.Orders o
CROSS APPLY (
    -- Select random items that BELONG TO THIS SPECIFIC STORE
    SELECT TOP ((ABS(CHECKSUM(NEWID())) % 3) + 1)
        i2.ItemID,
        i2.CategoryID,
        Quantity = (ABS(CHECKSUM(NEWID())) % 3) + 1
    FROM dbo.Items i2
    WHERE i2.StoreID = o.StoreID -- Items must belong to the order's store
    ORDER BY NEWID()
) x
JOIN dbo.Items i ON i.ItemID = x.ItemID AND i.CategoryID = x.CategoryID; 
GO




--  Update Orders with totals
UPDATE o
SET NumberOfItems = ISNULL(x.cnt, 0),
    TotalPrice = ISNULL(x.tot, 0)


FROM dbo.Orders o
LEFT JOIN (
    SELECT OrderID,
           SUM(Quantity) AS cnt,
           SUM(Quantity * PriceAtPurchase) AS tot
    FROM dbo.OrderItems
    GROUP BY OrderID
) x ON o.OrderID = x.OrderID;
GO


--  BankDetails (assign primary banks randomly to ~30% of users)
INSERT INTO dbo.BankDetails (UserID, BankName, AccountNumber, IsPrimary)
SELECT u.UserID,
       CONCAT('Bank ', (ABS(CHECKSUM(NEWID())) % 10) + 1),
       CONCAT('ACC', RIGHT('00000000' + CAST(ABS(CHECKSUM(NEWID())) % 100000000 AS VARCHAR(8)), 8)),
       1
FROM dbo.Users u
WHERE ABS(CHECKSUM(NEWID())) % 10 < 3;
GO

-- Update stats for performance
EXEC sp_updatestats;
GO

PRINT 'LUMSMarkaz population complete. Users: 10000, Stores: 5000, Items: 800000, Orders: 200000';
GO





USE LUMSMarkaz;
GO


SELECT COUNT(*) AS UsersCount FROM dbo.Users;
SELECT COUNT(*) AS StoresCount FROM dbo.Stores;
SELECT COUNT(*) AS ItemsCount FROM dbo.Items;
SELECT COUNT(*) AS OrdersCount FROM dbo.Orders;
SELECT COUNT(*) AS OrderItemsCount FROM dbo.OrderItems;










-- Testing Queries

INSERT INTO dbo.Users (Role, FullName, Username, Email, PasswordHash, CampusID)
VALUES (
    'Student',
    'Rayed Hafeez',
    'rhafeez',
    'rayed@lums.com',
    HASHBYTES('SHA2_256', 'password123'),
    '26100363'
);

DECLARE @NewUserID BIGINT = SCOPE_IDENTITY();

--  Insert a store for the user
INSERT INTO dbo.Stores (Name, OwnerUserID)
VALUES ('Big Bless Store', @NewUserID);

DECLARE @NewStoreID BIGINT = SCOPE_IDENTITY();

-- Insert a primary bank detail for the user
INSERT INTO dbo.BankDetails (UserID, BankName, AccountNumber, IsPrimary)
VALUES (@NewUserID, 'Nayapay', '0321111111', 1);

-- Insert a sample item in the store (category 1 for simplicity)
INSERT INTO dbo.Items (CategoryID, StoreID, Name, Description, Price, PostedByUserID, Status, StockAmount)
VALUES (1, @NewStoreID, 'Big Bless Item', 'Just One Big Bless Item', 100.00, @NewUserID, 1, 10);

DECLARE @NewItemID BIGINT = SCOPE_IDENTITY();
DECLARE @NewItemCategory INT = 1;

-- Insert an order for the user buying their own item (just for testing)
INSERT INTO dbo.Orders (CustomerUserID, SellerUserID, StoreID, NumberOfItems, TotalPrice, PaymentMethod)
VALUES (@NewUserID, @NewUserID, @NewStoreID, 1, 100.00, 'Cash');

DECLARE @NewOrderID BIGINT = SCOPE_IDENTITY();
DECLARE @NewOrderCreatedAt DATETIME2 = (SELECT CreatedAt FROM dbo.Orders WHERE OrderID = @NewOrderID);

--  Insert the corresponding order item
INSERT INTO dbo.OrderItems (OrderID, OrderCreatedAt, ItemID, CategoryID, Quantity, PriceAtPurchase)
VALUES (@NewOrderID, @NewOrderCreatedAt, @NewItemID, @NewItemCategory, 1, 100.00);


-- ============================================================================
-- VERIFICATION QUERIES
-- ============================================================================

-- Verify no orders exist without valid store owners
PRINT 'Checking for data integrity violations...';
GO

-- Check 1: Ensure all orders have valid stores
SELECT COUNT(*) AS OrdersWithInvalidStore
FROM dbo.Orders o
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Stores s WHERE s.StoreID = o.StoreID
);
GO

-- Check 2: Ensure sellers own the stores they're selling from
SELECT COUNT(*) AS OrdersWhereSellerDoesntOwnStore
FROM dbo.Orders o
JOIN dbo.Stores s ON s.StoreID = o.StoreID
WHERE s.OwnerUserID != o.SellerUserID;
GO

-- Check 3: Count stores with orders (should have at least 5 for top 5)
SELECT COUNT(DISTINCT StoreID) AS StoresWithOrders
FROM dbo.Orders;
GO

PRINT 'If all counts = 0 (except StoresWithOrders), data integrity is maintained!';
GO











SELECT COUNT(DISTINCT StoreID) AS StoresWithOrders FROM dbo.Orders;

-- See the distribution of orders across stores
SELECT TOP 10 
    s.Name,
    COUNT(*) AS OrderCount,
    SUM(o.TotalPrice) AS Revenue
FROM dbo.Orders o
JOIN dbo.Stores s ON s.StoreID = o.StoreID
GROUP BY o.StoreID, s.Name
ORDER BY Revenue DESC;