using System;
using System.IO;
using System.Threading.Tasks;
using eAutoShop.Model.Exceptions;
using eAutoShop.Model.Request;
using eAutoShop.Model.Utilities;
using eAutoShop.Services.Database;
using eAutoShop.Services.Interfaces;
using eAutoShop.Services.Services.eAutoShop.Services.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace eAutoShop.Services.Services
{
    public class ReportService : IReportService
    {
        private readonly AutoShopContext _context;
        private readonly RabbitMQService _rabbitMQService;
        private readonly string _sharedVolumePath;

        public ReportService(AutoShopContext context,RabbitMQService rabbitMQService, IConfiguration configuration)
        {
            _context = context;
            _rabbitMQService = rabbitMQService;
            _sharedVolumePath = configuration["REPORTS_PATH"] ?? "Reports";

            Directory.CreateDirectory(_sharedVolumePath);
        }

        public async Task GenerateProductReport(ProductReportRequest request)
        {
            await ValidateProductReportRequest(request);
            await _rabbitMQService.SendReportGenerationRequest(request);
        }

        public Task<byte[]> GetProductReport(int userId, Guid reportId)
        {
            return GetReportFile(userId, reportId, "product_report.csv");
        }

        public async Task GenerateTopSellingProductsReport(ProductReportRequest request)
        {
            await ValidateProductReportRequest(request);
            await _rabbitMQService.SendTopSellingProductsReportRequest(request);
        }

        public Task<byte[]> GetTopSellingProductsReport(int userId, Guid reportId)
        {
            return GetReportFile(userId, reportId, "top_selling_products_report.csv");
        }

        public async Task GenerateSalesByCategoryReport(ReportRequest request)
        {
            ValidateDateRange(request);
            await _rabbitMQService.SendSalesByCategoryReportRequest(request);
        }

        public Task<byte[]> GetSalesByCategoryReport(int userId, Guid reportId)
        {
            return GetReportFile(userId, reportId, "sales_by_category_report.csv");
        }

        public async Task GenerateMonthlyRevenueReport(ReportRequest request)
        {
            ValidateDateRange(request);
            await _rabbitMQService.SendMonthlyRevenueReportRequest(request);
        }

        public Task<byte[]> GetMonthlyRevenueReport(int userId, Guid reportId)
        {
            return GetReportFile(userId, reportId, "monthly_revenue_report.csv");
        }

        public async Task GenerateTopCustomersReport(ReportRequest request)
        {
            ValidateDateRange(request);
            await _rabbitMQService.SendTopCustomersReportRequest(request);
        }

        public Task<byte[]> GetTopCustomersReport(int userId, Guid reportId)
        {
            return GetReportFile(userId, reportId, "top_customers_report.csv");
        }

        private async Task<byte[]> GetReportFile(int userId, Guid reportId, string fileName)
        {
            if (reportId == Guid.Empty)
            {
                return Array.Empty<byte>();
            }

            var filePath = ReportFilePath.Build(
                _sharedVolumePath, userId, reportId, fileName);

            try
            {
                return await File.ReadAllBytesAsync(filePath);
            }
            catch (FileNotFoundException)
            {
                return Array.Empty<byte>();
            }
            catch (DirectoryNotFoundException)
            {
                return Array.Empty<byte>();
            }
        }

        private static void ValidateDateRange(ReportRequest request)
        {
            if (request.StartDate.HasValue &&
                request.EndDate.HasValue &&
                request.StartDate.Value > request.EndDate.Value)
            {
                throw new UserException("Start date cannot be after end date.");
            }
        }

        private async Task ValidateProductReportRequest(ProductReportRequest request)
        {
            ValidateDateRange(request);

            if (request.ProductId is int productId &&
                !await _context.Products.AnyAsync(x => x.Id == productId))
            {
                throw new UserException("Selected product doesn't exist.");
            }

            if (request.ProductCategoryId is int categoryId &&
                !await _context.ProductCategories.AnyAsync(x => x.Id == categoryId))
            {
                throw new UserException("Selected product category doesn't exist.");
            }
        }
    }
}