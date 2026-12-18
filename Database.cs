using OzonWarehouseApp.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Windows.Controls;

namespace OzonWarehouseApp.Data
{
    public static class Database
    {
        private const string ConnectionString = "Data Source=warehouse.db;Version=3;";

        public static void Initialize()
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        CREATE TABLE IF NOT EXISTS Warehouses (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Name TEXT NOT NULL,
                            Address TEXT,
                            IsActive INTEGER NOT NULL DEFAULT 1
                        );
                        CREATE TABLE IF NOT EXISTS Products (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            OfferId TEXT NOT NULL UNIQUE,
                            Name TEXT NOT NULL,
                            Price REAL NOT NULL DEFAULT 0
                        );
                        CREATE TABLE IF NOT EXISTS Stocks (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            WarehouseId INTEGER NOT NULL,
                            ProductId INTEGER NOT NULL,
                            Quantity INTEGER NOT NULL DEFAULT 0,
                            Reserved INTEGER NOT NULL DEFAULT 0,
                            UNIQUE(WarehouseId, ProductId)
                        );
                        CREATE TABLE IF NOT EXISTS Orders (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            OrderNumber TEXT NOT NULL UNIQUE,
                            OrderDate TEXT NOT NULL,
                            Status TEXT NOT NULL DEFAULT 'Новый',
                            Total REAL NOT NULL DEFAULT 0
                        );
                        CREATE TABLE IF NOT EXISTS OrderItems (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            OrderId INTEGER NOT NULL,
                            ProductId INTEGER NOT NULL,
                            Quantity INTEGER NOT NULL DEFAULT 1
                        );";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "SELECT COUNT(*) FROM Warehouses";
                    long count = (long)cmd.ExecuteScalar();
                    if (count == 0) SeedDemoData(conn);
                }
            }
        }

        private static void SeedDemoData(SQLiteConnection conn)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    INSERT INTO Warehouses (Name, Address, IsActive) VALUES
                        ('Основной склад', 'ул. Складская, 1', 1),
                        ('Резервный склад', 'ул. Запасная, 5', 1),
                        ('Транзитный склад', 'пр. Логистический, 10', 0);
                    INSERT INTO Products (OfferId, Name, Price) VALUES
                        ('SKU-001', 'Наушники беспроводные', 2490),
                        ('SKU-002', 'Клавиатура механическая', 5490),
                        ('SKU-003', 'Мышь игровая', 1990),
                        ('SKU-004', 'Монитор 27 дюймов', 18990),
                        ('SKU-005', 'Веб-камера HD', 3290);
                    INSERT INTO Stocks (WarehouseId, ProductId, Quantity, Reserved) VALUES
                        (1, 1, 120, 15),
                        (1, 2, 45, 5),
                        (1, 3, 200, 30),
                        (2, 4, 12, 2),
                        (2, 5, 60, 8),
                        (1, 4, 8, 0);
                    INSERT INTO Orders (OrderNumber, OrderDate, Status, Total) VALUES
                        ('ORD-2024-001', '2024-12-01', 'Доставлен', 12450),
                        ('ORD-2024-002', '2024-12-05', 'В сборке', 5490),
                        ('ORD-2024-003', '2024-12-10', 'Новый', 3980);
                    INSERT INTO OrderItems (OrderId, ProductId, Quantity) VALUES
                        (1, 1, 5),
                        (2, 2, 1),
                        (3, 3, 2);";
                cmd.ExecuteNonQuery();
            }
        }

        // ===== СКЛАДЫ =====

        public static List<Warehouse> GetWarehouses()
        {
            var list = new List<Warehouse>();
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT Id, Name, Address, IsActive FROM Warehouses ORDER BY Id";
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new Warehouse
                            {
                                Id = r.GetInt64(0),
                                Name = r.GetString(1),
                                Address = r.IsDBNull(2) ? "" : r.GetString(2),
                                IsActive = r.GetInt64(3) == 1
                            });
                        }
                    }
                }
            }
            return list;
        }

        public static void AddWarehouse(string name, string address, bool isActive)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "INSERT INTO Warehouses (Name, Address, IsActive) VALUES (@n, @a, @i)";
                    cmd.Parameters.AddWithValue("@n", name);
                    cmd.Parameters.AddWithValue("@a", address ?? "");
                    cmd.Parameters.AddWithValue("@i", isActive ? 1 : 0);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void DeleteWarehouse(long id)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM Stocks WHERE WarehouseId = @id; DELETE FROM Warehouses WHERE Id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ===== ТОВАРЫ =====

        public static List<Product> GetProducts()
        {
            var list = new List<Product>();
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT Id, OfferId, Name, Price FROM Products ORDER BY Id";
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new Product
                            {
                                Id = r.GetInt64(0),
                                OfferId = r.GetString(1),
                                Name = r.GetString(2),
                                Price = (decimal)r.GetDouble(3)
                            });
                        }
                    }
                }
            }
            return list;
        }

        public static void AddProduct(string offerId, string name, decimal price)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "INSERT INTO Products (OfferId, Name, Price) VALUES (@o, @n, @p)";
                    cmd.Parameters.AddWithValue("@o", offerId);
                    cmd.Parameters.AddWithValue("@n", name);
                    cmd.Parameters.AddWithValue("@p", (double)price);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void DeleteProduct(long id)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM Stocks WHERE ProductId = @id; DELETE FROM Products WHERE Id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ===== ОСТАТКИ =====

        public static List<Stock> GetStocks()
        {
            var list = new List<Stock>();
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT s.Id, s.WarehouseId, s.ProductId, s.Quantity, s.Reserved,
                               w.Name, p.Name, p.OfferId
                        FROM Stocks s
                        JOIN Warehouses w ON w.Id = s.WarehouseId
                        JOIN Products p ON p.Id = s.ProductId
                        ORDER BY s.Id";
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new Stock
                            {
                                Id = r.GetInt64(0),
                                WarehouseId = r.GetInt64(1),
                                ProductId = r.GetInt64(2),
                                Quantity = r.GetInt32(3),
                                Reserved = r.GetInt32(4),
                                WarehouseName = r.GetString(5),
                                ProductName = r.GetString(6),
                                OfferId = r.GetString(7)
                            });
                        }
                    }
                }
            }
            return list;
        }

        public static void AddStock(long warehouseId, long productId, int quantity, int reserved)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        INSERT OR REPLACE INTO Stocks (WarehouseId, ProductId, Quantity, Reserved)
                        VALUES (@w, @p,
                                COALESCE((SELECT Quantity FROM Stocks WHERE WarehouseId=@w AND ProductId=@p), 0) + @q,
                                COALESCE((SELECT Reserved FROM Stocks WHERE WarehouseId=@w AND ProductId=@p), 0) + @r)";
                    cmd.Parameters.AddWithValue("@w", warehouseId);
                    cmd.Parameters.AddWithValue("@p", productId);
                    cmd.Parameters.AddWithValue("@q", quantity);
                    cmd.Parameters.AddWithValue("@r", reserved);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void UpdateStockQuantity(long stockId, int delta)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE Stocks SET Quantity = MAX(0, Quantity + @d) WHERE Id = @id";
                    cmd.Parameters.AddWithValue("@d", delta);
                    cmd.Parameters.AddWithValue("@id", stockId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void DeleteStock(long id)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM Stocks WHERE Id = @id";
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ===== СТАТИСТИКА =====

        public static List<WarehouseSummary> GetWarehouseSummaries()
        {
            var list = new List<WarehouseSummary>();
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT w.Id, w.Name, w.IsActive,
                               COUNT(s.Id) AS ProductCount,
                               COALESCE(SUM(s.Quantity), 0) AS TotalQuantity,
                               COALESCE(SUM(s.Quantity * p.Price), 0) AS TotalValue
                        FROM Warehouses w
                        LEFT JOIN Stocks s ON s.WarehouseId = w.Id
                        LEFT JOIN Products p ON p.Id = s.ProductId
                        GROUP BY w.Id
                        ORDER BY w.Id";
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new WarehouseSummary
                            {
                                WarehouseId = r.GetInt64(0),
                                WarehouseName = r.GetString(1),
                                IsActive = r.GetInt64(2) == 1,
                                ProductCount = r.GetInt32(3),
                                TotalQuantity = r.GetInt32(4),
                                TotalValue = (decimal)r.GetDouble(5)
                            });
                        }
                    }
                }
            }
            return list;
        }

        public static decimal GetTotalInventoryValue()
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT COALESCE(SUM(s.Quantity * p.Price), 0)
                        FROM Stocks s
                        JOIN Products p ON p.Id = s.ProductId";
                    object val = cmd.ExecuteScalar();
                    return val == null || val == System.DBNull.Value
                        ? 0
                        : (decimal)Convert.ToDouble(val);
                }
            }
        }

        // ===== ЗАКАЗЫ =====

        public static List<Order> GetOrders()
        {
            var list = new List<Order>();
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT o.Id, o.OrderNumber, o.OrderDate, o.Status, o.Total,
                               COALESCE(GROUP_CONCAT(p.Name || ' x' || oi.Quantity, ', '), '')
                        FROM Orders o
                        LEFT JOIN OrderItems oi ON oi.OrderId = o.Id
                        LEFT JOIN Products p ON p.Id = oi.ProductId
                        GROUP BY o.Id
                        ORDER BY o.Id DESC";
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new Order
                            {
                                Id = r.GetInt64(0),
                                OrderNumber = r.GetString(1),
                                OrderDate = r.GetString(2),
                                Status = r.GetString(3),
                                Total = (decimal)r.GetDouble(4),
                                ItemsSummary = r.IsDBNull(5) ? "" : r.GetString(5)
                            });
                        }
                    }
                }
            }
            return list;
        }

        public static void AddOrder(string orderNumber, string orderDate,
                                    string status, long productId, int quantity)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();

                decimal price = 0;
                using (var pcmd = conn.CreateCommand())
                {
                    pcmd.CommandText = "SELECT Price FROM Products WHERE Id = @id";
                    pcmd.Parameters.AddWithValue("@id", productId);
                    object val = pcmd.ExecuteScalar();
                    if (val != null && val != System.DBNull.Value)
                        price = (decimal)Convert.ToDouble(val);
                }

                decimal total = price * quantity;

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        INSERT INTO Orders (OrderNumber, OrderDate, Status, Total)
                        VALUES (@n, @d, @s, @t);
                        SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@n", orderNumber);
                    cmd.Parameters.AddWithValue("@d", orderDate);
                    cmd.Parameters.AddWithValue("@s", status);
                    cmd.Parameters.AddWithValue("@t", (double)total);
                    long orderId = (long)cmd.ExecuteScalar();

                    using (var icmd = conn.CreateCommand())
                    {
                        icmd.CommandText = @"
                            INSERT INTO OrderItems (OrderId, ProductId, Quantity)
                            VALUES (@o, @p, @q)";
                        icmd.Parameters.AddWithValue("@o", orderId);
                        icmd.Parameters.AddWithValue("@p", productId);
                        icmd.Parameters.AddWithValue("@q", quantity);
                        icmd.ExecuteNonQuery();
                    }
                }
            }
        }

        public static void UpdateOrderStatus(long orderId, string newStatus)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE Orders SET Status = @s WHERE Id = @id";
                    cmd.Parameters.AddWithValue("@s", newStatus);
                    cmd.Parameters.AddWithValue("@id", orderId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void DeleteOrder(long id)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        DELETE FROM OrderItems WHERE OrderId = @id;
                        DELETE FROM Orders WHERE Id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}