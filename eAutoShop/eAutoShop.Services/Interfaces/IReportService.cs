using eAutoShop.Model.Request;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eAutoShop.Services.Interfaces
{
    public interface IReportService
    {
        Task GenerateProductReport(ProductReportRequest request);
        Task<byte[]> GetProductReport(int userId, Guid reportId);

        Task GenerateTopSellingProductsReport(ProductReportRequest request);
        Task<byte[]> GetTopSellingProductsReport(int userId, Guid reportId);

        Task GenerateSalesByCategoryReport(ReportRequest request);
        Task<byte[]> GetSalesByCategoryReport(int userId, Guid reportId);

        Task GenerateMonthlyRevenueReport(ReportRequest request);
        Task<byte[]> GetMonthlyRevenueReport(int userId, Guid reportId);

        Task GenerateTopCustomersReport(ReportRequest request);
        Task<byte[]> GetTopCustomersReport(int userId, Guid reportId);
    }
}
