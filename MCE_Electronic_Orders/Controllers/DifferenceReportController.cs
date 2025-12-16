using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]
    public class DifferenceReportController : Controller
    {
        private readonly string _connectionString;
        private readonly ILogger<DifferenceReportController> _logger;

        public DifferenceReportController(IConfiguration configuration, ILogger<DifferenceReportController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        // ====== 🧩 الكلاسات الداخلية (Models) ======
        public class ReportRequest
        {
            public int Year { get; set; }
            public DateTime FromDate { get; set; }
            public DateTime ToDate { get; set; }
        }

        public class CompanyDifferenceReport
        {
            public decimal CompanyNumber { get; set; }
            public string CompanyName { get; set; }
            public decimal TotalDifference { get; set; }
            public decimal CompanyShare { get; set; }
            public decimal MCEShare { get; set; }
        }

        public class BranchDifferenceReport
        {
            public decimal BranchNumber { get; set; }
            public string BranchName { get; set; }
            public decimal TotalDifference { get; set; }
        }

        // ====== عرض الصفحة الرئيسية ======
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.CurrentYear = DateTime.Now.Year;
            return View();
        }

        // ====== تقرير الشركات ======
        [HttpPost]
        public async Task<IActionResult> GetCompanyReport([FromBody] ReportRequest request)
        {
            try
            {
                var data = await GetCompanyDifferenceReportAsync(request.Year, request.FromDate, request.ToDate);
                return Json(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ أثناء تنفيذ تقرير الشركات");
                return Json(new { success = false, message = "حدث خطأ أثناء جلب بيانات التقرير." });
            }
        }

        // ====== تقرير الفروع ======
        [HttpPost]
        public async Task<IActionResult> GetBranchReport([FromBody] ReportRequest request)
        {
            try
            {
                var data = await GetBranchDifferenceReportAsync(request.Year, request.FromDate, request.ToDate);
                return Json(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ أثناء تنفيذ تقرير الفروع");
                return Json(new { success = false, message = "حدث خطأ أثناء جلب بيانات التقرير." });
            }
        }

        // ====== صفحة الطباعة لتقرير الشركات ======
        [HttpGet]
        public async Task<IActionResult> PrintCompanyReport(int year, string fromDate, string toDate)
        {
            try
            {
                var from = DateTime.Parse(fromDate);
                var to = DateTime.Parse(toDate);
                var report = await GetCompanyDifferenceReportAsync(year, from, to);

                ViewBag.Year = year;
                ViewBag.FromDate = from.ToString("dd/MM/yyyy");
                ViewBag.ToDate = to.ToString("dd/MM/yyyy");

                return View(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في طباعة تقرير الشركات");
                return BadRequest(ex.Message);
            }
        }

        // ====== صفحة الطباعة لتقرير الفروع ======
        [HttpGet]
        public async Task<IActionResult> PrintBranchReport(int year, string fromDate, string toDate)
        {
            try
            {
                var from = DateTime.Parse(fromDate);
                var to = DateTime.Parse(toDate);
                var report = await GetBranchDifferenceReportAsync(year, from, to);

                ViewBag.Year = year;
                ViewBag.FromDate = from.ToString("dd/MM/yyyy");
                ViewBag.ToDate = to.ToString("dd/MM/yyyy");

                return View(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في طباعة تقرير الفروع");
                return BadRequest(ex.Message);
            }
        }


        public async Task<List<BranchDifferenceReport>> GetBranchDifferenceReportAsync(int year, DateTime fromDate, DateTime toDate)
        {
            var results = new List<BranchDifferenceReport>();

            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                string sql = @"
SELECT ""رقم الفرع"", ""اسم الفرع"", SUM(""قيمة الفرق"") AS ""مجموع قيمة الفرق""
FROM (
    SELECT 
        DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO) AS ""رقم الفرع"",
        mrkt.MARKET_NAME AS ""اسم الفرع"",
        ((CASE B.RECEIPTTYPE WHEN 1 THEN 1 WHEN 2 THEN -1 END) * NVL(A.ITEMQTY, 0) *
         (NVL(C.ITEM_CURR_PRICE, 0) - A.ITEMPRICE)) AS ""قيمة الفرق""
    FROM ALL_MCE.TBL_IN_POSRECEIPT@WAREHOUSE B
    INNER JOIN ALL_MCE.TBL_IN_POSRECEIPTDTL@WAREHOUSE A
        ON B.BRANCHNO = A.BRANCHNO AND B.CURYEAR = A.CURYEAR AND B.POSNO = A.POSNO AND B.RECEIPTNO = A.RECEIPTNO
    LEFT JOIN ALL_MCE.TBL_OFFER@WAREHOUSE C
        ON A.OFFRESID = C.OFFER_NO AND A.ITEMNO = C.ITEM_CODE AND C.OFFER_YEAR = A.CURYEAR
        AND C.MARKET_NO = DECODE(B.BRANCHNO,2,216,3,202,4,100,7,225,8,132,B.BRANCHNO)
    INNER JOIN ALL_MCE.TBL_MARKETS@WAREHOUSE mrkt
        ON mrkt.MARKET_ID = B.BRANCHNO
    WHERE B.POS_STATUS IN (1,2)
      AND LENGTH(A.ITEMNO) >= 6
      AND C.OFFER_NO NOT IN (10221)
      AND A.ITEMPRICE = C.ITEM_OFFER_PRICE
      AND (A.OFFRESID IS NOT NULL AND A.OFFRESID <> 0)
      AND B.CURYEAR = :p_v_year
      AND TRUNC(B.CREATED_DATE) BETWEEN :p_from_date AND :p_to_date
)
GROUP BY ""رقم الفرع"", ""اسم الفرع""
ORDER BY ""رقم الفرع""";

                using (var command = new OracleCommand(sql, connection))
                {
                    command.CommandType = CommandType.Text;
                    command.CommandTimeout = 900;
                    command.Parameters.Add("p_v_year", OracleDbType.Decimal).Value = year;
                    command.Parameters.Add("p_from_date", OracleDbType.Date).Value = fromDate;
                    command.Parameters.Add("p_to_date", OracleDbType.Date).Value = toDate;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            results.Add(new BranchDifferenceReport
                            {
                                BranchNumber = reader.IsDBNull(0) ? 0 : reader.GetDecimal(0),
                                BranchName = reader.IsDBNull(1) ? "غير معرف" : reader.GetString(1),
                                TotalDifference = reader.IsDBNull(2) ? 0 : reader.GetDecimal(2)
                            });
                        }
                    }
                }
            }

            return results;
        }

        public async Task<List<CompanyDifferenceReport>> GetCompanyDifferenceReportAsync(int year, DateTime fromDate, DateTime toDate)
        {
            var results = new List<CompanyDifferenceReport>();

            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                string sql = @"
SELECT ""رقم الشركة"", ""اسم الشركة"", SUM(""قيمة الفرق"") AS ""مجموع قيمة الفرق"", 
       SUM(""حصة الشركة"") AS ""مجموع حصة الشركة"", SUM(""حصة MCE"") AS ""مجموع حصة MCE""
FROM (
    SELECT 
        CASE 
            WHEN C.OFFER_COMPANY IS NULL OR C.OFFER_COMPANY = 0 THEN 0
            WHEN NOT REGEXP_LIKE(TO_CHAR(C.OFFER_COMPANY), '^[0-9]+$') THEN 0
            ELSE NVL(C.OFFER_COMPANY, 0)
        END AS ""رقم الشركة"",
        CASE 
            WHEN com.COMP_NAME IS NULL OR TRIM(com.COMP_NAME) = '' THEN 'شركة غير معرفة'
            ELSE NVL(TRIM(com.COMP_NAME), 'شركة غير معرفة')
        END AS ""اسم الشركة"",
        ((CASE B.RECEIPTTYPE WHEN 1 THEN 1 WHEN 2 THEN -1 END) * NVL(A.ITEMQTY, 0) *
         (NVL(C.ITEM_CURR_PRICE, 0) - A.ITEMPRICE)) AS ""قيمة الفرق"",
        CASE 
            WHEN (NVL(C.ITEM_COMPANY_COST, 0) + NVL(C.ITEM_MCE_COST, 0)) = 0 THEN 0
            ELSE ((CASE B.RECEIPTTYPE WHEN 1 THEN 1 WHEN 2 THEN -1 END) *
                 NVL(A.ITEMQTY, 0) *
                 ((NVL(C.ITEM_COMPANY_COST, 0)/(NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0))) *
                 (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0))))
        END AS ""حصة الشركة"",
        CASE 
            WHEN (NVL(C.ITEM_COMPANY_COST, 0) + NVL(C.ITEM_MCE_COST, 0)) = 0 THEN 0
            ELSE ((CASE B.RECEIPTTYPE WHEN 1 THEN 1 WHEN 2 THEN -1 END) *
                 NVL(A.ITEMQTY, 0) *
                 ((NVL(C.ITEM_MCE_COST, 0)/(NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0))) *
                 (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0))))
        END AS ""حصة MCE""
    FROM ALL_MCE.TBL_IN_POSRECEIPT@WAREHOUSE B
    INNER JOIN ALL_MCE.TBL_IN_POSRECEIPTDTL@WAREHOUSE A
        ON B.BRANCHNO = A.BRANCHNO AND B.CURYEAR = A.CURYEAR AND B.POSNO = A.POSNO AND B.RECEIPTNO = A.RECEIPTNO
    LEFT JOIN ALL_MCE.TBL_OFFER@WAREHOUSE C
        ON A.OFFRESID = C.OFFER_NO AND A.ITEMNO = C.ITEM_CODE AND C.OFFER_YEAR = A.CURYEAR
        AND C.MARKET_NO = DECODE(B.BRANCHNO,2,216,3,202,4,100,7,225,8,132,B.BRANCHNO)
    LEFT JOIN COMMDIV.COMPANIES com
        ON com.COMP_CODE = C.OFFER_COMPANY
    WHERE B.POS_STATUS IN (1,2)
      AND LENGTH(A.ITEMNO) >= 6
      AND C.OFFER_NO NOT IN (10221)
      AND A.ITEMPRICE = C.ITEM_OFFER_PRICE
      AND (A.OFFRESID IS NOT NULL AND A.OFFRESID <> 0)
      AND B.CURYEAR = :p_v_year
      AND TRUNC(B.CREATED_DATE) BETWEEN :p_from_date AND :p_to_date
)
GROUP BY ""رقم الشركة"", ""اسم الشركة""
ORDER BY ""رقم الشركة""";

                using (var command = new OracleCommand(sql, connection))
                {
                    command.CommandType = CommandType.Text;
                    command.CommandTimeout = 900;
                    command.Parameters.Add("p_v_year", OracleDbType.Decimal).Value = year;
                    command.Parameters.Add("p_from_date", OracleDbType.Date).Value = fromDate;
                    command.Parameters.Add("p_to_date", OracleDbType.Date).Value = toDate;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            results.Add(new CompanyDifferenceReport
                            {
                                CompanyNumber = reader.IsDBNull(0) ? 0 : reader.GetDecimal(0),
                                CompanyName = reader.IsDBNull(1) ? "غير معرف" : reader.GetString(1),
                                TotalDifference = reader.IsDBNull(2) ? 0 : reader.GetDecimal(2),
                                CompanyShare = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3),
                                MCEShare = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4)
                            });
                        }
                    }
                }
            }

            return results;
        }
    }
}
    


