using MCE_Electronic_Orders.Models.CharityCard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using ClosedXML.Excel;
using System.IO;
using Microsoft.Extensions.Logging;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "COPONS,admin")]
    public class CharityCardQueryController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;
        private readonly ILogger<CharityCardQueryController> _logger;

        public CharityCardQueryController(IConfiguration configuration, ILogger<CharityCardQueryController> logger)
        {
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        /// <summary>
        /// الصفحة الرئيسية - نموذج البحث والفلاتر
        /// </summary>
        /// <summary>
        /// الصفحة الرئيسية - نموذج البحث والفلاتر
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var model = new CharityCardFilterModel
            {
                FromDate = DateTime.Today.AddMonths(-1),
                ToDate = DateTime.Today
            };

            var marketHelper = new MarketHelper(_connectionString, _logger);
            model.Markets = await marketHelper.GetMarketsAsync();

            return View(model);
        }

        #region تقارير البطاقات

        /// <summary>
        /// تقرير جميع البطاقات (مدخلة وغير مدخلة) حسب الشركة
        /// BtnAllCard_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AllCards()
        {
            try
            {
                var sql = @"
                    /* Formatted on 1/8/2026 9:03:39 ص (QP5 v5.360) */
  SELECT ch.CH_COMPANY,
         MCECARD.GetComDesc (ch.CH_COMPANY)
             AS ComID,                                               /* OUT */
           COUNT (CASE WHEN ai.AC_TYPE = 1 THEN ch.CH_SERIAL END)
         + COUNT (CASE WHEN ai.AC_TYPE = 2 THEN ch.CH_SERIAL END)
             AS CountOut,
           SUM (CASE WHEN ai.AC_TYPE = 1 THEN ch.CH_AMOUNT ELSE '0' END)
         + SUM (CASE WHEN ai.AC_TYPE = 2 THEN ch.CH_AMOUNT ELSE '0' END)
             AS SumOut,                                               /* IN */
           COUNT (DISTINCT CASE WHEN ai.AC_TYPE = 1 THEN cm.CA_SERIAL END)
         + COUNT (DISTINCT CASE WHEN ai.AC_TYPE = 2 THEN cm.CA_BARCODE END)
             AS CountIn,
           SUM (CASE WHEN ai.AC_TYPE = 1 THEN cm.CA_AMOUNT ELSE 0 END)
         + SUM (CASE WHEN ai.AC_TYPE = 2 THEN cm.CA_AMOUNT ELSE 0 END)
             AS SumIn
    FROM MCECARD.CHARITY_CARDS ch
         LEFT JOIN
         (  SELECT CA_BARCODE,
                   MAX (CA_SERIAL)     AS CA_SERIAL,
                   SUM (CA_AMOUNT)     AS CA_AMOUNT
              FROM MCECARD.CARDS_MANUAL_CHECK
          GROUP BY CA_BARCODE) cm
             ON cm.CA_BARCODE = ch.CH_BARCODE
         LEFT JOIN (  SELECT AC_ID, MAX (AC_TYPE) AS AC_TYPE
                        FROM MARKETSPOS.ARMYCOUPON_INFO
                    GROUP BY AC_ID) ai
             ON ai.AC_ID = ch.CH_BARCODE
GROUP BY ch.CH_COMPANY, MCECARD.GetComDesc (ch.CH_COMPANY)
ORDER BY ch.CH_COMPANY";

                var result = new List<AllCardsReportViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new AllCardsReportViewModel
                                {
                                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                    CompanyName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    CountOut = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                                    SumOut = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                                    CountIn = reader.IsDBNull(4) ? 0 : Convert.ToInt32(reader.GetValue(4)),
                                    SumIn = reader.IsDBNull(5) ? 0 : Convert.ToDecimal(reader.GetValue(5))
                                });
                            }
                        }
                    }
                }
                
                return PartialView("_AllCardsReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }



        /// <summary>
        /// تقرير البطاقات حسب الدفعة
        /// BtnCardByBatch_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CardsByBatch(int? companyId, bool zeroIn = false)
        {
            try
            {
                var sql = @"
                    SELECT 
                        ch.CH_COMPANY AS CompanyId,
                        MCECARD.GetComDesc(ch.CH_COMPANY) AS CompanyName,
                        ch.CH_BATCH_NO AS BatchNo,
                        COUNT(DISTINCT ch.CH_SERIAL) AS CountOut,
                        SUM(DISTINCT ch.CH_AMOUNT) AS SumOut,
                        NVL(SUM(cm.CountIn), 0) AS CountIn,
                        NVL(SUM(cm.SumIn), 0) AS SumIn
                    FROM MCECARD.CHARITY_CARDS ch
                    LEFT JOIN (
                        SELECT CA_BARCODE, COUNT(DISTINCT CA_SERIAL) AS CountIn, SUM(CA_AMOUNT) AS SumIn
                        FROM MCECARD.CARDS_MANUAL_CHECK
                        GROUP BY CA_BARCODE
                    ) cm ON cm.CA_BARCODE = ch.CH_BARCODE
                    WHERE 1=1";

                if (companyId.HasValue)
                {
                    sql += " AND ch.CH_COMPANY = :CompanyId";
                }

                sql += " GROUP BY ch.CH_COMPANY, MCECARD.GetComDesc(ch.CH_COMPANY), ch.CH_BATCH_NO";

                if (zeroIn)
                {
                    sql += " HAVING NVL(SUM(cm.CountIn), 0) = 0";
                }

                sql += " ORDER BY ch.CH_COMPANY, ch.CH_BATCH_NO";

                var result = new List<CardsByBatchViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        if (companyId.HasValue)
                        {
                            command.Parameters.Add(new OracleParameter("CompanyId", companyId.Value));
                        }
                        
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new CardsByBatchViewModel
                                {
                                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                    CompanyName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    BatchNo = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                                    CountOut = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                                    SumOut = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4)),
                                    CountIn = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5)),
                                    SumIn = reader.IsDBNull(6) ? 0 : Convert.ToDecimal(reader.GetValue(6))
                                });
                            }
                        }
                    }
                }
                
                return PartialView("_CardsByBatchReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير البطاقات حسب الدفعة والمبلغ
        /// BtnCardByBatchAndAmnt_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CardsByBatchAndAmount(int? companyId, string batchNo)
        {
            try
            {
                var sql = @"
                    SELECT 
                        ch.CH_COMPANY AS CompanyId,
                        MCECARD.GetComDesc(ch.CH_COMPANY) AS CompanyName,
                        COUNT(DISTINCT ch.CH_SERIAL) AS CountOut,
                        SUM(NVL(ch.CH_AMOUNT, 0)) AS SumOut,
                        NVL(SUM(cm.CountIn), 0) AS CountIn,
                        NVL(SUM(cm.SumIn), 0) AS SumIn,
                        ch.CH_BATCH_NO AS BatchNo
                    FROM MCECARD.CHARITY_CARDS ch
                    LEFT JOIN (
                        SELECT 
                            CA_BARCODE,
                            COUNT(DISTINCT CA_SERIAL) AS CountIn,
                            SUM(NVL(CA_AMOUNT, 0)) AS SumIn
                        FROM MCECARD.CARDS_MANUAL_CHECK
                        GROUP BY CA_BARCODE
                    ) cm ON cm.CA_BARCODE = ch.CH_BARCODE
                    WHERE 1=1";

                if (companyId.HasValue)
                {
                    sql += " AND ch.CH_COMPANY = :CompanyId";
                }

                if (!string.IsNullOrEmpty(batchNo))
                {
                    sql += " AND SUBSTR(ch.CH_BATCH_NO, 1, 2) = :BatchNo";
                }

                sql += @"
                    GROUP BY ch.CH_COMPANY, MCECARD.GetComDesc(ch.CH_COMPANY), ch.CH_BATCH_NO
                    ORDER BY ch.CH_COMPANY, ch.CH_BATCH_NO";

                var result = new List<CardsByBatchAndAmountViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        if (companyId.HasValue)
                        {
                            command.Parameters.Add(new OracleParameter("CompanyId", companyId.Value));
                        }
                        if (!string.IsNullOrEmpty(batchNo))
                        {
                            command.Parameters.Add(new OracleParameter("BatchNo", batchNo));
                        }
                        
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new CardsByBatchAndAmountViewModel
                                {
                                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                    CompanyName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    CountOut = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                                    SumOut = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                                    CountIn = reader.IsDBNull(4) ? 0 : Convert.ToInt32(reader.GetValue(4)),
                                    SumIn = reader.IsDBNull(5) ? 0 : Convert.ToDecimal(reader.GetValue(5)),
                                    BatchNo = reader.IsDBNull(6) ? string.Empty : reader.GetString(6)
                                });
                            }
                        }
                    }
                }
                
                return PartialView("_CardsByBatchAndAmountReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير البطاقات غير المدخلة - تفصيلي
        /// BtnNotInCardDtl_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> NotInCardDetail(int companyId, string batchNo)
        {
            try
            {
                if (companyId == 0)
                {
                    return Json(new { success = false, message = "الرجاء اختيار رقم الشركة" });
                }

                var additionalWhere = "";
                if (!string.IsNullOrEmpty(batchNo))
                {
                    additionalWhere = " AND C.CH_BATCH_NO = :BatchNo";
                }

                var sql = $@"
            SELECT 
                MCECARD.GetComDesc(C.CH_COMPANY) AS CompanyName,
                C.CH_BATCH_NO AS BatchNo,
                C.CH_SERIAL AS Serial,
                TO_NUMBER(C.CH_AMOUNT) AS Amount,
                CASE 
                    WHEN NVL(AI.AC_TYPE, 1) = 1 THEN TO_NUMBER(C.CH_AMOUNT)
                    WHEN AI.AC_TYPE = 2 THEN 
                        TO_NUMBER(C.CH_AMOUNT) - NVL((
                            SELECT SUM(TO_NUMBER(CA_AMOUNT))
                            FROM MCECARD.CARDS_MANUAL_CHECK CMC2
                            WHERE CMC2.CA_BARCODE = C.CH_BARCODE
                        ), 0)
                END AS RemainingAmount
            FROM MCECARD.CHARITY_CARDS C
            LEFT OUTER JOIN MARKETSPOS.ARMYCOUPON_INFO AI ON AI.AC_ID = C.CH_BARCODE
            WHERE C.CH_COMPANY = :CompanyId {additionalWhere}
              AND (
                  (NVL(AI.AC_TYPE, 1) = 1 AND NOT EXISTS (
                      SELECT 1 FROM MCECARD.CARDS_MANUAL_CHECK CMC
                      WHERE CMC.CA_BARCODE = C.CH_BARCODE
                  ))
                  OR
                  (AI.AC_TYPE = 2 AND AI.AC_CHKINMCEHQ = 1)
              )
            ORDER BY C.CH_BATCH_NO, C.CH_SERIAL";

                var result = new List<NotInCardDetailViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        command.Parameters.Add(new OracleParameter("CompanyId", companyId));
                        if (!string.IsNullOrEmpty(batchNo))
                        {
                            command.Parameters.Add(new OracleParameter("BatchNo", batchNo));
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new NotInCardDetailViewModel
                                {
                                    CompanyName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                                    BatchNo = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    Serial = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                                    Amount = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                                    RemainingAmount = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4))
                                });
                            }
                        }
                    }
                }

                return PartialView("_NotInCardDetailReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        /// <summary>
        /// تقرير البطاقات غير المدخلة - ملخص
        /// BtnNotInCardSum_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> NotInCardSummary(int companyId, string batchNo)
        {
            try
            {
                if (companyId == 0)
                {
                    return Json(new { success = false, message = "الرجاء اختيار رقم الشركة" });
                }

                // Query for couponType == 1 (cards NOT in CARDS_MANUAL_CHECK)
                string sqlType1 = @"
            SELECT 
                MCECARD.GetComDesc(CH_COMPANY) AS CompanyName,
                CH_BATCH_NO AS BatchNo,
                COUNT(CH_SERIAL) AS Count,
                SUM(TO_NUMBER(CH_AMOUNT)) AS Amount,
                SUM(TO_NUMBER(CH_AMOUNT)) AS SumAmount,
                1 AS CouponType
            FROM MCECARD.CHARITY_CARDS C
            LEFT OUTER JOIN MCECARD.CARDS_MANUAL_CHECK ON MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE = C.CH_BARCODE
            WHERE MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE IS NULL 
              AND CH_COMPANY = :CompanyId";

                if (!string.IsNullOrEmpty(batchNo))
                {
                    sqlType1 += " AND CH_BATCH_NO = :BatchNo";
                }

                sqlType1 += " GROUP BY CH_COMPANY, CH_BATCH_NO";

                // Query for couponType == 2 (cards IN CARDS_MANUAL_CHECK with AC_CHKINMCEHQ = 1)
                string sqlType2 = @"
            SELECT 
                MCECARD.GetComDesc(C.CH_COMPANY) AS CompanyName,
                C.CH_BATCH_NO AS BatchNo,
                COUNT(DISTINCT C.CH_BARCODE) AS Count,
                (SELECT SUM(TO_NUMBER(CH_AMOUNT)) 
                 FROM MCECARD.CHARITY_CARDS CC
                 WHERE CC.CH_COMPANY = C.CH_COMPANY 
                   AND CC.CH_BATCH_NO = C.CH_BATCH_NO
                   AND EXISTS (
                       SELECT 1 FROM MCECARD.CARDS_MANUAL_CHECK CMC2 
                       WHERE CMC2.CA_BARCODE = CC.CH_BARCODE
                   )
                   AND EXISTS (
                       SELECT 1 FROM MARKETSPOS.ARMYCOUPON_INFO ACI2 
                       WHERE ACI2.AC_ID = CC.CH_BARCODE 
                         AND ACI2.AC_CHKINMCEHQ = 1
                   )
                ) AS Amount,
                SUM(TO_NUMBER(CMC.CA_AMOUNT)) AS SumAmount,
                2 AS CouponType
            FROM MCECARD.CHARITY_CARDS C
            INNER JOIN MCECARD.CARDS_MANUAL_CHECK CMC 
                ON CMC.CA_BARCODE = C.CH_BARCODE
            INNER JOIN MARKETSPOS.ARMYCOUPON_INFO ACI 
                ON ACI.AC_ID = C.CH_BARCODE
            WHERE C.CH_COMPANY = :CompanyId
              AND ACI.AC_CHKINMCEHQ = 1";

                if (!string.IsNullOrEmpty(batchNo))
                {
                    sqlType2 += " AND C.CH_BATCH_NO = :BatchNo";
                }

                sqlType2 += " GROUP BY C.CH_COMPANY, C.CH_BATCH_NO";

                // Combine both queries with UNION ALL
                string finalSql = sqlType1 + " UNION ALL " + sqlType2 + " ORDER BY BatchNo, CouponType";

                var result = new List<NotInCardSummaryViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(finalSql, connection))
                    {
                        command.Parameters.Add(new OracleParameter("CompanyId", companyId));
                        if (!string.IsNullOrEmpty(batchNo))
                        {
                            command.Parameters.Add(new OracleParameter("BatchNo", batchNo));
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new NotInCardSummaryViewModel
                                {
                                    CompanyName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                                    BatchNo = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    Count = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                                    Amount = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                                    SumAmount = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4)),
                                    CouponType = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5))
                                });
                            }
                        }
                    }
                }

                return PartialView("_NotInCardSummaryReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> SumByBatchNo(string batchNo)
        {
            try
            {
                if (string.IsNullOrEmpty(batchNo))
                {
                    return Json(new { success = false, message = "الرجاء إدخال أول خانتين من رقم الدفعة" });
                }

                var sql = @"
                    SELECT 
                        CH_COMPANY AS CompanyId,
                        MCECARD.GetComDesc(CH_COMPANY) AS CompanyName,
                        COUNT(CH_SERIAL) AS CountOut,
                        NVL(SUM(CH_AMOUNT), 0) AS SumOut,
                        COUNT(CA_SERIAL) AS CountIn,
                        NVL(SUM(CA_AMOUNT), 0) AS SumIn
                    FROM MCECARD.CHARITY_CARDS
                    LEFT JOIN MCECARD.CARDS_MANUAL_CHECK ON MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE = MCECARD.CHARITY_CARDS.CH_BARCODE
                    WHERE SUBSTR(CH_BATCH_NO, 1, 2) = :BatchNo
                    GROUP BY CH_COMPANY, MCECARD.GetComDesc(CH_COMPANY)
                    ORDER BY CH_COMPANY";

                var result = new List<SumByBatchNoViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        command.Parameters.Add(new OracleParameter("BatchNo", batchNo));
                        
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new SumByBatchNoViewModel
                                {
                                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                    CompanyName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    CountOut = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                                    SumOut = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                                    CountIn = reader.IsDBNull(4) ? 0 : Convert.ToInt32(reader.GetValue(4)),
                                    SumIn = reader.IsDBNull(5) ? 0 : Convert.ToDecimal(reader.GetValue(5))
                                });
                            }
                        }
                    }
                }
                
                ViewBag.BatchNo = "20" + batchNo;
                return PartialView("_SumByBatchNoReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير البطاقات بين تاريخين حسب الشركة أو الدفعة
        /// BetweenDate_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> BetweenDates(DateTime fromDate, DateTime toDate, int? companyId, string batchNo)
        {
            try
            {
                var dateFilter = $@"
                    WHERE CA_ENTER_DATE BETWEEN 
                        TO_DATE('{fromDate:dd/MM/yyyy} 00:00:00', 'dd/MM/yyyy HH24:mi:ss') AND 
                        TO_DATE('{toDate:dd/MM/yyyy} 23:59:59', 'dd/MM/yyyy HH24:mi:ss')";

                var sql = $@"
                    SELECT 
                        CA_COMPANY AS CompanyId,
                        MCECARD.GetComDesc(CA_COMPANY) AS CompanyName,
                        CH_BATCH_NO AS BatchNo,
                        SUBSTR(CA_BARCODE, 15, 3) AS BarcodeSubstring,
                        SUM(CA_AMOUNT) AS TotalAmount,
                        CA_MARKET_ID AS MarketId,
                        MARKETSDATA.GetMarketDesc(CA_MARKET_ID) AS MarketName,
                        CA_BOOK_NO AS BookNo,
                        CA_BOOK_DATE AS BookDate,
                        CA_ENTER_DATE AS EnterDate,
                        SUM(C.CH_AMOUNT) AS CouponAmount
                    FROM MCECARD.CARDS_MANUAL_CHECK
                    INNER JOIN MCECARD.CHARITY_CARDS C ON C.CH_BARCODE = MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE
                    {dateFilter}";

                if (companyId.HasValue && companyId > 0)
                {
                    sql += " AND CA_COMPANY = :CompanyId";
                }

                if (!string.IsNullOrEmpty(batchNo))
                {
                    sql += " AND CH_BATCH_NO = :BatchNo";
                }

                sql += @"
                    GROUP BY CA_COMPANY, CH_BATCH_NO, CA_MARKET_ID, CA_BOOK_NO, CA_BOOK_DATE, CA_ENTER_DATE, SUBSTR(CA_BARCODE, 15, 3)
                    ORDER BY CA_COMPANY, CH_BATCH_NO, CA_MARKET_ID";

                var result = new List<BetweenDatesViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        if (companyId.HasValue && companyId > 0)
                        {
                            command.Parameters.Add(new OracleParameter("CompanyId", companyId.Value));
                        }
                        if (!string.IsNullOrEmpty(batchNo))
                        {
                            command.Parameters.Add(new OracleParameter("BatchNo", batchNo));
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new BetweenDatesViewModel
                                {
                                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                    CompanyName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    BatchNo = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                                    BarcodeSubstring = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                                    TotalAmount = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4)),
                                    MarketId = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5)),
                                    MarketName = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                                    BookNo = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                                    BookDate = reader.IsDBNull(8) ? DateTime.MinValue : reader.GetDateTime(8),
                                    EnterDate = reader.IsDBNull(9) ? DateTime.MinValue : reader.GetDateTime(9),
                                    CouponAmount = reader.IsDBNull(10) ? 0 : Convert.ToDecimal(reader.GetValue(10))
                                });
                            }
                        }
                    }
                }

                ViewBag.FromDate = fromDate.ToString("dd/MM/yyyy");
                ViewBag.ToDate = toDate.ToString("dd/MM/yyyy");
                return PartialView("_BetweenDatesReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        /// <summary>
        /// تقرير الأسواق بين تاريخين
        /// BetweenDateMarkets_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> MarketsBetweenDates(DateTime fromDate, DateTime toDate, int? marketId)
        {
            try
            {
                var dateFilter = $@"
                    WHERE CA_ENTER_DATE BETWEEN 
                        TO_DATE('{fromDate:dd/MM/yyyy} 00:00:00', 'dd/MM/yyyy HH24:mi:ss') AND 
                        TO_DATE('{toDate:dd/MM/yyyy} 23:59:59', 'dd/MM/yyyy HH24:mi:ss')";

                var sql = $@"
                    SELECT 
                        CA_MARKET_ID AS MarketId,
                        MCEPOS.GetAccCode(CA_MARKET_ID) AS AccNo,
                        MARKETSDATA.GetMarketDesc(CA_MARKET_ID) AS MarketName,
                        SUM(CA_AMOUNT) AS Total
                    FROM MCECARD.CARDS_MANUAL_CHECK
                    {dateFilter}";

                if (marketId.HasValue && marketId > 0)
                {
                    sql += " AND CA_MARKET_ID = :MarketId";
                }

                sql += @"
                    GROUP BY CA_MARKET_ID
                    ORDER BY 2"; // Order by AccNo (2nd column) as per VB code

                var result = new List<MarketsBetweenDatesViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        if (marketId.HasValue && marketId > 0)
                        {
                            command.Parameters.Add(new OracleParameter("MarketId", marketId.Value));
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new MarketsBetweenDatesViewModel
                                {
                                    MarketId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                    AccountNo = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    MarketName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                                    Total = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3))
                                });
                            }
                        }
                    }
                }

                ViewBag.FromDate = fromDate.ToString("dd/MM/yyyy");
                ViewBag.ToDate = toDate.ToString("dd/MM/yyyy");
                return PartialView("_MarketsBetweenDatesReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }



        /// <summary>
        /// تقرير البطاقات المباعة وغير المسلمة مفصل (SalesNotArrivedDetail)
        /// BtnSalesNotArrived_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SalesNotArrivedDetail(DateTime fromDate, DateTime toDate, int? marketId)
        {
            try
            {
                var dateFilter = $@"
                    AND CURDATETIME BETWEEN 
                    TO_DATE('{fromDate:dd/MM/yyyy} 00:00:00', 'dd/MM/yyyy HH24:mi:ss') AND 
                    TO_DATE('{toDate:dd/MM/yyyy} 23:59:59', 'dd/MM/yyyy HH24:mi:ss')";

                var sql = "";

                // تصحيح الشرط: إذا لم يكن هناك رقم سوق أو يساوي صفر، نفذ استعلام الكل
                if (marketId.HasValue || marketId == 0)
                {
                    sql = $@"
                        SELECT 
                            MCEPOS.GetMarketDescStore(Decode(BRANCHNO,2,216,3,202,4,100,7,225,8,132,BRANCHNO)) MarketName,
                            CASHIERNAME,
                            POSNO,
                            RECEIPTNO,
                            to_char(CURDATETIME,'dd/MM/yyyy') SlipDate,
                            Substr(PAYVALUECHECKNUMBER,18,5) CoNo,
                            MCECARD.GetComDesc(Substr(PAYVALUECHECKNUMBER,18,5)) As Company,
                            PAYVALUECHECKNUMBER,
                            Substr(PAYVALUECHECKNUMBER,9,6) As AcNo,
                            To_Number(Substr(PAYVALUECHECKNUMBER,15,3)) As Amnt
                        FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT 
                        WHERE 1=1 {dateFilter} 
                        AND PAYVALUECHECKNUMBER not in (Select CA_BARCODE From MCECARD.CARDS_MANUAL_CHECK)  
                        AND RECEIPTTYPE = 1";
                }
                else
                {
                    sql = $@"
                        SELECT 
                            MCEPOS.GetMarketDescStore(Decode(BRANCHNO,2,216,3,202,4,100,7,225,8,132,BRANCHNO)) MarketName,
                            CASHIERNAME,
                            POSNO,
                            RECEIPTNO,
                            to_char(CURDATETIME,'dd/MM/yyyy') SlipDate,
                            Substr(PAYVALUECHECKNUMBER,18,5) CoNo,
                            MCECARD.GetComDesc(Substr(PAYVALUECHECKNUMBER,18,5)) As Company,
                            PAYVALUECHECKNUMBER,
                            Substr(PAYVALUECHECKNUMBER,9,6) As AcNo,
                            To_Number(Substr(PAYVALUECHECKNUMBER,15,3)) As Amnt
                        FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT 
                        WHERE 1=1 {dateFilter}
                        AND RECEIPTTYPE = 1 
                        AND PAYVALUECHECKNUMBER not in (Select CA_BARCODE From MCECARD.CARDS_MANUAL_CHECK) 
                       
                        ORDER BY 5,4,7"; 
                }

                var result = new List<SalesNotArrivedDetailViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        if (marketId.HasValue && marketId > 0)
                        {
                            command.Parameters.Add(new OracleParameter("MarketId", marketId.Value));
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new SalesNotArrivedDetailViewModel
                                {
                                    MarketName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                                    CashierNo = 0, // Removed column
                                    CashierName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    PosNo = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                                    ReceiptNo = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                                    SlipDate = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                                    CompanyNo = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                                    CompanyName = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                                    Barcode = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                                    AccountNo = reader.IsDBNull(8) ? string.Empty : reader.GetString(8),
                                    Amount = reader.IsDBNull(9) ? 0 : Convert.ToDecimal(reader.GetValue(9))
                                });
                            }
                        }
                    }
                }

                return PartialView("_SalesNotArrivedDetailReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير المبيعات غير الواردة - ملخص (SalesNotArrivedSummary)
        /// BtnSalesNotArrivedHdr_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SalesNotArrivedSummary(DateTime fromDate, DateTime toDate, int? marketId)
        {
            try
            {
                var dateFilter = $@"
                    AND CURDATETIME BETWEEN 
                    TO_DATE('{fromDate:dd/MM/yyyy} 00:00:00', 'dd/MM/yyyy HH24:mi:ss') AND 
                    TO_DATE('{toDate:dd/MM/yyyy} 23:59:59', 'dd/MM/yyyy HH24:mi:ss')";

                var sql = "";

                // إذا لم يكن هناك رقم سوق أو يساوي صفر، نفذ استعلام الكل
                if (!marketId.HasValue || marketId == 0)
                {
                    sql = $@"
                        SELECT 
                            BRANCHNO,
                            MCEPOS.GetMarketDescStore(Decode(BRANCHNO,2,216,3,202,4,100,7,225,8,132,BRANCHNO)) MarketName,
                            Count(PAYVALUECHECKNUMBER) Cnt,
                            Sum(to_number(Substr(PAYVALUECHECKNUMBER,15,3))) Total 
                        FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT 
                        WHERE 1=1 {dateFilter}
                        AND PAYVALUECHECKNUMBER not in (Select CA_BARCODE From MCECARD.CARDS_MANUAL_CHECK) 
                        AND RECEIPTTYPE = 1  
                        Group by BRANCHNO 
                        order by 3 Desc";
                }
                else
                {
                    sql = $@"
                        SELECT 
                            BRANCHNO,
                            MCEPOS.GetMarketDescStore(Decode(BRANCHNO,2,216,3,202,4,100,7,225,8,132,BRANCHNO)) MarketName,
                            Count(PAYVALUECHECKNUMBER) Cnt,
                            Sum(to_number(Substr(PAYVALUECHECKNUMBER,15,3))) Total 
                        FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT 
                        WHERE 1=1 {dateFilter}
                        AND PAYVALUECHECKNUMBER not in (Select CA_BARCODE From MCECARD.CARDS_MANUAL_CHECK) 
                        AND RECEIPTTYPE = 1  
                        AND Decode(BRANCHNO,2,216,3,202,4,100,7,225,8,132,BRANCHNO) = :MarketId
                        Group by BRANCHNO 
                        order by 3 Desc";
                }

                var result = new List<SalesNotArrivedSummaryViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        if (marketId.HasValue && marketId > 0)
                        {
                            command.Parameters.Add(new OracleParameter("MarketId", marketId.Value));
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new SalesNotArrivedSummaryViewModel
                                {
                                    BranchNo = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                    MarketName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    Count = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                                    Total = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3))
                                });
                            }
                        }
                    }
                }

                return PartialView("_SalesNotArrivedSummaryReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير كتب السوق (SearchByMarket)
        /// BtnSerch_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SearchByMarket(int marketId)
        {
            try
            {
                if (marketId == 0)
                {
                     return Json(new { success = false, message = "الرجاء إدخال رقم السوق" });
                }

                var sql = @"
                    SELECT CA_MARKET_ID, 
                           MARKETSDATA.GetMarketDesc(CA_MARKET_ID) AS MarketName,
                           CA_BOOK_NO, CA_BOOK_DATE, CA_ENTER_DATE, 
                           Count(CA_SERIAL) Cnt, Sum(CA_AMOUNT) Amnt
                    FROM MCECARD.CARDS_MANUAL_CHECK 
                    WHERE CA_MARKET_ID = :MarketId 
                    GROUP BY CA_BOOK_NO, CA_BOOK_DATE, CA_ENTER_DATE, CA_MARKET_ID 
                    ORDER BY CA_ENTER_DATE Desc";

                var result = new List<SearchByMarketViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        command.Parameters.Add(new OracleParameter("MarketId", marketId));

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new SearchByMarketViewModel
                                {
                                    MarketId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                    MarketName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    BookNo = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                                    BookDate = reader.IsDBNull(3) ? DateTime.MinValue : reader.GetDateTime(3),
                                    EnterDate = reader.IsDBNull(4) ? DateTime.MinValue : reader.GetDateTime(4),
                                    Count = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5)),
                                    Amount = reader.IsDBNull(6) ? 0 : Convert.ToDecimal(reader.GetValue(6))
                                });
                            }
                        }
                    }
                }

                return PartialView("_SearchByMarketReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير طباعة الدفتر (PrintBook)
        /// PrntBook_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> PrintBook(int marketId, string bookNo, DateTime bookDate, DateTime enterDate)
        {
            try
            {
                var sql = @"
                    SELECT 
                        CA_MARKET_ID,
                        MARKETDESC,
                        CA_AMOUNT,
                        Count(CA_AMOUNT) AS AmountCount,
                        (CA_AMOUNT * Count(CA_AMOUNT)) AS Tot,
                        CA_BOOK_NO,
                        CA_BOOK_DATE,
                        CA_COMPANY,
                        MCECARD.GetComDesc(CA_COMPANY) AS CompanyName,
                        CH_BATCH_NO 
                    FROM MCECARD.CARDS_MANUAL_CHECK 
                    INNER JOIN MCEPOS.MARKETS ON MCEPOS.MARKETS.MARKETID = MCECARD.CARDS_MANUAL_CHECK.CA_MARKET_ID
                    INNER JOIN MCECARD.CHARITY_CARDS ON MCECARD.CHARITY_CARDS.CH_BARCODE = MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE
                    WHERE CA_MARKET_ID = :MarketId
                      AND CA_ENTER_DATE = :EnterDate
                      AND CA_BOOK_NO = :BookNo
                      AND CA_BOOK_DATE = :BookDate
                    GROUP BY CA_MARKET_ID, MARKETDESC, CA_AMOUNT, CA_BOOK_NO, CA_BOOK_DATE, CA_COMPANY, CH_BATCH_NO 
                    ORDER BY CA_COMPANY, CA_AMOUNT, CH_BATCH_NO";

                var result = new List<PrintBookViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        command.Parameters.Add(new OracleParameter("MarketId", marketId));
                        command.Parameters.Add(new OracleParameter("EnterDate", enterDate));
                        command.Parameters.Add(new OracleParameter("BookNo", bookNo));
                        command.Parameters.Add(new OracleParameter("BookDate", bookDate));

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new PrintBookViewModel
                                {
                                    MarketId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                    MarketDesc = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    Amount = reader.IsDBNull(2) ? 0 : Convert.ToDecimal(reader.GetValue(2)),
                                    AmountCount = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                                    Total = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4)),
                                    BookNo = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                                    BookDate = reader.IsDBNull(6) ? DateTime.MinValue : reader.GetDateTime(6),
                                    CompanyId = reader.IsDBNull(7) ? 0 : Convert.ToInt32(reader.GetValue(7)),
                                    CompanyName = reader.IsDBNull(8) ? string.Empty : reader.GetString(8),
                                    BatchNo = reader.IsDBNull(9) ? string.Empty : reader.GetString(9)
                                });
                            }
                        }
                    }
                }

                // تمرير بيانات إضافية للعرض (للرأس)
                if (result.Any())
                {
                    var firstItem = result.First();
                    ViewBag.MarketName = firstItem.MarketDesc;
                    ViewBag.BookNo = firstItem.BookNo;
                    ViewBag.BookDate = firstItem.BookDate.ToString("dd/MM/yyyy");
                }
                
                return PartialView("_PrintBookReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير مطابقة الكوبونات حتى تاريخ معين (ByDate)
        /// BtnByDate_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ByDate(DateTime toDate)
        {
            try
            {
                var sql = @"
                    SELECT
                        C.CH_COMPANY                         AS COMID,
                        MCECARD.GetComDesc(C.CH_COMPANY)     AS COMNAME,
                        C.CH_BATCH_NO                        AS BATCH_NO,

                        COUNT(C.CH_SERIAL)                   AS COUNTOUT,
                        SUM(NVL(TO_NUMBER(C.CH_AMOUNT),0))  AS SUMOUT,

                        NVL(I.COUNTIN, 0)                    AS COUNTIN,
                        NVL(I.SUMIN,   0)                    AS SUMIN

                    FROM MCECARD.CHARITY_CARDS C

                    LEFT JOIN (
                        SELECT
                            M.CA_COMPANY,
                            CC.CH_BATCH_NO,
                            COUNT(M.CA_SERIAL) AS COUNTIN,
                            SUM(M.CA_AMOUNT)   AS SUMIN
                        FROM MCECARD.CARDS_MANUAL_CHECK M
                        INNER JOIN MCECARD.CHARITY_CARDS CC
                            ON CC.CH_BARCODE = M.CA_BARCODE
                        WHERE M.CA_ENTER_DATE <= TO_DATE(:ToDate, 'dd/MM/yyyy HH24:mi:ss')
                        GROUP BY M.CA_COMPANY, CC.CH_BATCH_NO
                    ) I
                        ON I.CA_COMPANY = C.CH_COMPANY
                       AND I.CH_BATCH_NO = C.CH_BATCH_NO

                    GROUP BY
                        C.CH_COMPANY,
                        C.CH_BATCH_NO,
                        I.COUNTIN,
                        I.SUMIN

                    ORDER BY
                        C.CH_COMPANY,
                        C.CH_BATCH_NO";

                var result = new List<ByDateViewModel>();
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand(sql, connection))
                    {
                        // تنسيق التاريخ ليشمل نهاية اليوم
                        string formattedDate = toDate.ToString("dd/MM/yyyy") + " 23:59:59";
                        command.Parameters.Add(new OracleParameter("ToDate", formattedDate));

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(new ByDateViewModel
                                {
                                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                    CompanyName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    BatchNo = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                                    CountOut = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                                    SumOut = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4)),
                                    CountIn = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5)),
                                    SumIn = reader.IsDBNull(6) ? 0 : Convert.ToDecimal(reader.GetValue(6))
                                });
                            }
                        }
                    }
                }
                
                ViewBag.ReportDate = toDate.ToString("dd/MM/yyyy");
                return PartialView("_ByDateReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region التصدير

        /// <summary>
        /// تصدير التقرير إلى Excel
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ExportToExcel(string reportType, string parameters)
        {
            try
            {
                // سيتم تنفيذ الاستعلام المناسب حسب نوع التقرير
                // ثم تصدير النتائج إلى Excel باستخدام ClosedXML
                
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("التقرير");
                    
                    // إضافة البيانات هنا
                    
                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 
                            $"CharityCardReport_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion 
    }
}
