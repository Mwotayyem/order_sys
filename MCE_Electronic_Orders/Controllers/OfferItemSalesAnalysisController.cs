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

        public OfferItemSalesAnalysisController(
            IConfiguration configuration,
            ILogger<OfferItemSalesAnalysisController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        // ============================================================
        // GET: Index
        // ============================================================
        public async Task<IActionResult> Index()
        {
            var marketHelper = new MarketHelper(_connectionString, _logger);
            var markets = await marketHelper.GetMarketsAsync();
            var companies = await GetCompaniesAsync();

            var model = new OfferItemSalesAnalysisSearchModel
            {
                Year = DateTime.Now.Year,
                FromDate = DateTime.Now.AddDays(-30).ToString("yyyy-MM-dd"),
                ToDate = DateTime.Now.ToString("yyyy-MM-dd"),
                Markets = markets,
                Companies = companies
            };
            return View(model);
        }

        // ============================================================
        // Private: GetCompaniesAsync
        // ============================================================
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

        // ============================================================
        // POST: GetReportData - الرئيسية للتقارير
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> GetReportData(
            [FromBody] OfferItemSalesAnalysisSearchModel searchModel)
        {
            if (searchModel == null) return BadRequest("Invalid search parameters.");

            try
            {
                var rawItems = await FetchDataFromSp(searchModel);

                // فلتر الشركة المفردة
                if (searchModel.CompanyId.HasValue && searchModel.CompanyId.Value > 0)
                    rawItems = rawItems.Where(x => x.CompanyNo == searchModel.CompanyId.Value).ToList();

                // فلتر الشركات المتعددة
                if (searchModel.CompanyNos != null && searchModel.CompanyNos.Any())
                    rawItems = rawItems.Where(x => searchModel.CompanyNos.Contains(x.CompanyNo)).ToList();

                // تجميع المواد في عروض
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
                            ReturnValue = g.Sum(i => i.ReturnValue),
                            CompanyShare = g.Sum(i => i.CompanyShare),
                            MceShare = g.Sum(i => i.MceShare),
                        };

                        offer.OfferStatus = (offer.OfferEndDate.HasValue &&
                            offer.OfferEndDate.Value.Date >= DateTime.Now.Date)
                            ? "نشط" : "منتهي";

                        offer.SalesStatus = (offer.OfferEndDate.HasValue &&
                            offer.LastSaleDate.HasValue &&
                            offer.LastSaleDate.Value.Date > offer.OfferEndDate.Value.Date)
                            ? "بيع بعد انتهاء العرض" : "طبيعي";

                        return offer;
                    })
                    .ToList();

                var dashboard = new OfferSalesDashboardViewModel
                {
                    AllOffers = aggregatedOffers,
                    TotalOffers = aggregatedOffers.Count,
                    ActiveOffersCount = aggregatedOffers.Count(x => x.OfferStatus == "نشط"),
                    EndedOffersCount = aggregatedOffers.Count(x => x.OfferStatus == "منتهي"),
                    TotalReturn = rawItems.Sum(x => x.ReturnValue)
                };

                dashboard.MarketGroups = aggregatedOffers
                    .GroupBy(x => x.MarketName)
                    .Select(g => new MarketGroup
                    {
                        MarketName = g.Key,
                        Offers = g.OrderBy(o => o.OfferId).ToList()
                    })
                    .OrderBy(m => m.MarketName)
                    .ToList();

                dashboard.MarketSummaries = rawItems
                    .GroupBy(x => x.MarketName)
                    .Select(g => new MarketSummary
                    {
                        MarketName = g.Key,
                        OfferCount = g.Select(x => x.OfferId).Distinct().Count(),
                        TotalReturn = g.Sum(x => x.ReturnValue)
                    }).ToList();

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

         // ✅ التعديل هنا فقط - بدل aggregatedOffers استخدم rawItems مع GroupBy بـ OfferId فقط
         CompanyOffers = rawItems
             .Where(o => o.CompanyNo == g.Key.CompanyNo &&
                         o.CompanyName == g.Key.CompanyName)
             .GroupBy(o => o.OfferId)
             .Select(og => new OfferItemSalesAnalysisViewModel
             {
                 OfferId = og.Key,
                 OfferDesc = og.First().OfferDesc,
                 OfferStartDate = og.First().OfferStartDate,
                 OfferEndDate = og.First().OfferEndDate,
                 CompanyNo = og.First().CompanyNo,
                 CompanyName = og.First().CompanyName,
                 ReturnValue = og.Sum(x => x.ReturnValue),
                 CompanyShare = og.Sum(x => x.CompanyShare),
                 MceShare = og.Sum(x => x.MceShare),
                 Quantity = og.Sum(x => x.Quantity),
                 OfferStatus = og.First().OfferEndDate.HasValue &&
                                  og.First().OfferEndDate.Value.Date >= DateTime.Now.Date
                                  ? "نشط" : "منتهي"
             })
             .OrderBy(o => o.OfferId)
             .ToList()
     })
     .OrderBy(c => c.CompanyName)
     .ToList();

                dashboard.GlobalSummary = new GlobalSummary
                {
                    MarketCount = dashboard.MarketSummaries.Count,
                    OfferCount = dashboard.TotalOffers,
                    TotalReturn = dashboard.TotalReturn
                };

                dashboard.LateOffers = aggregatedOffers
                    .Where(x => x.SalesStatus == "بيع بعد انتهاء العرض")
                    .ToList();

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

        // ============================================================
        // POST: GetOfferDetails - تفاصيل مواد عرض محدد
        // ✅ التعديل: فلتر BranchNo بعد الجلب لضمان عدم التكرار
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> GetOfferDetails(
            [FromBody] OfferItemSalesAnalysisSearchModel searchModel)
        {
            if ((!searchModel.OfferId.HasValue || searchModel.OfferId <= 0) &&
                string.IsNullOrWhiteSpace(searchModel.OfferIds))
                return BadRequest("Offer Id Required");

            var list = await FetchDataFromSp(searchModel);

            // ✅ فلتر الفرع لضمان إن التفاصيل للسوق الصح فقط
            if (searchModel.BranchNos != null && searchModel.BranchNos.Any())
            {
                list = list.Where(x => searchModel.BranchNos.Contains(x.BranchNo)).ToList();
            }
            else if (searchModel.BranchNo.HasValue && searchModel.BranchNo.Value > 0)
            {
                list = list.Where(x => x.BranchNo == searchModel.BranchNo.Value).ToList();
            }

            return PartialView("_RowDetails_Items", list);
        }

        // ============================================================
        // POST: GetCompanyOffers - غير مستخدم (Client Side)
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> GetCompanyOffers(
            [FromBody] OfferItemSalesAnalysisSearchModel searchModel)
        {
            return BadRequest("Client side toggle used.");
        }

        // ============================================================
        // Private: FetchDataFromSp - استدعاء البروسيجر الأساسي
        // ============================================================
        private async Task<List<OfferItemSalesAnalysisViewModel>> FetchDataFromSp(
            OfferItemSalesAnalysisSearchModel searchModel)
        {
            var results = new List<OfferItemSalesAnalysisViewModel>();
            var branchNumbers = searchModel.BranchNos != null && searchModel.BranchNos.Any()
                ? searchModel.BranchNos.Where(x => x > 0).Distinct().ToList()
                : new List<int>();

            if (!branchNumbers.Any() && searchModel.BranchNo.HasValue && searchModel.BranchNo.Value > 0)
                branchNumbers.Add(searchModel.BranchNo.Value);

            if (!branchNumbers.Any())
                return results;

            var branchList = NormalizeNumberList(branchNumbers);
            var offerList = NormalizeNumberList(searchModel.OfferIds);

            if (string.IsNullOrWhiteSpace(offerList) && searchModel.OfferId.HasValue && searchModel.OfferId.Value > 0)
                offerList = searchModel.OfferId.Value.ToString();

            if (string.IsNullOrWhiteSpace(offerList))
                offerList = "0";

            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var command = new OracleCommand("COMMDIV.GET_OFFER_SALES_ANALYSIS", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.BindByName = true;

                    command.Parameters.Add("P_BRANCH", OracleDbType.Varchar2).Value = branchList;

                    command.Parameters.Add("P_FROM_DATE", OracleDbType.Date).Value =
                        ParseSearchDate(searchModel.FromDate, nameof(searchModel.FromDate));

                    command.Parameters.Add("P_TO_DATE", OracleDbType.Date).Value =
                        ParseSearchDate(searchModel.ToDate, nameof(searchModel.ToDate));

                    command.Parameters.Add("P_OFFER_ID", OracleDbType.Varchar2).Value = offerList;

                    command.Parameters.Add("P_RESULT", OracleDbType.RefCursor)
                        .Direction = ParameterDirection.Output;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new OfferItemSalesAnalysisViewModel();
                            var errs = new System.Text.StringBuilder();

                            // ✅ مؤقت للتشخيص
                            if (results.Count == 0)
                            {
                                var debugInfo = new System.Text.StringBuilder();
                                foreach (string col in new[] { "MceShare", "CompanyShare", "ReturnValue", "Quantity", "OfferPrice" })
                                {
                                    try
                                    {
                                        int ord = reader.GetOrdinal(col);
                                        var v = reader.GetValue(ord);
                                        debugInfo.Append($"{col}={v?.GetType()?.Name}({v})|");
                                    }
                                    catch { }
                                }
                                Response.Headers["X-Debug-Types"] = debugInfo.ToString();
                            }
                            // ===== نهاية الكود المؤقت =====

                            try
                            {
                                row.ItemNo = SafeGetString(reader, "ItemNo", errs);
                                row.ItemName = SafeGetString(reader, "ItemName", errs);
                                row.BranchNo = SafeGetInt(reader, "Branchno", errs);
                                row.MarketName = SafeGetString(reader, "MarketName", errs);
                                row.OfferId = SafeGetInt(reader, "OfferId", errs);
                                row.OfferDesc = SafeGetString(reader, "OfferDesc", errs);
                                row.OriginalPrice = SafeGetDecimal(reader, "OriginalPrice", errs);
                                row.OfferPrice = SafeGetDecimal(reader, "OfferPrice", errs);
                                row.CompanyNo = SafeGetInt(reader, "CompanyNo", errs);
                                row.CompanyName = SafeGetString(reader, "CompanyName", errs);
                                row.Quantity = SafeGetDecimal(reader, "Quantity", errs);
                                row.ReturnValue = SafeGetDecimal(reader, "ReturnValue", errs);
                                row.CompanyShare = SafeGetDecimal(reader, "CompanyShare", errs);
                                row.MceShare = SafeGetDecimal(reader, "MceShare", errs);
                                row.OfferStartDate = SafeGetDate(reader, "OfferStartDate", errs);
                                row.OfferEndDate = SafeGetDate(reader, "OfferEndDate", errs);
                                row.FirstSaleDate = SafeGetDate(reader, "FirstSaleDate", errs);
                                row.LastSaleDate = SafeGetDate(reader, "LastSaleDate", errs);

                                if (errs.Length > 0)
                                    row.ItemName += $" [تنبيه: {errs}]";

                                results.Add(row);
                            }
                            catch (Exception ex)
                            {
                                row.ItemName += $" [خطأ في السطر: {ex.Message}]";
                                results.Add(row);
                                _logger.LogError("❌ ROW ERROR => OfferId:{O} Item:{I} Error:{E}",
                                    row.OfferId, row.ItemNo, ex.Message);
                            }
                        }
                    }
                }
            }

            _logger.LogInformation(
                "📊 SUMMARY => Rows:{C} | ReturnValue:{RV} | CompanyShare:{CS} | MceShare:{MS}",
                results.Count,
                results.Sum(x => x.ReturnValue),
                results.Sum(x => x.CompanyShare),
                results.Sum(x => x.MceShare));

            return results;
        }

        private static string NormalizeNumberList(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var separators = new[] { ',', '،', ';', ' ', '\r', '\n', '\t' };
            var numbers = value
                .Split(separators, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => int.TryParse(x.Trim(), out var number) ? number : 0)
                .Where(x => x > 0)
                .Distinct();

            return string.Join(",", numbers);
        }

        private static string NormalizeNumberList(IEnumerable<int> values)
        {
            if (values == null)
                return string.Empty;

            return string.Join(",", values.Where(x => x > 0).Distinct());
        }

        private static DateTime ParseSearchDate(string dateValue, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(dateValue))
                throw new ArgumentException($"'{fieldName}' is required.");

            var acceptedFormats = new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "MM/dd/yyyy", "M/d/yyyy" };
            if (DateTime.TryParseExact(
                    dateValue.Trim(),
                    acceptedFormats,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedDate))
            {
                return parsedDate;
            }

            throw new ArgumentException($"Invalid {fieldName} format. Expected dd/MM/yyyy.");
        }
        // ============================================================
        // POST: ExportToExcel
        // ✅ التعديل الوحيد: إضافة COMMDIV. لاسم البروسيجر
        // ============================================================
        [HttpPost]
        [HttpPost]
        public async Task<IActionResult> ExportToExcel(
    OfferItemSalesAnalysisSearchModel searchModel)
        {
            if (searchModel == null) return BadRequest("Invalid parameters");

            try
            {
                var rawItems = await FetchDataFromSp(searchModel);

                if (searchModel.CompanyId.HasValue && searchModel.CompanyId.Value > 0)
                    rawItems = rawItems.Where(x => x.CompanyNo == searchModel.CompanyId.Value).ToList();

                if (searchModel.CompanyNos != null && searchModel.CompanyNos.Any())
                    rawItems = rawItems.Where(x => searchModel.CompanyNos.Contains(x.CompanyNo)).ToList();

                var sb = new System.Text.StringBuilder();
                sb.AppendLine("السوق,رقم العرض,وصف العرض,رقم المادة,اسم المادة,السعر,الشركة,الكمية,المرتجع,حصة الشركة,حصة المؤسسة,بداية العرض,نهاية العرض");

                foreach (var item in rawItems)
                {
                    sb.AppendLine(string.Join(",", new[]
                    {
                CsvEscape(item.MarketName),
                CsvEscape(item.OfferId.ToString()),
                CsvEscape(item.OfferDesc),
                CsvEscape(item.ItemNo),
                CsvEscape(item.ItemName),
                CsvEscape(item.CompanyName),
                CsvEscape(item.OfferPrice.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                CsvEscape(item.Quantity.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                CsvEscape(item.ReturnValue.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                CsvEscape(item.CompanyShare.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                CsvEscape(item.MceShare.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                CsvEscape(item.OfferStartDate?.ToString("dd/MM/yyyy") ?? "-"),
                CsvEscape(item.OfferEndDate?.ToString("dd/MM/yyyy") ?? "-")
            }));
                }

                var bom = new byte[] { 0xEF, 0xBB, 0xBF };
                var csvBytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
                var result = new byte[bom.Length + csvBytes.Length];
                bom.CopyTo(result, 0);
                csvBytes.CopyTo(result, bom.Length);

                Response.Cookies.Append("OfferItemSalesDownloadToken", "done",
                    new Microsoft.AspNetCore.Http.CookieOptions { HttpOnly = false, Path = "/" });

                var fileName = $"OfferItemSalesAnalysis_{DateTime.Now:yyyyMMdd}.csv";
                return File(result, "text/csv; charset=utf-8", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting to CSV.");
                return StatusCode(500, "حدث خطأ أثناء تصدير البيانات: " + ex.Message);
            }
        }

        // ============================================================
        // Safe Helpers
        // ============================================================
        private int SafeGetInt(System.Data.Common.DbDataReader reader,
    string colName, System.Text.StringBuilder errs)
        {
            try
            {
                var val = reader[colName];
                if (val == null || val == DBNull.Value) return 0;
                if (val is Oracle.ManagedDataAccess.Types.OracleDecimal oraDecimal)
                    return oraDecimal.IsNull ? 0 : Convert.ToInt32(oraDecimal.Value);
                return Convert.ToInt32(val);
            }
            catch (Exception ex) { errs.Append($"{colName}: {ex.Message}; "); return 0; }
        }

        private decimal SafeGetDecimal(System.Data.Common.DbDataReader reader,
     string colName, System.Text.StringBuilder errs)
        {
            try
            {
                int ordinal = reader.GetOrdinal(colName);
                if (reader.IsDBNull(ordinal)) return 0;

                var val = reader.GetValue(ordinal);

                // ✅ سطر مؤقت للتشخيص — احذفه بعد الحل
                _logger.LogWarning("COL:{C} TYPE:{T} VAL:{V}", colName, val?.GetType()?.FullName, val);

                if (val is Oracle.ManagedDataAccess.Types.OracleDecimal oraDecimal)
                {
                    if (oraDecimal.IsNull) return 0;
                    return decimal.Parse(oraDecimal.ToString(),
                        System.Globalization.CultureInfo.InvariantCulture);
                }

                if (val is double d) return (decimal)d;
                if (val is float f) return (decimal)f;
                if (val is long l) return (decimal)l;
                if (val is int i) return (decimal)i;

                return decimal.Parse(val.ToString(),
                    System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (Exception ex) { errs.Append($"{colName}: {ex.Message}; "); return 0; }
        }

        private string SafeGetString(System.Data.Common.DbDataReader reader,
            string colName, System.Text.StringBuilder errs)
        {
            try
            {
                var val = reader[colName];
                if (val == null || val == DBNull.Value) return "-";
                return val.ToString();
            }
            catch (Exception ex) { errs.Append($"{colName}: {ex.Message}; "); return "-"; }
        }

        private DateTime? SafeGetDate(System.Data.Common.DbDataReader reader,
            string colName, System.Text.StringBuilder errs)
        {
            try
            {
                var val = reader[colName];
                if (val == null || val == DBNull.Value) return null;
                return Convert.ToDateTime(val);
            }
            catch (Exception ex) { errs.Append($"{colName}: {ex.Message}; "); return null; }
        }

        private static string CsvEscape(string value)
        {
            if (value == null) return "";
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }
    }
}
