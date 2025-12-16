using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models.ViewModels;
using Microsoft.Extensions.Configuration;
using MCE_Electronic_Orders.Models;
using Microsoft.TeamFoundation.Common;
using System.Linq;
using MCE_Electronic_Orders.Auth;
using Microsoft.AspNetCore.Authorization;


namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "agreements_analysis,admin")]
    public class AgreementAnalysis : Controller
    {
        private readonly string _connectionString;

        public AgreementAnalysis(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public async Task<IActionResult> AGG_Analysis()
        {
            var model = new AgreementAnalysisViewModel
            {
                Agreements = await GetAgreementsAsync(),
                Markets = await GetMarketsAsync(),
                CategoryTypes = GetCategoryTypes()
            };

            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> AGG_Analysis(AgreementAnalysisViewModel model)
        {
            model.Agreements = await GetAgreementsAsync();
            model.Markets = await GetMarketsAsync();
            model.CategoryTypes = GetCategoryTypes();

            // Handle the case where SelectedMarketIds might come as a string
            if (model.SelectedMarketIds == null && Request.Form.TryGetValue("SelectedMarketIds", out var marketValues))
            {
                model.SelectedMarketIds = marketValues.ToString().Split(',').ToList();
            }

            if (!string.IsNullOrEmpty(model.SelectedAgreement))
            {
                model.Report = await LoadAgreementReportAsync(model.SelectedAgreement);
            }

            return View(model);
        }

        private async Task<List<SelectListItem>> GetAgreementsAsync()
        {
            var list = new List<SelectListItem>();
            using (var conn = new OracleConnection(_connectionString))
            using (var cmd = new OracleCommand("COMMDIV.GET_AGREEMENTS_WITH_COMPANIES", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("P_RESULT", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                await conn.OpenAsync();
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        string agrmntNo = reader["AGRMNT_NO"].ToString();
                        string compName = reader["COMP_NAME"].ToString();

                        list.Add(new SelectListItem
                        {
                            Value = agrmntNo,
                            Text = $"{agrmntNo} - {compName}"
                        });
                    }
                }
            }
            return list;
        }

        private async Task<List<SelectListItem>> GetMarketsAsync()
        {
            var list = new List<SelectListItem>();
            using (var conn = new OracleConnection(_connectionString))
            using (var cmd = new OracleCommand("COMMDIV.GET_ALL_MARKETS", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("P_RESULT", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                await conn.OpenAsync();
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        string code = reader["STORE_CODE"].ToString();
                        string name = reader["MARKET_NAME"].ToString();

                        list.Add(new SelectListItem
                        {
                            Value = code,
                            Text = $"{code} - {name}"
                        });
                    }
                }
            }
            return list;
        }

        private List<SelectListItem> GetCategoryTypes()
        {
            return new List<SelectListItem>
            {
                new SelectListItem { Value = "1", Text = "غذائي" },
                new SelectListItem { Value = "2", Text = "غير غذائي" },
                new SelectListItem { Value = "3", Text = "استثمار" },
                new SelectListItem { Value = "4", Text = "الكل" }
            };
        }
        private async Task<bool> ProcedureExistsAsync(OracleConnection conn, string procedureName)
        {
            using var cmd = new OracleCommand(@"
        SELECT COUNT(*) 
        FROM ALL_PROCEDURES 
        WHERE OBJECT_NAME = :name 
        AND OWNER = 'COMMDIV'
        AND OBJECT_TYPE = 'PROCEDURE'", conn);

            cmd.Parameters.Add("name", OracleDbType.Varchar2).Value = procedureName.ToUpper();

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result) > 0;
        }

        private async Task<AgreementReportViewModel> LoadAgreementReportAsync(string agrNo)
        {
            var result = new AgreementReportViewModel { AgreementNo = agrNo };

            using (var conn = new OracleConnection(_connectionString))
            {
                await conn.OpenAsync();

                // 1. Execute analysis procedure
                using (var cmd = new OracleCommand("COMMDIV.ANALYSE_AGREEMENT", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("P_AGR_NO", OracleDbType.Varchar2).Value = agrNo;
                    await cmd.ExecuteNonQueryAsync();
                }

                // 2. Get totals
                decimal totalSales = 0;
                int totalItems = 0;
                using (var cmd = new OracleCommand("SELECT COUNT(ITEMNO), SUM(TOT_PRICE) FROM COMMDIV.AGREEMENT_ANALYSIS", conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        totalItems = reader.GetInt32(0);
                        totalSales = reader.IsDBNull(1) ? 0 : reader.GetDecimal(1);
                    }
                }

                // 3. Get tier summaries
                using (var cmd = new OracleCommand(@"
                    SELECT FINAL_TIER,
                           COUNT(ITEMNO) ITEMS_COUNT,
                           ROUND((COUNT(ITEMNO)/:V_ITEMS_COUNT)*100) ITEMS_PERCENT,
                           SUM(TOT_PRICE) TOT_SALES,
                           ROUND((SUM(TOT_PRICE)/:V_TOT_SALES)*100) SALES_PERCENT
                    FROM COMMDIV.AGREEMENT_ANALYSIS
                    GROUP BY FINAL_TIER
                    ORDER BY FINAL_TIER", conn))
                {
                    cmd.Parameters.Add("V_ITEMS_COUNT", OracleDbType.Int32).Value = totalItems;
                    cmd.Parameters.Add("V_TOT_SALES", OracleDbType.Decimal).Value = totalSales;

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.TierSummaries.Add(new Models.ViewModels.AgreementTierSummary
                            {
                                FinalTier = reader.GetString(0),
                                ItemsCount = reader.GetInt32(1),
                                ItemsPercent = reader.GetDecimal(2).ToString() + " %",
                                TotalSales = reader.GetDecimal(3),
                                SalesPercent = reader.GetDecimal(4).ToString() + " %"
                            });
                        }
                    }
                }

                // 4. Get grand totals
                using (var cmd = new OracleCommand(@"
                    SELECT COUNT(ITEMNO), 
                           ROUND((COUNT(ITEMNO)/:V_ITEMS_COUNT)*100), 
                           SUM(TOT_PRICE), 
                           ROUND((SUM(TOT_PRICE)/:V_TOT_SALES)*100)
                    FROM COMMDIV.AGREEMENT_ANALYSIS", conn))
                {
                    cmd.Parameters.Add("V_ITEMS_COUNT", OracleDbType.Int32).Value = totalItems;
                    cmd.Parameters.Add("V_TOT_SALES", OracleDbType.Decimal).Value = totalSales;

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            result.GrandItems = reader.GetInt32(0);
                            result.GrandItemsPercent = reader.GetDecimal(1).ToString() + " %";
                            result.GrandSales = reader.GetDecimal(2);
                            result.GrandSalesPercent = reader.GetDecimal(3).ToString() + " %";
                        }
                    }
                }

                // 5. Agreement info
                using (var cmd = new OracleCommand(@"
                    SELECT A.AGRMNT_START_DATE, A.AGRMNT_END_DATE, 
                           B.COMP_NAME,
                           (SELECT COUNT(*) FROM AGREEMENT_ITEMS WHERE AGRMNT_NO = :AGRNO),
                           (SELECT SUM(TOT_PRICE) FROM AGREEMENT_ANALYSIS WHERE AGR_NO = :AGRNO)
                    FROM COMMDIV.AGREEMENTS A
                    JOIN COMPANIES B ON A.AGRMNT_COMP_CODE = B.COMP_CODE
                    WHERE A.AGRMNT_NO = :AGRNO", conn))
                {
                    cmd.Parameters.Add("AGRNO", OracleDbType.Varchar2).Value = agrNo;

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            result.StartDate = reader.IsDBNull(0) ? null : reader.GetDateTime(0);
                            result.EndDate = reader.IsDBNull(1) ? null : reader.GetDateTime(1);
                            result.CompanyName = reader.GetString(2);
                            result.ItemsCount = reader.GetInt32(3);
                            result.TotalAgreementSales = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4);
                        }
                    }
                }

                // 6. Total sales periods
                using (var cmd = new OracleCommand(@"
                    SELECT 
                        (SELECT SUM(NVL(TOT_PRICE, 0)) FROM COMMDIV.T_DAILY_TOTALS WHERE CREATED_DATE BETWEEN :DATE1 AND :DATE2),
                        (SELECT MIN(DATE_FROM) FROM AGREEMENT_ANALYSIS),
                        (SELECT MAX(DATE_TO) FROM AGREEMENT_ANALYSIS)
                    FROM DUAL", conn))
                {
                    cmd.Parameters.Add("DATE1", OracleDbType.Date).Value = result.StartDate;
                    cmd.Parameters.Add("DATE2", OracleDbType.Date).Value = result.EndDate;

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            result.TotalSalesPeriod1 = reader.IsDBNull(0) ? 0 : reader.GetDecimal(0);

                            var minDate = reader.IsDBNull(1) ? result.StartDate : reader.GetDateTime(1);
                            var maxDate = reader.IsDBNull(2) ? result.EndDate : reader.GetDateTime(2);

                            using (var cmd2 = new OracleCommand(@"
                                SELECT SUM(NVL(TOT_PRICE, 0)) 
                                FROM COMMDIV.T_DAILY_TOTALS 
                                WHERE CREATED_DATE BETWEEN :D1 AND :D2", conn))
                            {
                                cmd2.Parameters.Add("D1", OracleDbType.Date).Value = minDate;
                                cmd2.Parameters.Add("D2", OracleDbType.Date).Value = maxDate;

                                result.TotalSalesPeriod2 = Convert.ToDecimal(await cmd2.ExecuteScalarAsync());
                            }
                        }
                    }
                }

                // 7. Calculate percentages
                result.AgreementPercent1 = result.TotalSalesPeriod1 == 0 ? "0 %" :
                    Math.Round((result.TotalAgreementSales / result.TotalSalesPeriod1) * 100, 2).ToString("0.##") + " %";

                result.AgreementPercent2 = result.TotalSalesPeriod2 == 0 ? "0 %" :
                    Math.Round((result.TotalAgreementSales / result.TotalSalesPeriod2) * 100, 2).ToString("0.##") + " %";
            }

            return result;
        }

        [HttpPost]
        public async Task<IActionResult> GetItemsByTier(string agreementNo, string finalTier)
        {
            try
            {
                var result = new List<AnalysisResultRow>();

                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(@"
            SELECT a.FINAL_TIER, a.ITEMNO, i.SHORT_NAME, 
                   a.DATE_FROM, a.DATE_TO, a.DAYS_COUNT, 
                   a.TOT_QTY, a.QTY_DAY, a.TOT_PRICE, a.JD_DAY
            FROM COMMDIV.AGREEMENT_ANALYSIS a
            JOIN items i ON a.ITEMNO = i.ITEM_CODE
            WHERE a.AGR_NO = :AGR_NO AND a.FINAL_TIER = :TIER", conn))
                {
                    cmd.Parameters.Add("AGR_NO", OracleDbType.Varchar2).Value = agreementNo;
                    cmd.Parameters.Add("TIER", OracleDbType.Varchar2).Value = finalTier;

                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.Add(new AnalysisResultRow
                            {
                                FinalTier = reader["FINAL_TIER"].ToString(),
                                ItemNo = reader["ITEMNO"].ToString(),
                                ShortName = reader["SHORT_NAME"].ToString(), // أضف هذا السطر
                                DateFrom = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                                DateTo = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                                DaysCount = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader["DAYS_COUNT"]),
                                TotalQty = reader.IsDBNull(6) ? 0 : Convert.ToInt32(reader["TOT_QTY"]),
                                QtyPerDay = reader.IsDBNull(7) ? 0 : Convert.ToDecimal(reader["QTY_DAY"]),
                                TotalPrice = reader.IsDBNull(8) ? 0 : Convert.ToDecimal(reader["TOT_PRICE"]),
                                JDPerDay = reader.IsDBNull(9) ? 0 : Convert.ToDecimal(reader["JD_DAY"]),
                            });
                        }
                    }
                }

                return PartialView("_TierItemsPartial", result);
            }
            catch (Exception ex)
            {
                return Content($"⚠️ Error: {ex.Message}");
            }
        }
        [HttpPost]
        public async Task<IActionResult> AnalyseMarkets([FromBody] AgreementAnalysisViewModel model)
        {
            try
            {
                // التحقق من البيانات الأساسية
                if (model.Year == null || model.Year == 0)
                {
                    return Json(new { success = false, message = "يجب إدخال السنة" });
                }

                if (string.IsNullOrEmpty(model.SelectedAgreement))
                {
                    return Json(new { success = false, message = "يجب اختيار الاتفاقية" });
                }

                if (model.SelectedMarketIds == null && Request.Form.TryGetValue("SelectedMarketIds", out var marketValues))
                {
                    model.SelectedMarketIds = marketValues.ToString().Split(',').ToList();
                }

                if (model.SelectedCategoryType == null || model.SelectedCategoryType == 0)
                {
                    model.SelectedCategoryType = null;
                }

                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                // تنفيذ التحليل لكل سوق أو لجميع الأسواق
                if (model.SelectedMarketIds != null && model.SelectedMarketIds.Count > 0)
                {
                    // تحليل أسواق محددة
                    foreach (var marketId in model.SelectedMarketIds)
                    {
                        using var cmd = new OracleCommand("COMMDIV.ANALYSE_MARKET", conn);
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("P_MARKET_ID", OracleDbType.Varchar2).Value = marketId;
                        cmd.Parameters.Add("P_YEAR", OracleDbType.Int32).Value = model.Year.Value;

                        if (model.SelectedCategoryType.HasValue && model.SelectedCategoryType.Value > 0)
                        {
                            cmd.Parameters.Add("P_CATEGORY", OracleDbType.Varchar2).Value = model.SelectedCategoryType.Value.ToString();
                        }
                        else
                        {
                            cmd.Parameters.Add("P_CATEGORY", OracleDbType.Varchar2).Value = DBNull.Value;
                        }

                        cmd.Parameters.Add("P_AGR_NO", OracleDbType.Varchar2).Value = model.SelectedAgreement;
                        await cmd.ExecuteNonQueryAsync();
                    }
                }
                else
                {
                    // تحليل جميع الأسواق
                    using var cmd = new OracleCommand("COMMDIV.ANALYSE_ALL_SALES", conn);
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("P_YEAR", OracleDbType.Int32).Value = model.Year.Value;

                    if (model.SelectedCategoryType.HasValue && model.SelectedCategoryType.Value > 0)
                    {
                        cmd.Parameters.Add("P_CATEGORY", OracleDbType.Varchar2).Value = model.SelectedCategoryType.Value.ToString();
                    }
                    else
                    {
                        cmd.Parameters.Add("P_CATEGORY", OracleDbType.Varchar2).Value = DBNull.Value;
                    }

                    cmd.Parameters.Add("P_AGR_NO", OracleDbType.Varchar2).Value = model.SelectedAgreement;
                    await cmd.ExecuteNonQueryAsync();
                }

                // تحديد الجدول المناسب للقراءة
                string analysisTable = (model.SelectedMarketIds != null && model.SelectedMarketIds.Count > 0)
                    ? "COMMDIV.MARKET_ANALYSIS_CURRENT"
                    : "COMMDIV.MARKET_ANALYSIS_ALL";

                // قراءة نتائج التحليل حسب الفئات (Tier)
                var results = await ReadMarketAnalysisSummary(conn, analysisTable);

                // قراءة ملخص الفئات (Food, Non-Food, Investment)
                var categorySummary = await ReadCategorySummary(conn, model);

                // إنشاء HTML للنتائج
                var htmlResult = GenerateMarketAnalysisHtml(results, categorySummary, model);

                return Content(htmlResult, "text/html");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Market Analysis Error: {ex.Message}");

                var errorHtml = $@"
            <div class='alert alert-danger'>
                <h4>⚠️ خطأ في تحليل الأسواق:</h4>
                <p><strong>{ex.Message}</strong></p>
                <small>تفاصيل إضافية: {ex.InnerException?.Message}</small>
            </div>";

                return Content(errorHtml, "text/html");
            }
        }
        private string GenerateMarketAnalysisHtml(List<MarketAnalysisSummary> results, CategorySummary categorySummary, AgreementAnalysisViewModel model)
        {
            if (results == null || results.Count == 0)
            {
                return @"
            <div class='alert alert-warning'>
                <h4>📊 لا توجد نتائج</h4>
                <p>لم يتم العثور على بيانات للمعايير المحددة</p>
            </div>";
            }

            var html = new System.Text.StringBuilder();

            html.AppendLine("<div class='market-analysis-results'>");
            html.AppendLine($"<h3>📊 نتائج تحليل الأسواق - الاتفاقية: {model.SelectedAgreement}</h3>");
            html.AppendLine($"<p><strong>السنة:</strong> {model.Year} | <strong>عدد الأسواق:</strong> {model.SelectedMarketIds?.Count ?? 0}</p>");

            // إضافة جدول ملخص الفئات (الجزء المفقود)
            html.AppendLine("<div class='row mb-4'>");
            html.AppendLine("<div class='col-12'>");
            html.AppendLine("<h4 style='color: #dc3545; font-weight: bold;'>📋 ملخص الفئات</h4>");
            html.AppendLine("<table class='table table-bordered table-hover'>");
            html.AppendLine("<thead class='table-primary'>");
            html.AppendLine("<tr>");
            html.AppendLine("<th>نوع الفئة</th>");
            html.AppendLine("<th>عدد المواد</th>");
            html.AppendLine("<th>نسبة العدد</th>");
            html.AppendLine("<th>إجمالي المبيعات</th>");
            html.AppendLine("<th>نسبة المبيعات</th>");
            html.AppendLine("</tr>");
            html.AppendLine("</thead>");
            html.AppendLine("<tbody>");

            // المواد الغذائية
            html.AppendLine("<tr>");
            html.AppendLine("<td><strong>المواد الغذائية</strong></td>");
            html.AppendLine($"<td>{categorySummary.FoodCount:N0}</td>");
            html.AppendLine($"<td>{categorySummary.FoodCountPercent}</td>");
            html.AppendLine($"<td>{categorySummary.FoodSales:N2}</td>");
            html.AppendLine($"<td>{categorySummary.FoodSalesPercent}</td>");
            html.AppendLine("</tr>");

            // المواد غير الغذائية
            html.AppendLine("<tr>");
            html.AppendLine("<td><strong>المواد غير الغذائية</strong></td>");
            html.AppendLine($"<td>{categorySummary.NonFoodCount:N0}</td>");
            html.AppendLine($"<td>{categorySummary.NonFoodCountPercent}</td>");
            html.AppendLine($"<td>{categorySummary.NonFoodSales:N2}</td>");
            html.AppendLine($"<td>{categorySummary.NonFoodSalesPercent}</td>");
            html.AppendLine("</tr>");

            // مواد الاستثمار
            html.AppendLine("<tr>");
            html.AppendLine("<td><strong>مواد الاستثمار</strong></td>");
            html.AppendLine($"<td>{categorySummary.InvestCount:N0}</td>");
            html.AppendLine($"<td>{categorySummary.InvestCountPercent}</td>");
            html.AppendLine($"<td>{categorySummary.InvestSales:N2}</td>");
            html.AppendLine($"<td>{categorySummary.InvestSalesPercent}</td>");
            html.AppendLine("</tr>");

            // المجموع
            html.AppendLine("<tr class='table-success'>");
            html.AppendLine("<td><strong>المجموع</strong></td>");
            html.AppendLine($"<td><strong>{categorySummary.TotalCount:N0}</strong></td>");
            html.AppendLine("<td><strong>100 %</strong></td>");
            html.AppendLine($"<td><strong>{categorySummary.TotalSales:N2}</strong></td>");
            html.AppendLine("<td><strong>100 %</strong></td>");
            html.AppendLine("</tr>");

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
            html.AppendLine("</div>");
            html.AppendLine("</div>");

            // إضافة div للنتائج التفصيلية
            html.AppendLine("<div id='marketTierItemsResult' class='mt-3'></div>");

            // جدول تفاصيل الفئات (Tier)
            html.AppendLine("<h4>تفاصيل حسب الفئات (Tier)</h4>");
            html.AppendLine("<table class='table table-bordered'>");
            html.AppendLine("<thead>");
            html.AppendLine("<tr>");
            html.AppendLine("<th class='market-tier-header clickable-header' style='cursor: pointer; color: #007bff; text-decoration: underline;' data-agreement='" + model.SelectedAgreement + "'>");
            html.AppendLine("الفئة");
            html.AppendLine("<i class='fa fa-hand-pointer-o' style='margin-left: 5px; font-size: 12px;'></i>");
            html.AppendLine("</th>");
            html.AppendLine("<th>عدد المواد</th>");
            html.AppendLine("<th>% المواد</th>");
            html.AppendLine("<th>إجمالي المبيعات</th>");
            html.AppendLine("<th>% المبيعات</th>");
            html.AppendLine("</tr>");
            html.AppendLine("</thead>");
            html.AppendLine("<tbody>");

            foreach (var item in results)
            {
                html.AppendLine($"<tr class='market-tier-row' data-tier='{item.FinalTier}' data-agreement='{model.SelectedAgreement}'>");
                html.AppendLine($"<td class='market-tier-cell clickable-cell' " +
                               $"data-tier='{item.FinalTier}' " +
                               $"data-agreement='{model.SelectedAgreement}' " +
                               $"style='cursor: pointer; color: #007bff; font-weight: bold;'>");
                html.AppendLine($"{item.FinalTier}");
                html.AppendLine("<i class='fa fa-external-link' style='margin-left: 5px; font-size: 10px;'></i>");
                html.AppendLine("</td>");
                html.AppendLine($"<td>{item.ItemsCount:N0}</td>");
                html.AppendLine($"<td>{item.ItemsPercent}</td>");
                html.AppendLine($"<td>{item.TotalSales:N2}</td>");
                html.AppendLine($"<td>{item.SalesPercent}</td>");
                html.AppendLine("</tr>");
            }

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
            html.AppendLine("</div>");

            return html.ToString();
        }        // دالة مساعدة لقراءة نتائج التحليل حسب الجدول المعطى
        private async Task<List<MarketAnalysisSummary>> ReadMarketAnalysisSummary(OracleConnection conn, string tableName)
        {
            var list = new List<MarketAnalysisSummary>();

            var query = $@"
        SELECT FINAL_TIER, 
               COUNT(ITEMNO) AS ITEMS_COUNT, 
               ROUND((COUNT(ITEMNO) / (SELECT COUNT(ITEMNO) FROM {tableName}))*100) AS ITEMS_PERCENT,
               SUM(TOT_PRICE) AS TOT_SALES,
               ROUND((SUM(TOT_PRICE) / (SELECT SUM(TOT_PRICE) FROM {tableName}))*100) AS SALES_PERCENT
        FROM {tableName}
        GROUP BY FINAL_TIER
        ORDER BY FINAL_TIER";

            using var cmd = new OracleCommand(query, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                list.Add(new MarketAnalysisSummary
                {
                    FinalTier = reader["FINAL_TIER"].ToString(),
                    ItemsCount = Convert.ToInt32(reader["ITEMS_COUNT"]),
                    ItemsPercent = reader["ITEMS_PERCENT"].ToString() + " %",
                    TotalSales = Convert.ToDecimal(reader["TOT_SALES"]),
                    SalesPercent = reader["SALES_PERCENT"].ToString() + " %"
                });
            }

            return list;
        }

        private async Task<CategorySummary> ReadCategorySummary(OracleConnection conn, AgreementAnalysisViewModel model)
        {
            var summary = new CategorySummary();

            // تحديد الشرط للسوق
            string marketCondition = "";
            if (model.SelectedMarketIds != null && model.SelectedMarketIds.Count > 0)
            {
                var marketIds = string.Join("','", model.SelectedMarketIds);
                marketCondition = $"AND MARKET_ID IN ('{marketIds}')";
            }

            // 1. المواد الغذائية
            using (var cmd = new OracleCommand($@"
        SELECT NVL(COUNT(DISTINCT ITEMNO),0),
               NVL(SUM(NVL(TOT_PRICE,0)),0)
        FROM   COMMDIV.MARKET_ITEM_ANALYSIS
        WHERE  OF_YEAR = :YEAR
        {marketCondition}
        AND    ITEMNO IN (SELECT ITEM_CODE
                         FROM   COMMDIV.ITEMS I
                         WHERE  DECODE (GROUP_1, 9, 1, 4, 2, I.GROUP_1) = 1)
        AND    LENGTH(ITEMNO) >= 6
        AND    AGR_NO = :AGR_NO", conn))
            {
                cmd.Parameters.Add("YEAR", OracleDbType.Int32).Value = model.Year.Value;
                cmd.Parameters.Add("AGR_NO", OracleDbType.Varchar2).Value = model.SelectedAgreement;

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    summary.FoodCount = reader.GetInt32(0);
                    summary.FoodSales = reader.GetDecimal(1);
                }
            }

            // 2. المواد غير الغذائية
            using (var cmd = new OracleCommand($@"
        SELECT NVL(COUNT(DISTINCT ITEMNO),0),
               NVL(SUM(NVL(TOT_PRICE,0)),0)
        FROM   COMMDIV.MARKET_ITEM_ANALYSIS
        WHERE  OF_YEAR = :YEAR
        {marketCondition}
        AND    ITEMNO IN (SELECT ITEM_CODE
                         FROM   COMMDIV.ITEMS I
                         WHERE  DECODE (GROUP_1, 9, 1, 4, 2, I.GROUP_1) = 2)
        AND    LENGTH(ITEMNO) >= 6
        AND    AGR_NO = :AGR_NO", conn))
            {
                cmd.Parameters.Add("YEAR", OracleDbType.Int32).Value = model.Year.Value;
                cmd.Parameters.Add("AGR_NO", OracleDbType.Varchar2).Value = model.SelectedAgreement;

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    summary.NonFoodCount = reader.GetInt32(0);
                    summary.NonFoodSales = reader.GetDecimal(1);
                }
            }

            // 3. مواد الاستثمار
            using (var cmd = new OracleCommand($@"
        SELECT NVL(COUNT(DISTINCT ITEMNO),0),
               NVL(SUM(NVL(TOT_PRICE,0)),0)
        FROM   COMMDIV.MARKET_ITEM_ANALYSIS
        WHERE  OF_YEAR = :YEAR
        {marketCondition}
        AND    LENGTH(ITEMNO) < 6
        AND    AGR_NO = :AGR_NO", conn))
            {
                cmd.Parameters.Add("YEAR", OracleDbType.Int32).Value = model.Year.Value;
                cmd.Parameters.Add("AGR_NO", OracleDbType.Varchar2).Value = model.SelectedAgreement;

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    summary.InvestCount = reader.GetInt32(0);
                    summary.InvestSales = reader.GetDecimal(1);
                }
            }

            // حساب الإجماليات والنسب
            summary.TotalCount = summary.FoodCount + summary.NonFoodCount + summary.InvestCount;
            summary.TotalSales = summary.FoodSales + summary.NonFoodSales + summary.InvestSales;

            // حساب النسب المئوية
            if (summary.TotalCount > 0)
            {
                summary.FoodCountPercent = Math.Round((decimal)summary.FoodCount / summary.TotalCount * 100, 0) + " %";
                summary.NonFoodCountPercent = Math.Round((decimal)summary.NonFoodCount / summary.TotalCount * 100, 0) + " %";
                summary.InvestCountPercent = Math.Round((decimal)summary.InvestCount / summary.TotalCount * 100, 0) + " %";
            }
            else
            {
                summary.FoodCountPercent = "0 %";
                summary.NonFoodCountPercent = "0 %";
                summary.InvestCountPercent = "0 %";
            }

            if (summary.TotalSales > 0)
            {
                summary.FoodSalesPercent = Math.Round(summary.FoodSales / summary.TotalSales * 100, 0) + " %";
                summary.NonFoodSalesPercent = Math.Round(summary.NonFoodSales / summary.TotalSales * 100, 0) + " %";
                summary.InvestSalesPercent = Math.Round(summary.InvestSales / summary.TotalSales * 100, 0) + " %";
            }
            else
            {
                summary.FoodSalesPercent = "0 %";
                summary.NonFoodSalesPercent = "0 %";
                summary.InvestSalesPercent = "0 %";
            }

            return summary;
        }
    }
}
