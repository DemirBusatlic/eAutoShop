using System;
using System.Security.Claims;
using System.Threading.Tasks;
using eAutoShop.Model.Exceptions;
using eAutoShop.Model.Request;
using eAutoShop.Services.Helpers;
using eAutoShop.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eAutoShop.Api.Controllers
{
    [Authorize(Roles = UserRoles.Manager + "," + UserRoles.Salesperson + "," + UserRoles.Technician)]
    [ApiController]
    [Route("[controller]")]
    public class ReportController : ControllerBase
    {
        private readonly IReportService _reportService;

        public ReportController(IReportService reportService)
        {
            _reportService = reportService;
        }

        [HttpPost("GenerateProductReport")]
        public async Task<IActionResult> GenerateProductReport([FromBody] ProductReportRequest request)
        {
            SetUserData(request);
            await _reportService.GenerateProductReport(request);

            return Ok(new { reportId = request.ReportId });
        }

        [HttpGet("GetProductReport")]
        public async Task<IActionResult> GetProductReport([FromQuery] Guid reportId)
        {
            var report = await _reportService.GetProductReport(GetRequiredUserId(), reportId);

            return ReportFile(report, "product_report.csv");
        }

        [HttpPost("GenerateTopSellingProductsReport")]
        public async Task<IActionResult> GenerateTopSellingProductsReport([FromBody] ProductReportRequest request)
        {
            SetUserData(request);
            await _reportService.GenerateTopSellingProductsReport(request);

            return Ok(new { reportId = request.ReportId });
        }

        [HttpGet("GetTopSellingProductsReport")]
        public async Task<IActionResult> GetTopSellingProductsReport([FromQuery] Guid reportId)
        {
            var report = await _reportService.GetTopSellingProductsReport(GetRequiredUserId(), reportId);

            return ReportFile(report, "top_selling_products_report.csv");
        }

        [HttpPost("GenerateSalesByCategoryReport")]
        public async Task<IActionResult> GenerateSalesByCategoryReport([FromBody] ReportRequest request)
        {
            SetUserData(request);
            await _reportService.GenerateSalesByCategoryReport(request);

            return Ok(new { reportId = request.ReportId });
        }

        [HttpGet("GetSalesByCategoryReport")]
        public async Task<IActionResult> GetSalesByCategoryReport([FromQuery] Guid reportId)
        {
            var report = await _reportService.GetSalesByCategoryReport(
                GetRequiredUserId(), reportId);

            return ReportFile(report, "sales_by_category_report.csv");
        }

        [HttpPost("GenerateMonthlyRevenueReport")]
        public async Task<IActionResult> GenerateMonthlyRevenueReport([FromBody] ReportRequest request)
        {
            SetUserData(request);
            await _reportService.GenerateMonthlyRevenueReport(request);

            return Ok(new { reportId = request.ReportId });
        }

        [HttpGet("GetMonthlyRevenueReport")]
        public async Task<IActionResult> GetMonthlyRevenueReport([FromQuery] Guid reportId)
        {
            var report = await _reportService.GetMonthlyRevenueReport(
                GetRequiredUserId(), reportId);

            return ReportFile(report, "monthly_revenue_report.csv");
        }

        [HttpPost("GenerateTopCustomersReport")]
        public async Task<IActionResult> GenerateTopCustomersReport([FromBody] ReportRequest request)
        {
            SetUserData(request);
            await _reportService.GenerateTopCustomersReport(request);

            return Ok(new { reportId = request.ReportId });
        }

        [HttpGet("GetTopCustomersReport")]
        public async Task<IActionResult> GetTopCustomersReport([FromQuery] Guid reportId)
        {
            var report = await _reportService.GetTopCustomersReport(GetRequiredUserId(), reportId);

            return ReportFile(report, "top_customers_report.csv");
        }

        private IActionResult ReportFile(byte[] report, string fileName)
        {
            if (report.Length == 0)
            {
                return NotFound();
            }

            return File(report, "text/csv", fileName);
        }

        private int GetRequiredUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(claim, out var userId) || userId <= 0)
            {
                throw new UserException("Invalid user token.");
            }

            return userId;
        }

        private void SetUserData(ReportRequest request)
        {
            request.RequestedByUserId = GetRequiredUserId();
            request.ReportId = Guid.NewGuid();
            request.Username = User.FindFirstValue(ClaimTypes.Name);
            request.Role = User.FindFirstValue(ClaimTypes.Role);
        }
    }
}