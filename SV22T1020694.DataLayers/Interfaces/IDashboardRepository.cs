using SV22T1020694.Models.Sales;

namespace SV22T1020694.DataLayers.Interfaces
{
    public interface IDashboardRepository
    {
        Task<DashboardData> GetDashboardDataAsync();
    }
}
