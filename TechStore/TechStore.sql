-- TechStore database for MySQL / MariaDB (XAMPP + phpMyAdmin)
-- WARNING: running this script again DROPS and recreates the tables (sample data is reset).

CREATE DATABASE IF NOT EXISTS techstore CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE techstore;

DROP TABLE IF EXISTS OrderDetails;
DROP TABLE IF EXISTS Inventory;
DROP TABLE IF EXISTS Orders;
DROP TABLE IF EXISTS Products;
DROP TABLE IF EXISTS Customers;
DROP TABLE IF EXISTS Suppliers;

-- 1. Suppliers
CREATE TABLE Suppliers (
    SupplierID INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(100) NOT NULL,
    ContactName VARCHAR(50),
    Phone VARCHAR(20),
    Address VARCHAR(200)
) ENGINE=InnoDB;

-- 2. Customers
CREATE TABLE Customers (
    CustomerID INT AUTO_INCREMENT PRIMARY KEY,
    FirstName VARCHAR(50) NOT NULL,
    LastName VARCHAR(50) NOT NULL,
    Email VARCHAR(100) NOT NULL UNIQUE,
    Phone VARCHAR(20) NOT NULL,
    Address VARCHAR(200),
    RegistrationDate DATE DEFAULT (CURRENT_DATE)
) ENGINE=InnoDB;

-- 3. Products
CREATE TABLE Products (
    ProductID INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(100) NOT NULL,
    Category VARCHAR(50) NOT NULL,
    Price DECIMAL(10,2) NOT NULL,
    StockQuantity INT NOT NULL,
    SupplierID INT NOT NULL,
    FOREIGN KEY (SupplierID) REFERENCES Suppliers(SupplierID)
) ENGINE=InnoDB;

-- 4. Orders
CREATE TABLE Orders (
    OrderID INT AUTO_INCREMENT PRIMARY KEY,
    CustomerID INT NOT NULL,
    OrderDate DATE DEFAULT (CURRENT_DATE),
    TotalAmount DECIMAL(10,2) NOT NULL,
    OrderStatus VARCHAR(20) DEFAULT 'Pending',
    FOREIGN KEY (CustomerID) REFERENCES Customers(CustomerID)
) ENGINE=InnoDB;

-- 5. OrderDetails
CREATE TABLE OrderDetails (
    OrderDetailID INT AUTO_INCREMENT PRIMARY KEY,
    OrderID INT NOT NULL,
    ProductID INT NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(10,2) NOT NULL,
    TotalPrice DECIMAL(10,2) AS (Quantity * UnitPrice) STORED,
    FOREIGN KEY (OrderID) REFERENCES Orders(OrderID),
    FOREIGN KEY (ProductID) REFERENCES Products(ProductID)
) ENGINE=InnoDB;

-- 6. Inventory
CREATE TABLE Inventory (
    ProductID INT PRIMARY KEY,
    CurrentStock INT NOT NULL,
    ReorderLevel INT NOT NULL,
    LastRestocked DATE,
    FOREIGN KEY (ProductID) REFERENCES Products(ProductID) ON DELETE CASCADE
) ENGINE=InnoDB;

-- Sample data
INSERT INTO Suppliers (Name, ContactName, Phone, Address) VALUES
('TechSource Inc.', 'Alice Brown', '555-111-2222', '101 Supplier Ln, NY'),
('AccessoryHub', 'Bob Carter', '555-333-4444', '202 Warehouse St, CA'),
('MobileMasters', 'Charlie Davis', '555-777-8888', '303 Mobile Blvd, TX');

INSERT INTO Products (Name, Category, Price, StockQuantity, SupplierID) VALUES
('Laptop', 'Electronics', 899.99, 50, 1),
('Gaming Mouse', 'Accessories', 49.99, 120, 2),
('Smartphone', 'Electronics', 699.99, 80, 3),
('Mechanical Keyboard', 'Accessories', 79.99, 200, 2),
('LED Monitor', 'Electronics', 199.99, 35, 1);

INSERT INTO Customers (FirstName, LastName, Email, Phone, Address, RegistrationDate) VALUES
('John', 'Doe', 'john.doe@gmail.com', '555-123-4567', '123 Tech Ave, NY', '2024-12-15'),
('Jane', 'Smith', 'jane.smith@gmail.com', '555-987-6543', '456 Silicon St, CA', '2024-11-20'),
('Emily', 'Johnson', 'emily.johnson@gmail.com', '555-555-5555', '789 Hardware Blvd, TX', '2024-10-30');

INSERT INTO Orders (CustomerID, OrderDate, TotalAmount, OrderStatus) VALUES
(1, '2025-01-10', 1179.97, 'Completed'),
(2, '2025-01-15', 749.98, 'Pending'),
(3, '2025-01-18', 49.99, 'Shipped');

INSERT INTO OrderDetails (OrderID, ProductID, Quantity, UnitPrice) VALUES
(1, 1, 1, 899.99),
(1, 5, 1, 199.99),
(1, 4, 1, 79.99),
(2, 3, 1, 699.99),
(2, 2, 1, 49.99),
(3, 2, 1, 49.99);

INSERT INTO Inventory (ProductID, CurrentStock, ReorderLevel, LastRestocked) VALUES
(1, 50, 20, '2024-12-25'),
(2, 120, 50, '2025-01-05'),
(3, 80, 30, '2024-12-30'),
(4, 200, 80, '2025-01-10'),
(5, 35, 15, '2024-12-20');
