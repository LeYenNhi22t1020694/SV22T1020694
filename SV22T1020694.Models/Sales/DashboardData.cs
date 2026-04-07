namespace SV22T1020694.Models.Sales
{
    public class DashboardData
    {
        public decimal TotalRevenueToday { get; set; }
        public int TotalOrders { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalProducts { get; set; }

        public List<MonthlyRevenue> MonthlyRevenues { get; set; } = new List<MonthlyRevenue>();
        public List<TopProduct> TopProducts { get; set; } = new List<TopProduct>();
        public List<PendingOrder> PendingOrders { get; set; } = new List<PendingOrder>();
    }

    public class MonthlyRevenue
    {
        public int Month { get; set; }
        public decimal Revenue { get; set; }
    }

    public class TopProduct
    {
        public string ProductName { get; set; } = "";
        public int TotalQty { get; set; }
    }

    public class PendingOrder
    {
        public int OrderID { get; set; }
        public string CustomerName { get; set; } = "";
        public DateTime OrderTime { get; set; }
        public decimal TotalMoney { get; set; }
        public int Status { get; set; }
    }
}
