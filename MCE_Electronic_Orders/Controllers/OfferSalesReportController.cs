using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using MCE_Electronic_Orders.Models;
using Microsoft.Extensions.Logging;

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

        // GET: عرض الصفحة الرئيسية
        public IActionResult Index()
        {
            var searchCriteria = new OfferSalesSearchCriteria
            {
                Year = DateTime.Now.Year,
                FromDate = DateTime.Now.Date,
                ToDate = DateTime.Now.Date
            };
            return View(searchCriteria);
        }

        // API Endpoint للحصول على البيانات بصيغة JSON
        [HttpGet]
        public async Task<IActionResult> GetReportData(int year, string fromDate, string toDate, int? branchNo = null, int? offerId = null)
        {
            try
            {
                _logger.LogInformation($"GetReportData called with: year={year}, fromDate={fromDate}, toDate={toDate}, branchNo={branchNo}, offerId={offerId}");

                // تحويل التواريخ
                if (!DateTime.TryParse(fromDate, out DateTime parsedFromDate))
                {
                    return Json(new { success = false, message = "تاريخ البداية غير صحيح" });
                }

                if (!DateTime.TryParse(toDate, out DateTime parsedToDate))
                {
                    return Json(new { success = false, message = "تاريخ النهاية غير صحيح" });
                }

                var criteria = new OfferSalesSearchCriteria
                {
                    Year = year,
                    FromDate = parsedFromDate,
                    ToDate = parsedToDate,
                    BranchNo = branchNo,
                    OfferId = offerId
                };

                var results = await GetOfferSalesData(criteria);

                _logger.LogInformation($"Query returned {results.Count} records");

                return Json(new { success = true, data = results, count = results.Count });
            }
            catch (OracleException oex)
            {
                _logger.LogError(oex, "Oracle Database Error");
                return Json(new { success = false, message = $"خطأ في قاعدة البيانات: {oex.Message}", errorCode = oex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetReportData");
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}", stackTrace = ex.StackTrace });
            }
        }

        // دالة اختبار الاتصال
        [HttpGet]
        public async Task<IActionResult> TestConnection()
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var version = connection.ServerVersion;
                    return Json(new { success = true, message = "الاتصال ناجح", serverVersion = version });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Connection test failed");
                return Json(new { success = false, message = $"فشل الاتصال: {ex.Message}" });
            }
        }

        // دالة تنفيذ الاستعلام
        private async Task<List<OfferSalesReportModel>> GetOfferSalesData(OfferSalesSearchCriteria criteria)
        {
            var results = new List<OfferSalesReportModel>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    _logger.LogInformation("Database connection opened successfully");

                    using (var command = connection.CreateCommand())
                    {
                        command.CommandTimeout = 300; // 5 دقائق
                        command.CommandText = @"
                            SELECT 
                                DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO) AS MARKET_NO,
                                mrkt.MARKET_NAME,
                                A.OFFRESID as OFFER_ID,
                                NVL(C.OFFER_DESC,'-') AS OFFER_DESC,
                                A.ITEMNO as ITEM_NO,
                                A.ITEMSHORTNAME as ITEM_NAME,
                                NVL(C.ITEM_CURR_PRICE, 0) as ORIGINAL_PRICE,
                                NVL(A.ITEMPRICE,0) as OFFER_PRICE,
                                CASE 
                                    WHEN C.OFFER_COMPANY IS NULL OR C.OFFER_COMPANY = 0 THEN 0
                                    WHEN NOT REGEXP_LIKE(TO_CHAR(C.OFFER_COMPANY), '^[0-9]+$') THEN 0
                                    ELSE NVL(C.OFFER_COMPANY, 0) 
                                END as COMPANY_NO,
                                CASE 
                                    WHEN com.COMP_NAME IS NULL OR TRIM(com.COMP_NAME) = '' THEN 'شركة غير معروفة' 
                                    ELSE NVL(TRIM(com.COMP_NAME), 'شركة غير معروفة')
                                END as COMPANY_NAME,
                                SUM((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end)*( NVL(A.ITEMQTY, 0))) AS QUANTITY,
                                (SUM(((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * NVL(A.ITEMQTY, 0))) * (NVL(C.ITEM_CURR_PRICE,0)-A.ITEMPRICE)) AS RETURN_VALUE,
                                CASE 
                                    WHEN SUM((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * NVL(A.ITEMQTY, 0) * 
                                        ((NVL(C.ITEM_COMPANY_COST, 0)/(NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)))*
                                        (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0)))) IS NULL THEN 0
                                    WHEN (NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)) = 0 THEN 0
                                    ELSE NVL(SUM((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * NVL(A.ITEMQTY, 0) * 
                                        ((NVL(C.ITEM_COMPANY_COST, 0)/(NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)))*
                                        (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0)))), 0)
                                END as COMPANY_SHARE,
                                CASE 
                                    WHEN SUM((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * NVL(A.ITEMQTY, 0) * 
                                        ((NVL(C.ITEM_MCE_COST, 0)/(NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)))*
                                        (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0)))) IS NULL THEN 0
                                    WHEN (NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)) = 0 THEN 0
                                    ELSE NVL(SUM((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * NVL(A.ITEMQTY, 0) * 
                                        ((NVL(C.ITEM_MCE_COST, 0)/(NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)))*
                                        (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0)))), 0)
                                END AS MCE_SHARE,
                                NVL(C.OFFER_START_DATE,TO_DATE('01/01/1900','DD/MM/YYYY')) as OFFER_START_DATE,
                                NVL(C.OFFER_END_DATE,TO_DATE('01/01/1900','DD/MM/YYYY')) as OFFER_END_DATE,
                                TRUNC(MIN(B.CREATED_DATE)) AS FIRST_SALE_DATE,
                                TRUNC(MAX(B.CREATED_DATE)) AS LAST_SALE_DATE
                            FROM ALL_MCE.TBL_IN_POSRECEIPT@WAREHOUSE B 
                                INNER JOIN ALL_MCE.TBL_IN_POSRECEIPTDTL@WAREHOUSE A 
                                    on (B.BRANCHNO = A.BRANCHNO and B.CURYEAR = A.CURYEAR and B.POSNO = A.POSNO and B.RECEIPTNO = A.RECEIPTNO)
                                LEFT OUTER JOIN ALL_MCE.TBL_OFFER@WAREHOUSE C 
                                    on (A.OFFRESID=C.OFFER_NO and A.ITEMNO=C.ITEM_CODE and C.OFFER_YEAR=A.CURYEAR and C.MARKET_NO=DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO))
                                INNER JOIN ALL_MCE.TBL_MARKETS@WAREHOUSE mrkt
                                    on (mrkt.MARKET_ID = B.BRANCHNO)
                                LEFT JOIN COMMDIV.COMPANIES com
                                    on(com.COMP_CODE=C.OFFER_COMPANY)    
                            WHERE
                                B.POS_STATUS IN (1, 2)
                                AND LENGTH(A.ITEMNO) >= 6
                                AND C.OFFER_NO NOT IN (10221)
                                AND A.ITEMPRICE = C.ITEM_OFFER_PRICE
                                AND (A.OFFRESID is not null and A.OFFRESID<>0)
                                AND B.CURYEAR = :p_v_year
                                AND TRUNC(B.CREATED_DATE) BETWEEN :p_from_date AND :p_to_date";

                        // إضافة شروط اختيارية
                        if (criteria.BranchNo.HasValue)
                        {
                            command.CommandText += " AND DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO) = :p_branch_no";
                        }

                        if (criteria.OfferId.HasValue)
                        {
                            command.CommandText += " AND A.OFFRESID = :p_offer";
                        }

                        command.CommandText += @"
                            GROUP BY DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO), B.BRANCHNO, 
                                     C.ITEM_CURR_PRICE, A.ITEMPRICE, mrkt.MARKET_NAME, A.OFFRESID, C.OFFER_DESC, 
                                     C.OFFER_START_DATE, C.OFFER_END_DATE, C.OFFER_YEAR, C.ITEM_MCE_COST, 
                                     C.ITEM_COMPANY_COST, C.OFFER_COMPANY, com.COMP_NAME, A.ITEMNO, A.ITEMSHORTNAME
                            ORDER BY B.BRANCHNO, A.OFFRESID";

                        // إضافة المعاملات
                        command.Parameters.Add("p_v_year", OracleDbType.Int32).Value = criteria.Year;
                        command.Parameters.Add("p_from_date", OracleDbType.Date).Value = criteria.FromDate;
                        command.Parameters.Add("p_to_date", OracleDbType.Date).Value = criteria.ToDate;

                        if (criteria.BranchNo.HasValue)
                        {
                            command.Parameters.Add("p_branch_no", OracleDbType.Int32).Value = criteria.BranchNo.Value;
                        }

                        if (criteria.OfferId.HasValue)
                        {
                            command.Parameters.Add("p_offer", OracleDbType.Int32).Value = criteria.OfferId.Value;
                        }

                        _logger.LogInformation("Executing query...");

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                results.Add(new OfferSalesReportModel
                                {
                                    MarketNo = reader.GetInt32(reader.GetOrdinal("MARKET_NO")),
                                    MarketName = reader.IsDBNull(reader.GetOrdinal("MARKET_NAME")) ? "" : reader.GetString(reader.GetOrdinal("MARKET_NAME")),
                                    OfferId = reader.GetInt32(reader.GetOrdinal("OFFER_ID")),
                                    OfferDesc = reader.IsDBNull(reader.GetOrdinal("OFFER_DESC")) ? "" : reader.GetString(reader.GetOrdinal("OFFER_DESC")),
                                    ItemNo = reader.IsDBNull(reader.GetOrdinal("ITEM_NO")) ? "" : reader.GetString(reader.GetOrdinal("ITEM_NO")),
                                    ItemName = reader.IsDBNull(reader.GetOrdinal("ITEM_NAME")) ? "" : reader.GetString(reader.GetOrdinal("ITEM_NAME")),
                                    OriginalPrice = reader.GetDecimal(reader.GetOrdinal("ORIGINAL_PRICE")),
                                    OfferPrice = reader.GetDecimal(reader.GetOrdinal("OFFER_PRICE")),
                                    CompanyNo = reader.GetInt32(reader.GetOrdinal("COMPANY_NO")),
                                    CompanyName = reader.IsDBNull(reader.GetOrdinal("COMPANY_NAME")) ? "" : reader.GetString(reader.GetOrdinal("COMPANY_NAME")),
                                    Quantity = reader.GetDecimal(reader.GetOrdinal("QUANTITY")),
                                    ReturnValue = reader.GetDecimal(reader.GetOrdinal("RETURN_VALUE")),
                                    CompanyShare = reader.GetDecimal(reader.GetOrdinal("COMPANY_SHARE")),
                                    MceShare = reader.GetDecimal(reader.GetOrdinal("MCE_SHARE")),
                                    OfferStartDate = reader.GetDateTime(reader.GetOrdinal("OFFER_START_DATE")),
                                    OfferEndDate = reader.GetDateTime(reader.GetOrdinal("OFFER_END_DATE")),
                                    FirstSaleDate = reader.GetDateTime(reader.GetOrdinal("FIRST_SALE_DATE")),
                                    LastSaleDate = reader.GetDateTime(reader.GetOrdinal("LAST_SALE_DATE"))
                                });
                            }
                        }
                    }
                }

                _logger.LogInformation($"Successfully retrieved {results.Count} records");
                return results;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetOfferSalesData");
                throw;
            }
        }

        // تصدير إلى Excel
        [HttpPost]
        public async Task<IActionResult> ExportToExcel([FromBody] OfferSalesSearchCriteria criteria)
        {
            try
            {
                var results = await GetOfferSalesData(criteria);

                // هنا يمكنك إضافة كود تصدير Excel

                return Json(new { success = true, message = "سيتم إضافة وظيفة التصدير" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ExportToExcel");
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}