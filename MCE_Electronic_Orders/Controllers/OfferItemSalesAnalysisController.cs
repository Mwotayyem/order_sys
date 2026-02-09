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

            var model = new OfferItemSalesAnalysisSearchModel
            {
                Year = DateTime.Now.Year,
                FromDate = DateTime.Now.AddDays(-30).ToString("dd/MM/yyyy"),
                ToDate = DateTime.Now.ToString("dd/MM/yyyy"),
                Markets = markets
            };
            return View(model);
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

                dashboard.TotalReturn = aggregatedOffers.Sum(x => x.ReturnValue); // Global Total Return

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

                // Market Summaries (Bottom Table)
                dashboard.MarketSummaries = aggregatedOffers
                    .GroupBy(x => x.MarketName)
                    .Select(g => new MarketSummary
                    {
                        MarketName = g.Key,
                        OfferCount = g.Count(),
                        TotalReturn = g.Sum(x => x.ReturnValue)
                    }).ToList();

                // Company Summaries
                dashboard.CompanySummaries = aggregatedOffers
                    .GroupBy(x => new { x.CompanyNo, x.CompanyName })
                    .Select(g => new CompanySummary
                    {
                        CompanyNo = g.Key.CompanyNo,
                        CompanyName = g.Key.CompanyName,
                        OfferCount = g.Count(),
                        TotalQuantity = g.Sum(x => x.Quantity),
                        TotalCompanyShare = g.Sum(x => x.CompanyShare),
                        TotalMceShare = g.Sum(x => x.MceShare),
                        // TotalReturn for Company View = Share + Share as requested
                        TotalReturn = g.Sum(x => x.CompanyShare + x.MceShare), 
                        CompanyOffers = g.OrderBy(o => o.OfferId).ToList()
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
                
                if (searchModel.ReportType == 3)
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
            
            var rawItems = await FetchDataFromSp(searchModel);
            
            if (searchModel.CompanyId.HasValue && searchModel.CompanyId.Value > 0)
            {
                rawItems = rawItems.Where(x => x.CompanyNo == searchModel.CompanyId.Value).ToList();
            }

            // 1. Aggregate Items into Offers (Group by OfferId and Market)
            var aggregatedOffers = rawItems
                .GroupBy(x => new { x.OfferId, x.BranchNo })
                .Select(g => 
                {
                    var first = g.First();
                    return new 
                    {
                        MarketName = first.MarketName,
                        OfferId = first.OfferId,
                        Quantity = g.Sum(i => i.Quantity),
                        ReturnValue = g.Sum(i => i.ReturnValue),
                        CompanyShare = g.Sum(i => i.CompanyShare),
                        MceShare = g.Sum(i => i.MceShare)
                    };
                }).ToList();

            // 2. Aggregate into Market Summary (The requested "تجميعي لكل سوق")
            var marketSummary = aggregatedOffers
                .GroupBy(x => x.MarketName)
                .Select(g => new 
                {
                    MarketName = g.Key,
                    OfferCount = g.Count(),
                    TotalQuantity = g.Sum(x => x.Quantity),
                    TotalReturn = g.Sum(x => x.ReturnValue),
                    TotalCompanyShare = g.Sum(x => x.CompanyShare),
                    TotalMceShare = g.Sum(x => x.MceShare)
                })
                .OrderBy(m => m.MarketName)
                .ToList();
            
            try
            {
                using (var workbook = new ClosedXML.Excel.XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("ملخص الأسواق");
                    worksheet.RightToLeft = true;

                    // Styles
                    var headerRow = worksheet.Row(1);
                    headerRow.Style.Font.Bold = true;
                    headerRow.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#17a2b8");
                    headerRow.Style.Font.FontColor = ClosedXML.Excel.XLColor.White;
                    headerRow.Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;

                    int col = 1;
                    worksheet.Cell(1, col++).Value = "اسم السوق";
                    worksheet.Cell(1, col++).Value = "عدد العروض";
                    worksheet.Cell(1, col++).Value = "إجمالي الكمية";
                    worksheet.Cell(1, col++).Value = "قيمة المرتجع (الربح)";
                    worksheet.Cell(1, col++).Value = "حصة الشركة";
                    worksheet.Cell(1, col++).Value = "حصة المؤسسة";

                    int rowIdx = 2;
                    foreach (var item in marketSummary)
                    {
                        col = 1;
                        worksheet.Cell(rowIdx, col++).Value = item.MarketName;
                        worksheet.Cell(rowIdx, col++).Value = item.OfferCount;
                        worksheet.Cell(rowIdx, col++).Value = item.TotalQuantity;
                        worksheet.Cell(rowIdx, col++).Value = item.TotalReturn;
                        worksheet.Cell(rowIdx, col++).Value = item.TotalCompanyShare;
                        worksheet.Cell(rowIdx, col++).Value = item.TotalMceShare;

                        // Alternating row colors
                        if (rowIdx % 2 == 0)
                            worksheet.Row(rowIdx).Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#f8f9fa");
                        
                        rowIdx++;
                    }

                    // Add Totals Row
                    var totalRow = worksheet.Row(rowIdx);
                    totalRow.Style.Font.Bold = true;
                    totalRow.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#e9ecef");
                    worksheet.Cell(rowIdx, 1).Value = "الإجمالي";
                    worksheet.Cell(rowIdx, 2).Value = marketSummary.Sum(x => x.OfferCount);
                    worksheet.Cell(rowIdx, 3).Value = marketSummary.Sum(x => x.TotalQuantity);
                    worksheet.Cell(rowIdx, 4).Value = marketSummary.Sum(x => x.TotalReturn);
                    worksheet.Cell(rowIdx, 5).Value = marketSummary.Sum(x => x.TotalCompanyShare);
                    worksheet.Cell(rowIdx, 6).Value = marketSummary.Sum(x => x.TotalMceShare);

                    // Columns width
                    worksheet.Column(1).Width = 30;
                    worksheet.Column(2).Width = 15;
                    worksheet.Column(3).Width = 20;
                    worksheet.Column(4).Width = 20;
                    worksheet.Column(5).Width = 20;
                    worksheet.Column(6).Width = 20;

                    using (var stream = new System.IO.MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Market_Sales_Summary_{DateTime.Now:yyyyMMdd}.xlsx");
                    }
                }
            }
             catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting to excel");
                return StatusCode(500, ex.Message);
            }
        }
    }
}