using ClosedXML.Excel;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using MCE_Electronic_Orders.Models;
using System.Linq;

namespace MCE_Electronic_Orders.Controllers
{
    public class OfferSalesReportController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<OfferSalesReportController> _logger;
        private readonly string _connectionString;

        public OfferSalesReportController(IConfiguration configuration, ILogger<OfferSalesReportController> logger)
        {
            _configuration = configuration;
            _logger = logger;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
        }

        // GET: Index
        public IActionResult Index()
        {
            var model = new OfferSalesReportModel();
            return View(model);
        }

        // POST: Generate Report
        [HttpPost]
        public IActionResult GenerateReport(OfferSalesReportModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            try
            {
                // Get Market Report
                model.MarketReports = GetMarketReport(model.Year, model.FromDate, model.ToDate);

                // Get Company Report
                model.CompanyReports = GetCompanyReport(model.Year, model.FromDate, model.ToDate);

                return View("Index", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating offer sales report");
                ModelState.AddModelError("", "حدث خطأ أثناء إنشاء التقرير: " + ex.Message);
                return View("Index", model);
            }
        }

        // Get Market Report Data
        private List<MarketReportModel> GetMarketReport(int year, DateTime fromDate, DateTime toDate)
        {
            var marketReports = new List<MarketReportModel>();

            using (var connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (var command = new OracleCommand("COMMDIV.SP_GET_OFFER_SALES_BY_MARKET", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    command.Parameters.Add("p_v_year", OracleDbType.Int32).Value = year;
                    command.Parameters.Add("p_from_date", OracleDbType.Date).Value = fromDate;
                    command.Parameters.Add("p_to_date", OracleDbType.Date).Value = toDate;
                    command.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            marketReports.Add(new MarketReportModel
                            {
                                MarketNo = reader.GetInt32(0),
                                MarketName = reader.GetString(1),
                                TotalDifference = reader.GetDecimal(2)
                            });
                        }
                    }
                }
            }

            return marketReports;
        }

        // Get Company Report Data
        private List<CompanyReportModel> GetCompanyReport(int year, DateTime fromDate, DateTime toDate)
        {
            var companyReports = new List<CompanyReportModel>();

            using (var connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (var command = new OracleCommand("COMMDIV.SP_GET_OFFER_SALES_BY_COMPANY", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    command.Parameters.Add("p_v_year", OracleDbType.Int32).Value = year;
                    command.Parameters.Add("p_from_date", OracleDbType.Date).Value = fromDate;
                    command.Parameters.Add("p_to_date", OracleDbType.Date).Value = toDate;
                    command.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            companyReports.Add(new CompanyReportModel
                            {
                                CompanyNo = reader.GetInt32(0),
                                CompanyName = reader.GetString(1),
                                TotalDifference = reader.GetDecimal(2),
                                CompanyShare = reader.GetDecimal(3),
                                MCEShare = reader.GetDecimal(4)
                            });
                        }
                    }
                }
            }

            return companyReports;
        }

        // Export to Excel
        [HttpPost]
        public IActionResult ExportToExcel(int year, DateTime fromDate, DateTime toDate, string reportType)
        {
            try
            {
                using (var workbook = new XLWorkbook())
                {
                    if (reportType == "market" || reportType == "both")
                    {
                        var marketReports = GetMarketReport(year, fromDate, toDate);
                        var wsMarket = workbook.Worksheets.Add("تقرير الأسواق");

                        // Headers
                        wsMarket.Cell(1, 1).Value = "رقم الفرع";
                        wsMarket.Cell(1, 2).Value = "اسم الفرع";
                        wsMarket.Cell(1, 3).Value = "مجموع قيمة الفرق";

                        // Style headers
                        var headerRange = wsMarket.Range(1, 1, 1, 3);
                        headerRange.Style.Font.Bold = true;
                        headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
                        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        // Data
                        int row = 2;
                        foreach (var item in marketReports)
                        {
                            wsMarket.Cell(row, 1).Value = item.MarketNo;
                            wsMarket.Cell(row, 2).Value = item.MarketName;
                            wsMarket.Cell(row, 3).Value = item.TotalDifference;
                            row++;
                        }

                        // Total
                        wsMarket.Cell(row, 2).Value = "المجموع الكلي";
                        wsMarket.Cell(row, 2).Style.Font.Bold = true;
                        wsMarket.Cell(row, 3).Value = marketReports.Sum(x => x.TotalDifference);
                        wsMarket.Cell(row, 3).Style.Font.Bold = true;

                        wsMarket.Columns().AdjustToContents();
                    }

                    if (reportType == "company" || reportType == "both")
                    {
                        var companyReports = GetCompanyReport(year, fromDate, toDate);
                        var wsCompany = workbook.Worksheets.Add("تقرير الشركات");

                        // Headers
                        wsCompany.Cell(1, 1).Value = "رقم الشركة";
                        wsCompany.Cell(1, 2).Value = "اسم الشركة";
                        wsCompany.Cell(1, 3).Value = "مجموع قيمة الفرق";
                        wsCompany.Cell(1, 4).Value = "مجموع حصة الشركة";
                        wsCompany.Cell(1, 5).Value = "مجموع حصة MCE";

                        // Style headers
                        var headerRange = wsCompany.Range(1, 1, 1, 5);
                        headerRange.Style.Font.Bold = true;
                        headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
                        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        // Data
                        int row = 2;
                        foreach (var item in companyReports)
                        {
                            wsCompany.Cell(row, 1).Value = item.CompanyNo;
                            wsCompany.Cell(row, 2).Value = item.CompanyName;
                            wsCompany.Cell(row, 3).Value = item.TotalDifference;
                            wsCompany.Cell(row, 4).Value = item.CompanyShare;
                            wsCompany.Cell(row, 5).Value = item.MCEShare;
                            row++;
                        }

                        // Totals
                        wsCompany.Cell(row, 2).Value = "المجموع الكلي";
                        wsCompany.Cell(row, 2).Style.Font.Bold = true;
                        wsCompany.Cell(row, 3).Value = companyReports.Sum(x => x.TotalDifference);
                        wsCompany.Cell(row, 4).Value = companyReports.Sum(x => x.CompanyShare);
                        wsCompany.Cell(row, 5).Value = companyReports.Sum(x => x.MCEShare);

                        var totalRange = wsCompany.Range(row, 3, row, 5);
                        totalRange.Style.Font.Bold = true;

                        wsCompany.Columns().AdjustToContents();
                    }

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        var fileName = $"تقرير_مبيعات_العروض_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting to Excel");
                return BadRequest("حدث خطأ أثناء التصدير إلى Excel");
            }
        }
    }
}