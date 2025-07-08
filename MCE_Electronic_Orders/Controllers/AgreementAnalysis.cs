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

namespace MCE_Electronic_Orders.Controllers
{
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
            using (var cmd = new OracleCommand("COMMDIV.GET_MARKETS_LIST", conn))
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
        //[HttpPost]
        //public async Task<IActionResult> GetItemsByTier(string agreementNo, string finalTier)
        //{
        //    var result = new List<AnalysisResultRow>();

        //    using (var conn = new OracleConnection(_connectionString))
        //    using (var cmd = new OracleCommand(@"
        //SELECT ITEM_NAME, COMP_NAME, TOT_PRICE
        //FROM COMMDIV.AGREEMENT_ANALYSIS
        //WHERE AGR_NO = :AGR_NO AND FINAL_TIER = :TIER", conn))
        //    {
        //        cmd.Parameters.Add("AGR_NO", OracleDbType.Varchar2).Value = agreementNo;
        //        cmd.Parameters.Add("TIER", OracleDbType.Varchar2).Value = finalTier;

        //        await conn.OpenAsync();
        //        using (var reader = await cmd.ExecuteReaderAsync())
        //        {
        //            while (await reader.ReadAsync())
        //            {
        //                result.Add(new AnalysisResultRow
        //                {
        //                    ItemName = reader["ITEM_NAME"].ToString(),
        //                    CompanyName = reader["COMP_NAME"].ToString(),
        //                    NetValue = reader.IsDBNull(2) ? 0 : Convert.ToDecimal(reader["TOT_PRICE"])
        //                });
        //            }
        //        }
        //    }

        //    return PartialView("_TierItemsPartial", result); // return partial view
        //}
        [HttpPost]
        public async Task<IActionResult> GetItemsByTier(string agreementNo, string finalTier)
        {
            try
            {
                var result = new List<AnalysisResultRow>();

                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(@"
             SELECT FINAL_TIER , ITEMNO, DATE_FROM, DATE_TO, DAYS_COUNT, TOT_QTY , QTY_DAY ,TOT_PRICE, JD_DAY
             FROM COMMDIV.AGREEMENT_ANALYSIS
             WHERE AGR_NO = :AGR_NO AND FINAL_TIER = :TIER", conn))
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
                                DateFrom = reader.IsDBNull(2) ? null : reader.GetDateTime(2),
                                DateTo = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                                DaysCount = reader.IsDBNull(4) ? 0 : Convert.ToInt32(reader["DAYS_COUNT"]),
                                TotalQty = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader["TOT_QTY"]),
                                QtyPerDay = reader.IsDBNull(6) ? 0 : Convert.ToDecimal(reader["QTY_DAY"]),
                                TotalPrice = reader.IsDBNull(7) ? 0 : Convert.ToDecimal(reader["TOT_PRICE"]),
                                JDPerDay = reader.IsDBNull(8) ? 0 : Convert.ToDecimal(reader["JD_DAY"]),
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

                if (model.SelectedMarketIds == null || model.SelectedMarketIds.Count == 0)
                {
                    return Json(new { success = false, message = "يجب اختيار الأسواق" });
                }

                var results = new List<MarketAnalysisSummary>();

                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                // تسجيل البيانات للتتبع
                var debugInfo = $@"
            السنة: {model.Year}
            الاتفاقية: {model.SelectedAgreement}
            النوع: {model.SelectedCategoryType}
            الأسواق: {string.Join(",", model.SelectedMarketIds)}
        ";

                System.Diagnostics.Debug.WriteLine($"Market Analysis Debug: {debugInfo}");

                // تنفيذ التحليل لكل سوق
                foreach (var marketId in model.SelectedMarketIds)
                {
                    using var cmd = new OracleCommand("COMMDIV.ANALYSE_MARKET", conn);
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("P_MARKET_ID", OracleDbType.Varchar2).Value = marketId;
                    cmd.Parameters.Add("P_YEAR", OracleDbType.Int32).Value = model.Year.Value;

                    // معالجة نوع الصنف - إذا كان null أو فارغ، أرسل null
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

                // قراءة النتائج
                results = await ReadMarketAnalysisSummary(conn, "COMMDIV.MARKET_ANALYSIS_CURRENT");

                // إنشاء HTML للنتائج
                var htmlResult = GenerateMarketAnalysisHtml(results, model);

                return Content(htmlResult, "text/html");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Market Analysis Error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");

                var errorHtml = $@"
            <div class='alert alert-danger'>
                <h4>⚠️ خطأ في تحليل الأسواق:</h4>
                <p><strong>{ex.Message}</strong></p>
                <small>تفاصيل إضافية: {ex.InnerException?.Message}</small>
            </div>";

                return Content(errorHtml, "text/html");
            }
        }
        private string GenerateMarketAnalysisHtml(List<MarketAnalysisSummary> results, AgreementAnalysisViewModel model)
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

            // إضافة div للنتائج التفصيلية
            html.AppendLine("<div id='marketTierItemsResult' class='mt-3'></div>");

            html.AppendLine("<h4>تفاصيل حسب الفئات (Tier)</h4>");
            html.AppendLine("<table class='table table-bordered'>");
            html.AppendLine("<thead>");
            html.AppendLine("<tr>");

            // إضافة class وخصائص للنقر على عمود الفئة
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

                // إضافة خصائص النقر لخلية الفئة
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

            return html.ToString();
        }
        // دالة مساعدة لقراءة نتائج التحليل حسب الجدول المعطى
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


    }
}
