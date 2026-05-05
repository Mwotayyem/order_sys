using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    public class OfferItemSalesAnalysisController : Controller
    {
        private readonly string _connectionString;
        private readonly ILogger<OfferItemSalesAnalysisController> _logger;

        public OfferItemSalesAnalysisController(IConfiguration configuration, ILogger<OfferItemSalesAnalysisController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var marketHelper = new MarketHelper(_connectionString, _logger);
            var markets = await marketHelper.GetMarketsAsync();
            var companies = await GetCompaniesAsync();

            var model = new OfferItemSalesAnalysisSearchModel
            {
                Year = DateTime.Now.Year,
                FromDate = DateTime.Now.AddDays(-30).ToString("dd/MM/yyyy"),
                ToDate = DateTime.Now.ToString("dd/MM/yyyy"),
                Markets = markets,
                Companies = companies
            };
            return View(model);
        }

        private async Task<List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>> GetCompaniesAsync()
        {
            var companies = new List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>();
            
            try
            {
                using (var conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var cmd = new OracleCommand(@"
                        SELECT COMP_CODE, COMP_NAME 
                        FROM COMMDIV.COMPANIES 
                        WHERE COMP_STATUS = 1 
                        ORDER BY COMP_NAME", conn);
                    
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            companies.Add(new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                            {
                                Value = reader["COMP_CODE"].ToString(),
                                Text = reader["COMP_NAME"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving companies");
            }
            
            return companies;
        }

        [HttpPost]
        public async Task<IActionResult> GetReportData([FromBody] OfferItemSalesAnalysisSearchModel searchModel)
        {
            if (searchModel == null) return BadRequest("Invalid search parameters.");

            try
            {
                var rawItems = await FetchDataFromSp(searchModel);

                if (searchModel.CompanyId.HasValue && searchModel.CompanyId.Value > 0)
                {
                    rawItems = rawItems.Where(x => x.CompanyNo == searchModel.CompanyId.Value).ToList();
                }

                // Apply multi-select company filter
                if (searchModel.CompanyNos != null && searchModel.CompanyNos.Any())
                {
                    rawItems = rawItems.Where(x => searchModel.CompanyNos.Contains(x.CompanyNo)).ToList();
                }

                // Aggregate Items into Offers
                var aggregatedOffers = rawItems
                    .GroupBy(x => new { x.OfferId, x.BranchNo })
                    .Select(g => 
                    {
                        var first = g.First();
                        var offer = new OfferItemSalesAnalysisViewModel
                        {
                            BranchNo = first.BranchNo,
                            MarketName = first.MarketName,
                            OfferId = first.OfferId,
                            OfferDesc = first.OfferDesc,
                            CompanyNo = first.CompanyNo,
                            CompanyName = first.CompanyName,
                            OfferStartDate = first.OfferStartDate,
                            OfferEndDate = first.OfferEndDate,
                            FirstSaleDate = g.Min(i => i.FirstSaleDate),
                            LastSaleDate = g.Max(i => i.LastSaleDate),
                            
                            Quantity = g.Sum(i => i.Quantity),
                            // Market View Return Value logic: (Sum(ItemQty) * (CurrPrice - OfferPrice))
                            // This matches the SP's "ReturnValue" calculation logic which was per item.
                            ReturnValue = g.Sum(i => i.ReturnValue),
                            CompanyShare = g.Sum(i => i.CompanyShare),
                            MceShare = g.Sum(i => i.MceShare),
                        };

                        // Logic for Statuses
                        // 1. Offer Status (Time Based)
                        if (offer.OfferEndDate.HasValue && offer.OfferEndDate.Value.Date >= DateTime.Now.Date)
                            offer.OfferStatus = "نشط";
                        else
                            offer.OfferStatus = "منتهي";

                        // 2. Sales Status (Transaction Based)
                        if (offer.OfferEndDate.HasValue && offer.LastSaleDate.HasValue && offer.LastSaleDate.Value.Date > offer.OfferEndDate.Value.Date)
                            offer.SalesStatus = "بيع بعد انتهاء العرض";
                        else
                            offer.SalesStatus = "طبيعي";

                        return offer;
                    })
                    .ToList();


                var dashboard = new OfferSalesDashboardViewModel();
                dashboard.AllOffers = aggregatedOffers;

                // Stats
                dashboard.TotalOffers = aggregatedOffers.Count;
                dashboard.ActiveOffersCount = aggregatedOffers.Count(x => x.OfferStatus == "نشط");
                dashboard.EndedOffersCount = aggregatedOffers.Count(x => x.OfferStatus == "منتهي");

                dashboard.TotalReturn = rawItems.Sum(x => x.ReturnValue); // المجموع الكلي الخام مباشرة من البروسيجر لضمان المطابقة

                // Market Groups (For Market View Table Grouping)
                dashboard.MarketGroups = aggregatedOffers
                    .GroupBy(x => x.MarketName)
                    .Select(g => new MarketGroup 
                    { 
                        MarketName = g.Key, 
                        Offers = g.OrderBy(o => o.OfferId).ToList() 
                    })
                    .OrderBy(m => m.MarketName)
                    .ToList();

                // Market Summaries (Bottom Table) - الحساب من البيانات الخام مباشرة
                dashboard.MarketSummaries = rawItems
                    .GroupBy(x => x.MarketName)
                    .Select(g => new MarketSummary
                    {
                        MarketName = g.Key,
                        OfferCount = g.Select(x => x.OfferId).Distinct().Count(),
                        TotalReturn = g.Sum(x => x.ReturnValue)
                    }).ToList();

                // Company Summaries - الحساب من البيانات الخام مباشرة
                dashboard.CompanySummaries = rawItems
                    .GroupBy(x => new { x.CompanyNo, x.CompanyName })
                    .Select(g => new CompanySummary
                    {
                        CompanyNo = g.Key.CompanyNo,
                        CompanyName = g.Key.CompanyName,
                        OfferCount = g.Select(x => x.OfferId).Distinct().Count(),
                        TotalQuantity = g.Sum(x => x.Quantity),
                        TotalCompanyShare = g.Sum(x => x.CompanyShare),
                        TotalMceShare = g.Sum(x => x.MceShare),
                        TotalReturn = g.Sum(x => x.ReturnValue), 
                        CompanyOffers = aggregatedOffers.Where(o => o.CompanyNo == g.Key.CompanyNo && o.CompanyName == g.Key.CompanyName).OrderBy(o => o.OfferId).ToList()
                    })
                    .OrderBy(c => c.CompanyName)
                    .ToList();

                // Global Summary
                dashboard.GlobalSummary = new GlobalSummary
                {
                    MarketCount = dashboard.MarketSummaries.Count,
                    OfferCount = dashboard.TotalOffers,
                    TotalReturn = dashboard.TotalReturn
                };

                // Late Offers for Warning Table
                dashboard.LateOffers = aggregatedOffers.Where(x => x.SalesStatus == "بيع بعد انتهاء العرض").ToList();

                ViewBag.ReportType = searchModel.ReportType;
                
                if (searchModel.ReportType == 4)
                    return PartialView("_DashboardMarketSummary", dashboard);
                else if (searchModel.ReportType == 3)
                    return PartialView("_DashboardCompany", dashboard);
                else
                    return PartialView("_DashboardMarket", dashboard);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching offer item analysis data.");
                return StatusCode(500, "Error: " + ex.Message);
            }
        }

        [HttpPost]
        public async Task<IActionResult> GetOfferDetails([FromBody] OfferItemSalesAnalysisSearchModel searchModel)
        {
            // Just Filter the SP by OfferId. The SP returns Items.
            if (!searchModel.OfferId.HasValue || searchModel.OfferId <= 0) return BadRequest("Offer Id Required");
            
            // Calls the same SP, but with Offer ID logic to get items for specific offer
            var list = await FetchDataFromSp(searchModel);
            return PartialView("_RowDetails_Items", list);
        }

        [HttpPost]
        public async Task<IActionResult> GetCompanyOffers([FromBody] OfferItemSalesAnalysisSearchModel searchModel)
        {
             return BadRequest("Client side toggle used.");
        }

        private async Task<List<OfferItemSalesAnalysisViewModel>> FetchDataFromSp(OfferItemSalesAnalysisSearchModel searchModel)
        {
             var results = new List<OfferItemSalesAnalysisViewModel>();
             using (var connection = new OracleConnection(_connectionString))
             {
                await connection.OpenAsync();
                using (var command = new OracleCommand("GET_OFFER_SALES_ANALYSIS", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.BindByName = true;
                    command.Parameters.Add("P_YEAR", OracleDbType.Int32).Value = searchModel.Year;
                    
                    string branchList = null;
                    if (searchModel.BranchNos != null && searchModel.BranchNos.Any())
                    {
                        branchList = string.Join(",", searchModel.BranchNos);
                    }
                    else if (searchModel.BranchNo.HasValue)
                    {
                        branchList = searchModel.BranchNo.Value.ToString();
                    }

                    command.Parameters.Add("P_BRANCH", OracleDbType.Varchar2).Value = (object)branchList ?? DBNull.Value;
                    command.Parameters.Add("P_FROM_DATE", OracleDbType.Varchar2).Value = searchModel.FromDate;
                    command.Parameters.Add("P_TO_DATE", OracleDbType.Varchar2).Value = searchModel.ToDate;
                    command.Parameters.Add("P_OFFER_ID", OracleDbType.Int32).Value = (searchModel.OfferId.HasValue && searchModel.OfferId.Value > 0) ? searchModel.OfferId.Value : (object)DBNull.Value;
                    command.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new OfferItemSalesAnalysisViewModel();
                            var errs = new System.Text.StringBuilder();

                            try 
                            {
                                // 1. Read Identifiers FIRST so they are available even if later fields fail
                                row.ItemNo = SafeGetString(reader, "ItemNo", errs);
                                row.ItemName = SafeGetString(reader, "ItemName", errs);
                                row.BranchNo = SafeGetInt(reader, "Branchno", errs);
                                row.MarketName = SafeGetString(reader, "MarketName", errs);
                                row.OfferId = SafeGetInt(reader, "OfferId", errs);
                                row.OfferDesc = SafeGetString(reader, "OfferDesc", errs);

                                // 2. Read Numeric Data
                                row.OriginalPrice = SafeGetDecimal(reader, "OriginalPrice", errs);
                                row.OfferPrice = SafeGetDecimal(reader, "OfferPrice", errs);
                                
                                row.CompanyNo = SafeGetInt(reader, "CompanyNo", errs);
                                row.CompanyName = SafeGetString(reader, "CompanyName", errs);
                                
                                row.Quantity = SafeGetDecimal(reader, "Quantity", errs);
                                row.ReturnValue = SafeGetDecimal(reader, "ReturnValue", errs);
                                row.CompanyShare = SafeGetDecimal(reader, "CompanyShare", errs);
                                row.MceShare = SafeGetDecimal(reader, "MceShare", errs);
                                
                                // 3. Read Dates
                                row.OfferStartDate = SafeGetDate(reader, "OfferStartDate", errs);
                                row.OfferEndDate = SafeGetDate(reader, "OfferEndDate", errs);
                                row.FirstSaleDate = SafeGetDate(reader, "FirstSaleDate", errs);
                                row.LastSaleDate = SafeGetDate(reader, "LastSaleDate", errs);

                                // If any errors occurred, append to ItemName for visibility
                                if (errs.Length > 0)
                                {
                                    row.ItemName += $" [تنبيه: {errs.ToString()}]";
                                }
                                
                                results.Add(row);
                            }
                            catch (Exception ex)
                            {
                                // Fallback for catastrophic row failure - Preserve what we can
                                row.ItemName += $" [خطأ في السطر: {ex.Message}]";
                                results.Add(row);
                            }
                        }
                    }
                }
             }
             return results;
        }

        // --- Safe Conversion Helpers with Error Logging ---
        private int SafeGetInt(System.Data.Common.DbDataReader reader, string colName, System.Text.StringBuilder errs)
        {
            try
            {
                var val = reader[colName];
                if (val == null || val == DBNull.Value) return 0;
                return Convert.ToInt32(val);
            }
            catch (Exception ex) 
            { 
                errs.Append($"{colName}: {ex.Message}; ");
                return 0; 
            }
        }

        private decimal SafeGetDecimal(System.Data.Common.DbDataReader reader, string colName, System.Text.StringBuilder errs)
        {
            try
            {
                var val = reader[colName];
                if (val == null || val == DBNull.Value) return 0;
                return Convert.ToDecimal(val);
            }
            catch (Exception ex) 
            { 
                errs.Append($"{colName}: {ex.Message}; ");
                return 0; 
            }
        }

        private string SafeGetString(System.Data.Common.DbDataReader reader, string colName, System.Text.StringBuilder errs)
        {
            try
            {
                var val = reader[colName];
                if (val == null || val == DBNull.Value) return "-";
                return val.ToString();
            }
            catch (Exception ex) 
            { 
                errs.Append($"{colName}: {ex.Message}; ");
                return "-"; 
            }
        }

        private DateTime? SafeGetDate(System.Data.Common.DbDataReader reader, string colName, System.Text.StringBuilder errs)
        {
            try
            {
                var val = reader[colName];
                if (val == null || val == DBNull.Value) return null;
                return Convert.ToDateTime(val);
            }
            catch (Exception ex) 
            { 
                errs.Append($"{colName}: {ex.Message}; ");
                return null; 
            }
        }

        [HttpPost]
        public async Task<IActionResult> ExportToExcel(OfferItemSalesAnalysisSearchModel searchModel)
        {
            if (searchModel == null) return BadRequest("Invalid parameters");

            try
            {
                var fileName = $"OfferItemSalesAnalysis_{DateTime.Now:yyyyMMdd}.csv";
                var bom = new byte[] { 0xEF, 0xBB, 0xBF };

                Response.ContentType = "text/csv; charset=utf-8";
                Response.Headers["Content-Disposition"] = $"attachment; filename=\"{fileName}\"";
                Response.Headers["Cache-Control"] = "no-cache";
                Response.Cookies.Append("OfferItemSalesDownloadToken", "done",
                    new Microsoft.AspNetCore.Http.CookieOptions { HttpOnly = false, Path = "/" });

                await Response.Body.WriteAsync(bom, 0, bom.Length);

                using (var writer = new System.IO.StreamWriter(Response.Body,
                    new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                    bufferSize: 65536,
                    leaveOpen: true))
                {
                    // Header (Arabic)
                    await writer.WriteLineAsync(
                        "السوق,رقم العرض,وصف العرض,رقم المادة,اسم المادة,السعر,الشركة," +
                        "الكمية,المرتجع,حصة الشركة,حصة المؤسسة,بداية العرض,نهاية العرض");

                    using (var connection = new OracleConnection(_connectionString))
                    {
                        await connection.OpenAsync();
                        using (var command = new OracleCommand("GET_OFFER_SALES_ANALYSIS", connection))
                        {
                            command.CommandType = CommandType.StoredProcedure;
                            command.BindByName = true;
                            command.CommandTimeout = 300; // 5 minutes timeout for large data

                            command.Parameters.Add("P_YEAR", OracleDbType.Int32).Value = searchModel.Year;

                            string branchList = null;
                            if (searchModel.BranchNos != null && searchModel.BranchNos.Any())
                            {
                                branchList = string.Join(",", searchModel.BranchNos);
                            }
                            else if (searchModel.BranchNo.HasValue)
                            {
                                branchList = searchModel.BranchNo.Value.ToString();
                            }

                            command.Parameters.Add("P_BRANCH", OracleDbType.Varchar2).Value = (object)branchList ?? DBNull.Value;
                            command.Parameters.Add("P_FROM_DATE", OracleDbType.Varchar2).Value = searchModel.FromDate;
                            command.Parameters.Add("P_TO_DATE", OracleDbType.Varchar2).Value = searchModel.ToDate;
                            command.Parameters.Add("P_OFFER_ID", OracleDbType.Int32).Value = (searchModel.OfferId.HasValue && searchModel.OfferId.Value > 0) ? searchModel.OfferId.Value : (object)DBNull.Value;
                            command.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                            using (var reader = await command.ExecuteReaderAsync())
                            {
                                // ✅ Control Oracle FetchSize to prevent OutOfMemoryException
                                // Default FetchSize loads huge chunks; limit to ~32KB per fetch
                                if (reader is Oracle.ManagedDataAccess.Client.OracleDataReader oraReader)
                                {
                                    oraReader.FetchSize = 1024 * 32; // 32 KB per fetch batch
                                }

                                var errs = new System.Text.StringBuilder();
                                while (await reader.ReadAsync())
                                {
                                    errs.Clear();
                                    
                                    // Row-by-row filtering to save memory
                                    int companyNo = SafeGetInt(reader, "CompanyNo", errs);
                                    
                                    if (searchModel.CompanyId.HasValue && searchModel.CompanyId.Value > 0)
                                    {
                                        if (companyNo != searchModel.CompanyId.Value) continue;
                                    }

                                    if (searchModel.CompanyNos != null && searchModel.CompanyNos.Any())
                                    {
                                        if (!searchModel.CompanyNos.Contains(companyNo)) continue;
                                    }

                                    // Map data (Minimal mapping, just for export)
                                    var marketName = SafeGetString(reader, "MarketName", errs);
                                    var offerId = SafeGetInt(reader, "OfferId", errs);
                                    var offerDesc = SafeGetString(reader, "OfferDesc", errs);
                                    var itemNo = SafeGetString(reader, "ItemNo", errs);
                                    var itemName = SafeGetString(reader, "ItemName", errs);
                                    var offerPrice = SafeGetDecimal(reader, "OfferPrice", errs);
                                    var companyName = SafeGetString(reader, "CompanyName", errs);
                                    var quantity = SafeGetDecimal(reader, "Quantity", errs);
                                    var returnValue = SafeGetDecimal(reader, "ReturnValue", errs);
                                    var companyShare = SafeGetDecimal(reader, "CompanyShare", errs);
                                    var mceShare = SafeGetDecimal(reader, "MceShare", errs);
                                    var offerStartDate = SafeGetDate(reader, "OfferStartDate", errs);
                                    var offerEndDate = SafeGetDate(reader, "OfferEndDate", errs);

                                    var line = string.Join(",", new[]
                                    {
                                        CsvEscape(marketName),
                                        CsvEscape(offerId.ToString()),
                                        CsvEscape(offerDesc),
                                        CsvEscape(itemNo ?? "-"),
                                        CsvEscape(itemName),
                                        CsvEscape(offerPrice.ToString("F2")),
                                        CsvEscape(companyName),
                                        CsvEscape(quantity.ToString("F2")),
                                        CsvEscape(returnValue.ToString("F2")),
                                        CsvEscape(companyShare.ToString("F2")),
                                        CsvEscape(mceShare.ToString("F2")),
                                        CsvEscape(offerStartDate?.ToString("dd/MM/yyyy") ?? "-"),
                                        CsvEscape(offerEndDate?.ToString("dd/MM/yyyy") ?? "-")
                                    });

                                    await writer.WriteLineAsync(line);
                                }
                            }
                        }
                    }

                    await writer.FlushAsync();
                }

                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting to CSV through stream.");
                return StatusCode(500, "حدث خطأ أثناء تصدير البيانات: " + ex.Message);
            }
        }

        private static string CsvEscape(string value)
        {
            if (value == null) return "";
            // إذا احتوت على فاصلة أو علامة اقتباس أو سطر جديد → يُلفّ بعلامات اقتباس
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }
    }
}
