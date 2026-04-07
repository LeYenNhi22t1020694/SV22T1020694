using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020694.DataLayers.Interfaces;
using SV22T1020694.Models.Sales;

namespace SV22T1020694.DataLayers.SQLServer
{
    public class DashboardRepository : IDashboardRepository
    {
        private readonly string _connectionString;

        public DashboardRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<DashboardData> GetDashboardDataAsync()
        {
            var dashboard = new DashboardData();

            using var connection = new SqlConnection(_connectionString);

            dashboard.TotalCustomers = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Customers");
            dashboard.TotalProducts = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Products");
            dashboard.TotalOrders = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Orders");

            string sqlRevenueToday = @"
                SELECT ISNULL(SUM(od.Quantity * od.SalePrice), 0)
                FROM OrderDetails od
                JOIN Orders o ON od.OrderID = o.OrderID
                WHERE CAST(o.OrderTime AS DATE) = CAST(GETDATE() AS DATE) AND o.Status = 4";
            dashboard.TotalRevenueToday = await connection.ExecuteScalarAsync<decimal>(sqlRevenueToday);

            string sqlMonthly = @"
                SELECT MONTH(o.OrderTime) AS Month, ISNULL(SUM(od.Quantity * od.SalePrice), 0) AS Revenue
                FROM OrderDetails od
                JOIN Orders o ON od.OrderID = o.OrderID
                WHERE YEAR(o.OrderTime) = YEAR(GETDATE()) AND o.Status = 4
                GROUP BY MONTH(o.OrderTime)";
            var monthlyList = (await connection.QueryAsync<MonthlyRevenue>(sqlMonthly)).ToList();
            
            for (int i = 1; i <= 12; i++)
            {
                var monthData = monthlyList.FirstOrDefault(m => m.Month == i);
                if (monthData != null)
                {
                    dashboard.MonthlyRevenues.Add(monthData);
                }
                else
                {
                    dashboard.MonthlyRevenues.Add(new MonthlyRevenue { Month = i, Revenue = 0 });
                }
            }

            string sqlTop = @"
                SELECT TOP 5 p.ProductName, ISNULL(SUM(od.Quantity), 0) AS TotalQty
                FROM OrderDetails od
                JOIN Products p ON od.ProductID = p.ProductID
                JOIN Orders o ON od.OrderID = o.OrderID
                WHERE o.Status = 4
                GROUP BY p.ProductID, p.ProductName
                ORDER BY SUM(od.Quantity) DESC";
            dashboard.TopProducts = (await connection.QueryAsync<TopProduct>(sqlTop)).ToList();

            string sqlPending = @"
                SELECT TOP 10 o.OrderID, o.OrderTime, c.CustomerName, o.Status,
                       ISNULL((SELECT SUM(Quantity*SalePrice) FROM OrderDetails WHERE OrderID = o.OrderID), 0) AS TotalMoney
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                WHERE o.Status IN (1, 2, 3)
                ORDER BY o.OrderTime DESC";
            dashboard.PendingOrders = (await connection.QueryAsync<PendingOrder>(sqlPending)).ToList();

            return dashboard;
        }
    }
}
