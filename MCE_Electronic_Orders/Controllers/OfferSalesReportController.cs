//using ClosedXML.Excel;
//using MCE_Electronic_Orders.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Extensions.Configuration;
//using Microsoft.Extensions.Logging;
//using Oracle.ManagedDataAccess.Client;
//using System;
//using System.Collections.Generic;
//using System.Data;
//using System.IO;
//using System.Linq;

//namespace MCE_Electronic_Orders.Controllers
//{
//    public class OfferSalesReportController : Controller
//    {
//        private readonly IConfiguration _configuration;
//        private readonly ILogger<OfferSalesReportController> _logger;
//        private readonly string _connectionString;

//        public OfferSalesReportController(IConfiguration configuration, ILogger<OfferSalesReportController> logger)
//        {
//            _configuration = configuration;
//            _logger = logger;
//            _connectionString = _configuration.GetConnectionString("DefaultConnection");
//        }

//        public IActionResult Index()
//        {
//            var model = new OfferSalesReportModel();
//            return View(model);
//        }

//        [HttpPost]
//        public IActionResult GenerateReport(OfferSalesReportModel model)
//        {
//            if (!ModelState.IsValid)
//            {
//                return View("Index", model);
//            }

//            try
//            {
//                _logger.LogInformation($"Generating report for Year: {model.Year}, From: {model.FromDate}, To: {model.ToDate}");

//                // Get Market Report
//                model.MarketReports = GetMarketReport(model.Year, model.FromDate, model.ToDate);
//                _logger.LogInformation($"Market reports retrieved: {model.MarketReports.Count}");

//                // Get Company Report
//                model.CompanyReports = GetCompanyReport(model.Year, model.FromDate, model.ToDate);
//                _logger.LogInformation($"Company reports retrieved: {model.CompanyReports.Count}");

//                return View("Index", model);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error generating offer sales report");
//                ModelState.AddModelError("", "حدث خطأ أثناء إنشاء التقرير: " + ex.Message);
//                return View("Index", model);
//            }
//        }

//        // Get Market Report Data - FIXED VERSION
//        private List<MarketReportModel> GetMarketReport(int year, DateTime fromDate, DateTime toDate)
//        {
//            var marketReports = new List<MarketReportModel>();
//            OracleConnection connection = null;
//            OracleCommand command = null;
//            OracleDataReader reader = null;

//            try
//            {
//                connection = new OracleConnection(_connectionString);
//                connection.Open();

//                _logger.LogInformation("Connection opened successfully");

//                command = new OracleCommand("COMMDIV.SP_GET_OFFER_SALES_BY_MARKET", connection);
//                command.CommandType = CommandType.StoredProcedure;
//                command.CommandTimeout = 300; // زيادة Timeout إلى 5 دقائق

//                // إضافة Parameters
//                command.Parameters.Add("p_v_year", OracleDbType.Int32).Value = year;
//                command.Parameters.Add("p_from_date", OracleDbType.Date).Value = fromDate;
//                command.Parameters.Add("p_to_date", OracleDbType.Date).Value = toDate;

//                var cursorParam = command.Parameters.Add("p_cursor", OracleDbType.RefCursor);
//                cursorParam.Direction = ParameterDirection.Output;

//                _logger.LogInformation("Executing stored procedure...");

//                // Execute and get reader
//                reader = command.ExecuteReader();

//                _logger.LogInformation("Reading data...");

//                int recordCount = 0;
//                while (reader.Read())
//                {
//                    recordCount++;
//                    marketReports.Add(new MarketReportModel
//                    {
//                        MarketNo = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
//                        MarketName = reader.IsDBNull(1) ? "" : reader.GetValue(1).ToString(),
//                        TotalDifference = reader.IsDBNull(2) ? 0 : Convert.ToDecimal(reader.GetValue(2))
//                    });
//                }

//                _logger.LogInformation($"Read {recordCount} market records");

//                _logger.LogInformation($"Successfully retrieved {marketReports.Count} market reports");
//            }
//            catch (OracleException oex)
//            {
//                _logger.LogError(oex, $"Oracle Error: {oex.Message}, Code: {oex.Number}");
//                throw new Exception($"خطأ في قاعدة البيانات: {oex.Message}");
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error in GetMarketReport");
//                throw;
//            }
//            finally
//            {
//                // تنظيف الموارد بالترتيب الصحيح
//                if (reader != null && !reader.IsClosed)
//                {
//                    reader.Close();
//                    reader.Dispose();
//                }

//                if (command != null)
//                {
//                    command.Dispose();
//                }

//                if (connection != null && connection.State == ConnectionState.Open)
//                {
//                    connection.Close();
//                    connection.Dispose();
//                }

//                _logger.LogInformation("Resources cleaned up");
//            }

//            return marketReports;
//        }

//        // Get Company Report Data - FIXED VERSION
//        private List<CompanyReportModel> GetCompanyReport(int year, DateTime fromDate, DateTime toDate)
//        {
//            var companyReports = new List<CompanyReportModel>();
//            OracleConnection connection = null;
//            OracleCommand command = null;
//            OracleDataReader reader = null;

//            try
//            {
//                connection = new OracleConnection(_connectionString);
//                connection.Open();

//                _logger.LogInformation("Connection opened for company report");

//                command = new OracleCommand("COMMDIV.SP_GET_OFFER_SALES_BY_COMPANY", connection);
//                command.CommandType = CommandType.StoredProcedure;
//                command.CommandTimeout = 300;

//                command.Parameters.Add("p_v_year", OracleDbType.Int32).Value = year;
//                command.Parameters.Add("p_from_date", OracleDbType.Date).Value = fromDate;
//                command.Parameters.Add("p_to_date", OracleDbType.Date).Value = toDate;

//                var cursorParam = command.Parameters.Add("p_cursor", OracleDbType.RefCursor);
//                cursorParam.Direction = ParameterDirection.Output;

//                _logger.LogInformation("Executing company report stored procedure...");

//                reader = command.ExecuteReader();

//                _logger.LogInformation("Reading company data...");

//                while (reader.Read())
//                {
//                    companyReports.Add(new CompanyReportModel
//                    {
//                        CompanyNo = reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
//                        CompanyName = reader.IsDBNull(1) ? "" : reader.GetString(1),
//                        TotalDifference = reader.IsDBNull(2) ? 0 : reader.GetDecimal(2),
//                        CompanyShare = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3),
//                        MCEShare = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4)
//                    });
//                }

//                _logger.LogInformation($"Successfully retrieved {companyReports.Count} company reports");
//            }
//            catch (OracleException oex)
//            {
//                _logger.LogError(oex, $"Oracle Error: {oex.Message}, Code: {oex.Number}");
//                throw new Exception($"خطأ في قاعدة البيانات: {oex.Message}");
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error in GetCompanyReport");
//                throw;
//            }
//            finally
//            {
//                if (reader != null && !reader.IsClosed)
//                {
//                    reader.Close();
//                    reader.Dispose();
//                }

//                if (command != null)
//                {
//                    command.Dispose();
//                }

//                if (connection != null && connection.State == ConnectionState.Open)
//                {
//                    connection.Close();
//                    connection.Dispose();
//                }

//                _logger.LogInformation("Company report resources cleaned up");
//            }

//            return companyReports;
//        }
//        // أضف هذا Method للاختبار في Controller
//        [HttpGet]
//        public IActionResult TestProcedure()
//        {
//            var debugInfo = new System.Text.StringBuilder();

//            try
//            {
//                debugInfo.AppendLine("=== Starting Test ===");
//                debugInfo.AppendLine($"Connection String: {_connectionString.Substring(0, 50)}...");

//                using (var connection = new OracleConnection(_connectionString))
//                {
//                    debugInfo.AppendLine("Opening connection...");
//                    connection.Open();
//                    debugInfo.AppendLine($"Connection State: {connection.State}");
//                    debugInfo.AppendLine($"Oracle Version: {connection.ServerVersion}");

//                    using (var command = new OracleCommand("COMMDIV.SP_GET_OFFER_SALES_BY_MARKET", connection))
//                    {
//                        command.CommandType = CommandType.StoredProcedure;
//                        command.CommandTimeout = 300;

//                        debugInfo.AppendLine("Setting parameters...");
//                        command.Parameters.Add("p_v_year", OracleDbType.Int32).Value = 2024;
//                        command.Parameters.Add("p_from_date", OracleDbType.Date).Value = new DateTime(2024, 10, 1);
//                        command.Parameters.Add("p_to_date", OracleDbType.Date).Value = new DateTime(2024, 11, 4);

//                        var cursorParam = command.Parameters.Add("p_cursor", OracleDbType.RefCursor);
//                        cursorParam.Direction = ParameterDirection.Output;

//                        debugInfo.AppendLine("Executing stored procedure...");
//                        var startTime = DateTime.Now;

//                        using (var reader = command.ExecuteReader())
//                        {
//                            var endTime = DateTime.Now;
//                            debugInfo.AppendLine($"Execution Time: {(endTime - startTime).TotalSeconds} seconds");
//                            debugInfo.AppendLine($"Has Rows: {reader.HasRows}");
//                            debugInfo.AppendLine($"Field Count: {reader.FieldCount}");

//                            // Print column info
//                            for (int i = 0; i < reader.FieldCount; i++)
//                            {
//                                debugInfo.AppendLine($"Column {i}: {reader.GetName(i)} ({reader.GetDataTypeName(i)})");
//                            }

//                            int rowCount = 0;
//                            while (reader.Read())
//                            {
//                                rowCount++;
//                                if (rowCount <= 5) // Print first 5 rows
//                                {
//                                    debugInfo.AppendLine($"\nRow {rowCount}:");
//                                    for (int i = 0; i < reader.FieldCount; i++)
//                                    {
//                                        var value = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i).ToString();
//                                        debugInfo.AppendLine($"  [{i}] = {value}");
//                                    }
//                                }
//                            }

//                            debugInfo.AppendLine($"\nTotal Rows: {rowCount}");
//                        }
//                    }
//                }

//                debugInfo.AppendLine("=== Test Completed Successfully ===");
//            }
//            catch (Exception ex)
//            {
//                debugInfo.AppendLine($"\n=== ERROR ===");
//                debugInfo.AppendLine($"Message: {ex.Message}");
//                debugInfo.AppendLine($"Type: {ex.GetType().Name}");
//                debugInfo.AppendLine($"Stack Trace:\n{ex.StackTrace}");

//                if (ex.InnerException != null)
//                {
//                    debugInfo.AppendLine($"\nInner Exception: {ex.InnerException.Message}");
//                }
//            }

//            return Content(debugInfo.ToString(), "text/plain");
//        }

//        [HttpPost]
//        public IActionResult ExportToExcel(int year, DateTime fromDate, DateTime toDate, string reportType)
//        {
//            try
//            {
//                using (var workbook = new XLWorkbook())
//                {
//                    if (reportType == "market" || reportType == "both")
//                    {
//                        var marketReports = GetMarketReport(year, fromDate, toDate);
//                        var wsMarket = workbook.Worksheets.Add("تقرير الأسواق");

//                        wsMarket.Cell(1, 1).Value = "رقم الفرع";
//                        wsMarket.Cell(1, 2).Value = "اسم الفرع";
//                        wsMarket.Cell(1, 3).Value = "مجموع قيمة الفرق";

//                        var headerRange = wsMarket.Range(1, 1, 1, 3);
//                        headerRange.Style.Font.Bold = true;
//                        headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
//                        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

//                        int row = 2;
//                        foreach (var item in marketReports)
//                        {
//                            wsMarket.Cell(row, 1).Value = item.MarketNo;
//                            wsMarket.Cell(row, 2).Value = item.MarketName;
//                            wsMarket.Cell(row, 3).Value = item.TotalDifference;
//                            row++;
//                        }

//                        wsMarket.Cell(row, 2).Value = "المجموع الكلي";
//                        wsMarket.Cell(row, 2).Style.Font.Bold = true;
//                        wsMarket.Cell(row, 3).Value = marketReports.Sum(x => x.TotalDifference);
//                        wsMarket.Cell(row, 3).Style.Font.Bold = true;

//                        wsMarket.Columns().AdjustToContents();
//                    }

//                    if (reportType == "company" || reportType == "both")
//                    {
//                        var companyReports = GetCompanyReport(year, fromDate, toDate);
//                        var wsCompany = workbook.Worksheets.Add("تقرير الشركات");

//                        wsCompany.Cell(1, 1).Value = "رقم الشركة";
//                        wsCompany.Cell(1, 2).Value = "اسم الشركة";
//                        wsCompany.Cell(1, 3).Value = "مجموع قيمة الفرق";
//                        wsCompany.Cell(1, 4).Value = "مجموع حصة الشركة";
//                        wsCompany.Cell(1, 5).Value = "مجموع حصة MCE";

//                        var headerRange = wsCompany.Range(1, 1, 1, 5);
//                        headerRange.Style.Font.Bold = true;
//                        headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
//                        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

//                        int row = 2;
//                        foreach (var item in companyReports)
//                        {
//                            wsCompany.Cell(row, 1).Value = item.CompanyNo;
//                            wsCompany.Cell(row, 2).Value = item.CompanyName;
//                            wsCompany.Cell(row, 3).Value = item.TotalDifference;
//                            wsCompany.Cell(row, 4).Value = item.CompanyShare;
//                            wsCompany.Cell(row, 5).Value = item.MCEShare;
//                            row++;
//                        }

//                        wsCompany.Cell(row, 2).Value = "المجموع الكلي";
//                        wsCompany.Cell(row, 2).Style.Font.Bold = true;
//                        wsCompany.Cell(row, 3).Value = companyReports.Sum(x => x.TotalDifference);
//                        wsCompany.Cell(row, 4).Value = companyReports.Sum(x => x.CompanyShare);
//                        wsCompany.Cell(row, 5).Value = companyReports.Sum(x => x.MCEShare);

//                        var totalRange = wsCompany.Range(row, 3, row, 5);
//                        totalRange.Style.Font.Bold = true;

//                        wsCompany.Columns().AdjustToContents();
//                    }

//                    using (var stream = new MemoryStream())
//                    {
//                        workbook.SaveAs(stream);
//                        var content = stream.ToArray();
//                        var fileName = $"تقرير_مبيعات_العروض_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
//                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error exporting to Excel");
//                return BadRequest("حدث خطأ أثناء التصدير إلى Excel: " + ex.Message);
//            }
//        }
//    }
//}