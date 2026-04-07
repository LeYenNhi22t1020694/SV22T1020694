using SV22T1020694.DataLayers.Interfaces;
using SV22T1020694.DataLayers.SQLServer;
using SV22T1020694.Models.Sales;

namespace SV22T1020694.BusinessLayers
{
    public static class ReportDataService
    {
        private static readonly IDashboardRepository dashboardDB;

        static ReportDataService()
        {
            dashboardDB = new DashboardRepository(Configuration.ConnectionString);
        }

        public static async Task<DashboardData> GetDashboardDataAsync()
        {
            return await dashboardDB.GetDashboardDataAsync();
        }
    }
}
