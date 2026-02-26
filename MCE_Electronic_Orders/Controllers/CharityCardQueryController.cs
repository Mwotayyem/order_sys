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
using System.IO;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "charity_card_query,admin")]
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
        public async Task<IActionResult> Index()
        {
            var model = new CharityCardFilterModel
            {
                FromDate = DateTime.Today.AddMonths(-1),
                ToDate = DateTime.Today
            };

            var marketHelper = new MarketHelper(_connectionString, _logger);
            model.Markets = await marketHelper.GetMarketsAsync();

            var companyHelper = new CompanyHelper(_connectionString, _logger);
            model.Companies = await companyHelper.GetCompaniesAsync();

            return View(model);
        }

        #region تقارير البطاقات

        private async Task<List<AllCardsReportViewModel>> GetAllCardsData()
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
            return result;
        }

        /// <summary>
        /// تقرير جميع البطاقات (مدخلة وغير مدخلة) حسب الشركة
        /// BtnAllCard_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AllCards()
        {
            try
            {
                var result = await GetAllCardsData();
                return PartialView("_AllCardsReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<List<CardsByBatchViewModel>> GetCardsByBatchData(int? companyId, bool zeroIn)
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
            return result;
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
                var result = await GetCardsByBatchData(companyId, zeroIn);
                return PartialView("_CardsByBatchReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }



        private async Task<List<CardsByBatchAndAmountViewModel>> GetCardsByBatchAndAmountData(int? companyId, string batchNo)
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
            return result;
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
                var result = await GetCardsByBatchAndAmountData(companyId, batchNo);
                return PartialView("_CardsByBatchAndAmountReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<List<NotInCardDetailViewModel>> GetNotInCardDetailData(int companyId, string batchNo)
        {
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
            return result;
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

                var result = await GetNotInCardDetailData(companyId, batchNo);
                return PartialView("_NotInCardDetailReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<List<NotInCardSummaryViewModel>> GetNotInCardSummaryData(int companyId, string batchNo)
        {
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
            return result;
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

                var result = await GetNotInCardSummaryData(companyId, batchNo);
                return PartialView("_NotInCardSummaryReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<List<SumByBatchNoViewModel>> GetSumByBatchNoData(string batchNo)
        {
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
            return result;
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

                var result = await GetSumByBatchNoData(batchNo);
                
                ViewBag.BatchNo = "20" + batchNo;
                return PartialView("_SumByBatchNoReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        private async Task<List<BetweenDatesViewModel>> GetBetweenDatesData(DateTime fromDate, DateTime toDate, int? companyId, string batchNo)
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
            return result;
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
                var result = await GetBetweenDatesData(fromDate, toDate, companyId, batchNo);
                
                ViewBag.FromDate = fromDate.ToString("dd/MM/yyyy");
                ViewBag.ToDate = toDate.ToString("dd/MM/yyyy");
                return PartialView("_BetweenDatesReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<List<MarketsBetweenDatesViewModel>> GetMarketsBetweenDatesData(DateTime fromDate, DateTime toDate, int? marketId)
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
            return result;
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
                var result = await GetMarketsBetweenDatesData(fromDate, toDate, marketId);
                
                ViewBag.FromDate = fromDate.ToString("dd/MM/yyyy");
                ViewBag.ToDate = toDate.ToString("dd/MM/yyyy");
                return PartialView("_MarketsBetweenDatesReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }




        private async Task<List<SalesNotArrivedDetailViewModel>> GetSalesNotArrivedDetailData(DateTime fromDate, DateTime toDate, int? marketId)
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
            return result;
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
                var result = await GetSalesNotArrivedDetailData(fromDate, toDate, marketId);
                return PartialView("_SalesNotArrivedDetailReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<List<SalesNotArrivedSummaryViewModel>> GetSalesNotArrivedSummaryData(DateTime fromDate, DateTime toDate, int? marketId)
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
            return result;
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
                var result = await GetSalesNotArrivedSummaryData(fromDate, toDate, marketId);
                return PartialView("_SalesNotArrivedSummaryReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<List<SearchByMarketViewModel>> GetSearchByMarketData(int marketId)
        {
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
            return result;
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

                var result = await GetSearchByMarketData(marketId);
                return PartialView("_SearchByMarketReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        private async Task<List<PrintBookViewModel>> GetPrintBookData(int marketId, string bookNo, DateTime bookDate, DateTime enterDate)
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
            return result;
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
                var result = await GetPrintBookData(marketId, bookNo, bookDate, enterDate);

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

        private async Task<List<ByDateViewModel>> GetByDateData(DateTime toDate)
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
            return result;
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
                var result = await GetByDateData(toDate);
                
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
        /// تصدير التقرير إلى Excel (.xlsx)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ExportToExcel(string reportType, string parameters)
        {
            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("التقرير");
                    
                    // تحويل المعاملات من JSON string إلى Dynamic Object أو Dictionary
                    var paramsDict = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(parameters);

                    // التبديل حسب نوع التقرير
                    switch (reportType)
                    {
                        case "AllCards":
                            var allCardsData = await GetAllCardsData();
                            worksheet.Cell(1, 1).Value = "رقم الشركة";
                            worksheet.Cell(1, 2).Value = "اسم الشركة";
                            worksheet.Cell(1, 3).Value = "العدد الصادر";
                            worksheet.Cell(1, 4).Value = "القيمة الصادرة";
                            worksheet.Cell(1, 5).Value = "العدد الوارد";
                            worksheet.Cell(1, 6).Value = "القيمة الواردة";
                            worksheet.Cell(1, 7).Value = "الفرق";

                            int row = 2;
                            foreach (var item in allCardsData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyId;
                                worksheet.Cell(row, 2).Value = item.CompanyName;
                                worksheet.Cell(row, 3).Value = item.CountOut;
                                worksheet.Cell(row, 4).Value = item.SumOut;
                                worksheet.Cell(row, 5).Value = item.CountIn;
                                worksheet.Cell(row, 6).Value = item.SumIn;
                                worksheet.Cell(row, 7).Value = item.SumOut - item.SumIn; 
                                row++;
                            }
                            break;

                        case "CardsByBatch":
                            int? compIdBatch = !string.IsNullOrEmpty(paramsDict["companyId"]) ? int.Parse(paramsDict["companyId"]) : (int?)null;
                            bool zeroIn = paramsDict.ContainsKey("zeroIn") && bool.Parse(paramsDict["zeroIn"]);
                            var batchData = await GetCardsByBatchData(compIdBatch, zeroIn);

                            worksheet.Cell(1, 1).Value = "رقم الشركة";
                            worksheet.Cell(1, 2).Value = "اسم الشركة";
                            worksheet.Cell(1, 3).Value = "رقم الدفعة";
                            worksheet.Cell(1, 4).Value = "العدد الصادر";
                            worksheet.Cell(1, 5).Value = "القيمة الصادرة";
                            worksheet.Cell(1, 6).Value = "العدد الوارد";
                            worksheet.Cell(1, 7).Value = "القيمة الواردة";

                            row = 2;
                            foreach (var item in batchData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyId;
                                worksheet.Cell(row, 2).Value = item.CompanyName;
                                worksheet.Cell(row, 3).Value = item.BatchNo;
                                worksheet.Cell(row, 4).Value = item.CountOut;
                                worksheet.Cell(row, 5).Value = item.SumOut;
                                worksheet.Cell(row, 6).Value = item.CountIn;
                                worksheet.Cell(row, 7).Value = item.SumIn;
                                row++;
                            }
                            break;

                        case "CardsByBatchAndAmount":
                            int? compIdBatchAmt = !string.IsNullOrEmpty(paramsDict["companyId"]) ? int.Parse(paramsDict["companyId"]) : (int?)null;
                            string batchNoAmt = paramsDict.ContainsKey("batchNo") ? paramsDict["batchNo"] : "";
                            var batchAmtData = await GetCardsByBatchAndAmountData(compIdBatchAmt, batchNoAmt);

                            worksheet.Cell(1, 1).Value = "رقم الشركة";
                            worksheet.Cell(1, 2).Value = "اسم الشركة";
                            worksheet.Cell(1, 3).Value = "رقم الدفعة";
                            worksheet.Cell(1, 4).Value = "العدد الصادر";
                            worksheet.Cell(1, 5).Value = "القيمة الصادرة";
                            worksheet.Cell(1, 6).Value = "العدد الوارد";
                            worksheet.Cell(1, 7).Value = "القيمة الواردة";

                            row = 2;
                            foreach (var item in batchAmtData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyId;
                                worksheet.Cell(row, 2).Value = item.CompanyName;
                                worksheet.Cell(row, 3).Value = item.BatchNo;
                                worksheet.Cell(row, 4).Value = item.CountOut;
                                worksheet.Cell(row, 5).Value = item.SumOut;
                                worksheet.Cell(row, 6).Value = item.CountIn;
                                worksheet.Cell(row, 7).Value = item.SumIn;
                                row++;
                            }
                            break;
                            
                        case "NotInCardDetail":
                            int compIdDtl = int.Parse(paramsDict["companyId"]);
                            string batchNoDtl = paramsDict.ContainsKey("batchNo") ? paramsDict["batchNo"] : "";
                            var notInDtlData = await GetNotInCardDetailData(compIdDtl, batchNoDtl);

                             worksheet.Cell(1, 1).Value = "اسم الشركة";
                             worksheet.Cell(1, 2).Value = "رقم الدفعة";
                             worksheet.Cell(1, 3).Value = "السيريال";
                             worksheet.Cell(1, 4).Value = "القيمة";
                             worksheet.Cell(1, 5).Value = "المبلغ المتبقي";

                             row = 2;
                             foreach(var item in notInDtlData)
                             {
                                 worksheet.Cell(row, 1).Value = item.CompanyName;
                                 worksheet.Cell(row, 2).Value = item.BatchNo;
                                 worksheet.Cell(row, 3).Value = item.Serial;
                                 worksheet.Cell(row, 4).Value = item.Amount;
                                 worksheet.Cell(row, 5).Value = item.RemainingAmount;
                                 row++;
                             }
                            break;

                        case "NotInCardSummary":
                             int compIdSum = int.Parse(paramsDict["companyId"]);
                             string batchNoSum = paramsDict.ContainsKey("batchNo") ? paramsDict["batchNo"] : "";
                             var notInSumData = await GetNotInCardSummaryData(compIdSum, batchNoSum);

                             worksheet.Cell(1, 1).Value = "اسم الشركة";
                             worksheet.Cell(1, 2).Value = "رقم الدفعة";
                             worksheet.Cell(1, 3).Value = "العدد";
                             worksheet.Cell(1, 4).Value = "القيمة";
                             worksheet.Cell(1, 5).Value = "إجمالي القيمة";
                             worksheet.Cell(1, 6).Value = "نوع الكوبون";

                             row = 2;
                             foreach(var item in notInSumData)
                             {
                                 worksheet.Cell(row, 1).Value = item.CompanyName;
                                 worksheet.Cell(row, 2).Value = item.BatchNo;
                                 worksheet.Cell(row, 3).Value = item.Count;
                                 worksheet.Cell(row, 4).Value = item.Amount;
                                 worksheet.Cell(row, 5).Value = item.SumAmount;
                                 worksheet.Cell(row, 6).Value = item.CouponType == 1 ? "كوبونات غير مسلمة" : "فروقات";
                                 row++;
                             }
                            break;

                        case "SumByBatchNo":
                             string batchNoSum2 = paramsDict["batchNo"];
                             var sumBatchData = await GetSumByBatchNoData(batchNoSum2);

                             worksheet.Cell(1, 1).Value = "رقم الشركة";
                             worksheet.Cell(1, 2).Value = "اسم الشركة";
                             worksheet.Cell(1, 3).Value = "عدد الصادر";
                             worksheet.Cell(1, 4).Value = "قيمة الصادر";
                             worksheet.Cell(1, 5).Value = "عدد الوارد";
                             worksheet.Cell(1, 6).Value = "قيمة الوارد";

                             row = 2;
                             foreach(var item in sumBatchData)
                             {
                                 worksheet.Cell(row, 1).Value = item.CompanyId;
                                 worksheet.Cell(row, 2).Value = item.CompanyName;
                                 worksheet.Cell(row, 3).Value = item.CountOut;
                                 worksheet.Cell(row, 4).Value = item.SumOut;
                                 worksheet.Cell(row, 5).Value = item.CountIn;
                                 worksheet.Cell(row, 6).Value = item.SumIn;
                                 row++;
                             }
                            break;
                            
                        case "BetweenDates":
                            DateTime fromDate = DateTime.Parse(paramsDict["fromDate"]);
                            DateTime toDate2 = DateTime.Parse(paramsDict["toDate"]);
                            int? compIdBet = !string.IsNullOrEmpty(paramsDict["companyId"]) ? int.Parse(paramsDict["companyId"]) : (int?)null;
                            string batchNoBet = paramsDict.ContainsKey("batchNo") ? paramsDict["batchNo"] : "";
                            var betData = await GetBetweenDatesData(fromDate, toDate2, compIdBet, batchNoBet);

                            worksheet.Cell(1, 1).Value = "الشركة";
                            worksheet.Cell(1, 2).Value = "رقم الدفعة";
                            worksheet.Cell(1, 3).Value = "الباركود";
                            worksheet.Cell(1, 4).Value = "الإجمالي";
                            worksheet.Cell(1, 5).Value = "السوق";
                            worksheet.Cell(1, 6).Value = "رقم الدفتر";
                            worksheet.Cell(1, 7).Value = "تاريخ الدفتر";
                            worksheet.Cell(1, 8).Value = "تاريخ الادخال";
                            worksheet.Cell(1, 9).Value = "قيمة الكوبون";

                            row = 2;
                            foreach(var item in betData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyName;
                                worksheet.Cell(row, 2).Value = item.BatchNo;
                                worksheet.Cell(row, 3).Value = item.BarcodeSubstring;
                                worksheet.Cell(row, 4).Value = item.TotalAmount;
                                worksheet.Cell(row, 5).Value = item.MarketName;
                                worksheet.Cell(row, 6).Value = item.BookNo;
                                worksheet.Cell(row, 7).Value = item.BookDate.ToShortDateString();
                                worksheet.Cell(row, 8).Value = item.EnterDate.ToShortDateString();
                                worksheet.Cell(row, 9).Value = item.CouponAmount;
                                row++;
                            }
                            break;

                        case "MarketsBetweenDates":
                            DateTime fromDateM = DateTime.Parse(paramsDict["fromDate"]);
                            DateTime toDateM = DateTime.Parse(paramsDict["toDate"]);
                            int? marketIdM = !string.IsNullOrEmpty(paramsDict["marketId"]) ? int.Parse(paramsDict["marketId"]) : (int?)null;
                            var mBetData = await GetMarketsBetweenDatesData(fromDateM, toDateM, marketIdM);

                            worksheet.Cell(1, 1).Value = "رقم السوق";
                            worksheet.Cell(1, 2).Value = "رقم الحساب";
                            worksheet.Cell(1, 3).Value = "اسم السوق";
                            worksheet.Cell(1, 4).Value = "الإجمالي";

                            row = 2;
                            foreach(var item in mBetData)
                            {
                                worksheet.Cell(row, 1).Value = item.MarketId;
                                worksheet.Cell(row, 2).Value = item.AccountNo;
                                worksheet.Cell(row, 3).Value = item.MarketName;
                                worksheet.Cell(row, 4).Value = item.Total;
                                row++;
                            }
                            break;

                        case "SalesNotArrivedDetail":
                            DateTime fromDateS = DateTime.Parse(paramsDict["fromDate"]);
                            DateTime toDateS = DateTime.Parse(paramsDict["toDate"]);
                            int? marketIdS = !string.IsNullOrEmpty(paramsDict["marketId"]) ? int.Parse(paramsDict["marketId"]) : (int?)null;
                            var salesData = await GetSalesNotArrivedDetailData(fromDateS, toDateS, marketIdS);

                            worksheet.Cell(1, 1).Value = "السوق";
                            worksheet.Cell(1, 2).Value = "الكاشير";
                            worksheet.Cell(1, 3).Value = "رقم الصندوق";
                            worksheet.Cell(1, 4).Value = "رقم الفاتورة";
                            worksheet.Cell(1, 5).Value = "التاريخ";
                            worksheet.Cell(1, 6).Value = "اسم الشركة";
                            worksheet.Cell(1, 7).Value = "الباركود";
                            worksheet.Cell(1, 8).Value = "المبلغ";

                            row = 2;
                            foreach(var item in salesData)
                            {
                                worksheet.Cell(row, 1).Value = item.MarketName;
                                worksheet.Cell(row, 2).Value = item.CashierName;
                                worksheet.Cell(row, 3).Value = item.PosNo;
                                worksheet.Cell(row, 4).Value = item.ReceiptNo;
                                worksheet.Cell(row, 5).Value = item.SlipDate;
                                worksheet.Cell(row, 6).Value = item.CompanyName;
                                worksheet.Cell(row, 7).Value = item.Barcode;
                                worksheet.Cell(row, 8).Value = item.Amount;
                                row++;
                            }
                            break;

                        case "SalesNotArrivedSummary":
                             DateTime fromDateSS = DateTime.Parse(paramsDict["fromDate"]);
                             DateTime toDateSS = DateTime.Parse(paramsDict["toDate"]);
                             int? marketIdSS = !string.IsNullOrEmpty(paramsDict["marketId"]) ? int.Parse(paramsDict["marketId"]) : (int?)null;
                             var salesSumData = await GetSalesNotArrivedSummaryData(fromDateSS, toDateSS, marketIdSS);

                             worksheet.Cell(1, 1).Value = "رقم الفرع";
                             worksheet.Cell(1, 2).Value = "اسم السوق";
                             worksheet.Cell(1, 3).Value = "العدد";
                             worksheet.Cell(1, 4).Value = "الإجمالي";

                             row = 2;
                             foreach(var item in salesSumData)
                             {
                                 worksheet.Cell(row, 1).Value = item.BranchNo;
                                 worksheet.Cell(row, 2).Value = item.MarketName;
                                 worksheet.Cell(row, 3).Value = item.Count;
                                 worksheet.Cell(row, 4).Value = item.Total;
                                 row++;
                             }
                            break;
                            
                         case "SearchByMarket":
                            int marketIdSch = int.Parse(paramsDict["marketId"]);
                            var searchData = await GetSearchByMarketData(marketIdSch);

                            worksheet.Cell(1, 1).Value = "رقم السوق";
                            worksheet.Cell(1, 2).Value = "اسم السوق";
                            worksheet.Cell(1, 3).Value = "رقم الدفتر";
                            worksheet.Cell(1, 4).Value = "تاريخ الدفتر";
                            worksheet.Cell(1, 5).Value = "تاريخ الإدخال";
                            worksheet.Cell(1, 6).Value = "العدد";
                            worksheet.Cell(1, 7).Value = "القيمة";

                            row = 2;
                            foreach(var item in searchData)
                            {
                                worksheet.Cell(row, 1).Value = item.MarketId;
                                worksheet.Cell(row, 2).Value = item.MarketName;
                                worksheet.Cell(row, 3).Value = item.BookNo;
                                worksheet.Cell(row, 4).Value = item.BookDate.ToShortDateString();
                                worksheet.Cell(row, 5).Value = item.EnterDate.ToShortDateString();
                                worksheet.Cell(row, 6).Value = item.Count;
                                worksheet.Cell(row, 7).Value = item.Amount;
                                row++;
                            }
                            break;

                         case "PrintBook":
                            int marketIdPb = int.Parse(paramsDict["marketId"]);
                            string bookNoPb = paramsDict["bookNo"];
                            DateTime bookDatePb = DateTime.Parse(paramsDict["bookDate"]);
                            DateTime enterDatePb = DateTime.Parse(paramsDict["enterDate"]);
                            var bookData = await GetPrintBookData(marketIdPb, bookNoPb, bookDatePb, enterDatePb);

                            worksheet.Cell(1, 1).Value = "اسم السوق";
                            worksheet.Cell(1, 2).Value = "رقم الدفتر";
                            worksheet.Cell(1, 3).Value = "تاريخ الكتاب";
                            worksheet.Cell(1, 4).Value = "اسم الشركة";
                            worksheet.Cell(1, 5).Value = "رقم الكتاب";
                            worksheet.Cell(1, 6).Value = "قيمة الفئة";
                            worksheet.Cell(1, 7).Value = "العدد";
                            worksheet.Cell(1, 8).Value = "الإجمالي";

                            row = 2;
                            foreach(var item in bookData)
                            {
                                worksheet.Cell(row, 1).Value = item.MarketDesc;
                                worksheet.Cell(row, 2).Value = item.BookNo;
                                worksheet.Cell(row, 3).Value = item.BookDate.ToShortDateString();
                                worksheet.Cell(row, 4).Value = item.CompanyName;
                                worksheet.Cell(row, 5).Value = item.BatchNo;
                                worksheet.Cell(row, 6).Value = item.Amount;
                                worksheet.Cell(row, 7).Value = item.AmountCount;
                                worksheet.Cell(row, 8).Value = item.Total;
                                row++;
                            }
                            break;

                        case "ByDate":
                             DateTime toDateBd = DateTime.Parse(paramsDict["toDate"]);
                             var byDateData = await GetByDateData(toDateBd);

                             worksheet.Cell(1, 1).Value = "رقم الشركة";
                             worksheet.Cell(1, 2).Value = "اسم الشركة";
                             worksheet.Cell(1, 3).Value = "رقم الدفعة";
                             worksheet.Cell(1, 4).Value = "العدد الصادر";
                             worksheet.Cell(1, 5).Value = "القيمة الصادرة";
                             worksheet.Cell(1, 6).Value = "العدد الوارد";
                             worksheet.Cell(1, 7).Value = "القيمة الواردة";

                             row = 2;
                             foreach(var item in byDateData)
                             {
                                 worksheet.Cell(row, 1).Value = item.CompanyId;
                                 worksheet.Cell(row, 2).Value = item.CompanyName;
                                 worksheet.Cell(row, 3).Value = item.BatchNo;
                                 worksheet.Cell(row, 4).Value = item.CountOut;
                                 worksheet.Cell(row, 5).Value = item.SumOut;
                                 worksheet.Cell(row, 6).Value = item.CountIn;
                                 worksheet.Cell(row, 7).Value = item.SumIn;
                                 row++;
                             }
                            break;
                            
                    }

                    // تنسيق الجدول
                    // worksheet.Columns().AdjustToContents(); // Removed to avoid System.Drawing.Common error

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


        #region Auto Inject Feature (InputCardAuto)

        /// <summary>
        /// صفحة الإدخال الآلي للبطاقات
        /// </summary>
        public IActionResult AutoInject()
        {
            var model = new CharityCardInjectModel
            {
                BookDate = DateTime.Today,
                EnterDate = DateTime.Today,
                SearchFromDate = DateTime.Today.AddDays(-1),
                SearchToDate = DateTime.Today
            };
            return View(model);
        }
        // coupons misery
        [HttpPost]
        public async Task<IActionResult> AutoInjectProcess(CharityCardInjectModel model)
        {
            if (!ModelState.IsValid)
                return View("AutoInject", model);

            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        string bookNoInput = (model.BookNo ?? "").Trim();
                        if (string.IsNullOrEmpty(bookNoInput))
                        {
                            ModelState.AddModelError("", "الرجاء إدخال رقم الكتاب");
                            return View("AutoInject", model);
                        }

                        string bookNo = "ش م ن 1/ 28/ " + bookNoInput;

                        // 1️⃣ حذف الجدول المؤقت
                        using (var cmd = new OracleCommand("DELETE FROM MCECARD.AUTOINSERTCARD", connection))
                        {
                            cmd.Transaction = transaction;
                            await cmd.ExecuteNonQueryAsync();
                        }

                        // 2️⃣ إدخال البيانات (النوع 1 + النوع 2 مع Fallback)
                        string insertTempSql = $@"
INSERT INTO MCECARD.AUTOINSERTCARD
(
    CA_ID, CA_RECID, CA_SERIAL, CA_AMOUNT,
    CA_COMPANY, CA_VALID_DT, CA_BARCODE,
    CA_MARKET_ID, CA_ENTER_DATE,
    CA_BOOK_NO, CA_BOOK_DATE, CA_POST
)
SELECT
    0 AS CA_ID,
    ROW_NUMBER() OVER (ORDER BY Q.CA_BARCODE) AS CA_RECID,
    SUBSTR(Q.CA_BARCODE, 9, 6) AS CA_SERIAL,
    Q.CA_AMOUNT,
    SUBSTR(Q.CA_BARCODE, 18, 5) AS CA_COMPANY,
    TO_DATE(
        SUBSTR(Q.CA_BARCODE, 7, 2) ||
        SUBSTR(Q.CA_BARCODE, 5, 2) ||
        SUBSTR(Q.CA_BARCODE, 1, 4),
        'DDMMYYYY'
    ) AS CA_VALID_DT,
    Q.CA_BARCODE,
    DECODE(Q.BRANCHNO,2,216,3,202,4,100,7,225,8,132,Q.BRANCHNO) AS CA_MARKET_ID,
    TO_DATE('{model.EnterDate:dd/MM/yyyy}','DD/MM/YYYY') AS CA_ENTER_DATE,
    '{bookNo}' AS CA_BOOK_NO,
    TO_DATE('{model.BookDate:dd/MM/yyyy}','DD/MM/YYYY') AS CA_BOOK_DATE,
    0 AS CA_POST
FROM
(
    /* النوع 1 : استخدام واحد */
    SELECT
        POS.PAYVALUECHECKNUMBER AS CA_BARCODE,
        TO_NUMBER(SUBSTR(POS.PAYVALUECHECKNUMBER,15,3)) AS CA_AMOUNT,
        POS.BRANCHNO
    FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT POS
    JOIN MARKETSPOS.ARMYCOUPON_INFO INFO
        ON INFO.AC_ID = POS.PAYVALUECHECKNUMBER
    WHERE INFO.AC_TYPE = 1
      AND INFO.AC_CHKINMCEHQ = 1
      AND POS.RECEIPTTYPE = 1
      AND POS.CURDATETIME BETWEEN
            TO_DATE('{model.SearchFromDate:dd/MM/yyyy} 00:00:00','DD/MM/YYYY HH24:MI:SS')
        AND TO_DATE('{model.SearchToDate:dd/MM/yyyy} 23:59:59','DD/MM/YYYY HH24:MI:SS')
      AND POS.PAYVALUECHECKNUMBER NOT IN
          (SELECT CA_BARCODE FROM MCECARD.CARDS_MANUAL_CHECK)

    UNION ALL

    /* النوع 2 : متعدد الاستخدام (LOG + POS Fallback) */
    SELECT
        R.CA_BARCODE,
        R.CA_AMOUNT,
        R.BRANCHNO
    FROM
    (
        /* LOG */
        SELECT
            L.coupon_barcode AS CA_BARCODE,
            SUM(L.used_amount) AS CA_AMOUNT,
            P.branchno
        FROM
        (
            SELECT
                COALESCE(new_ac_id, old_ac_id) AS coupon_barcode,
                (NVL(old_ac_balance,0) - NVL(new_ac_balance,0)) AS used_amount,
                op_date
            FROM MARKETSPOS.ARMYCOUPON_INFO_LOG
            WHERE NVL(old_ac_balance,0) > NVL(new_ac_balance,0)
        ) L
        JOIN MARKETSPOS.ARMYCOUPON_POSRECEIPT P
            ON P.payvaluechecknumber = L.coupon_barcode
           AND L.op_date BETWEEN
               P.curdatetime - INTERVAL '400' SECOND
           AND P.curdatetime + INTERVAL '400' SECOND
        JOIN MARKETSPOS.ARMYCOUPON_INFO I
            ON I.ac_id = L.coupon_barcode
        WHERE I.ac_type = 2
          AND I.ac_chkinmcehq = 1
          AND P.receipttype = 1
          AND P.curdatetime BETWEEN
                TO_DATE('{model.SearchFromDate:dd/MM/yyyy} 00:00:00','DD/MM/YYYY HH24:MI:SS')
            AND TO_DATE('{model.SearchToDate:dd/MM/yyyy} 23:59:59','DD/MM/YYYY HH24:MI:SS')
        GROUP BY L.coupon_barcode, P.branchno

        UNION ALL

        /* POS Fallback */
        SELECT
            POS.payvaluechecknumber AS CA_BARCODE,
            SUM(
                CASE
                    WHEN NVL(POS.netvalue,0) < NVL(POS.payvaluecheck,0)
                    THEN NVL(POS.netvalue,0)
                    ELSE NVL(POS.payvaluecheck,0)
                END
            ) AS CA_AMOUNT,
            POS.branchno
        FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT POS
        JOIN MARKETSPOS.ARMYCOUPON_INFO INFO
            ON INFO.ac_id = POS.payvaluechecknumber
        WHERE INFO.ac_type = 2
          AND INFO.ac_chkinmcehq = 1
          AND POS.receipttype = 1
          AND POS.curdatetime BETWEEN
                TO_DATE('{model.SearchFromDate:dd/MM/yyyy} 00:00:00','DD/MM/YYYY HH24:MI:SS')
            AND TO_DATE('{model.SearchToDate:dd/MM/yyyy} 23:59:59','DD/MM/YYYY HH24:MI:SS')
          AND NOT EXISTS
          (
              SELECT 1
              FROM MARKETSPOS.ARMYCOUPON_INFO_LOG L
              WHERE COALESCE(L.new_ac_id,L.old_ac_id) = POS.payvaluechecknumber
                AND NVL(L.old_ac_balance,0) > NVL(L.new_ac_balance,0)
          )
        GROUP BY POS.payvaluechecknumber, POS.branchno
    ) R
    WHERE R.CA_AMOUNT > 0
) Q
ORDER BY Q.CA_BARCODE";

                        using (var cmd = new OracleCommand(insertTempSql, connection))
                        {
                            cmd.Transaction = transaction;
                            await cmd.ExecuteNonQueryAsync();
                        }

                        // 3️⃣ التحقق من وجود بيانات
                        int tempCount;
                        using (var cmd = new OracleCommand("SELECT COUNT(*) FROM MCECARD.AUTOINSERTCARD", connection))
                        {
                            cmd.Transaction = transaction;
                            tempCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                        }

                        if (tempCount == 0)
                        {
                            model.Message = "لا توجد بيانات جديدة للترحيل في الفترة المحددة";
                            model.IsSuccess = false;
                            return View("AutoInject", model);
                        }

                        // 4️⃣ Max ID
                        long maxId;
                        using (var cmd = new OracleCommand(
                            "SELECT NVL(MAX(CA_ID),0) FROM MCECARD.CARDS_MANUAL_CHECK",
                            connection))
                        {
                            cmd.Transaction = transaction;
                            maxId = Convert.ToInt64(await cmd.ExecuteScalarAsync());
                        }

                        // 5️⃣ إدخال الجدول النهائي
                        string insertMainSql = $@"
INSERT INTO MCECARD.CARDS_MANUAL_CHECK
(
    CA_ID, CA_RECID, CA_SERIAL, CA_AMOUNT,
    CA_COMPANY, CA_VALID_DT, CA_BARCODE,
    CA_MARKET_ID, CA_ENTER_DATE,
    CA_BOOK_NO, CA_BOOK_DATE, CA_POST
)
SELECT
    {maxId} + CA_RECID,
    CA_RECID, CA_SERIAL, CA_AMOUNT,
    CA_COMPANY, CA_VALID_DT, CA_BARCODE,
    CA_MARKET_ID, CA_ENTER_DATE,
    CA_BOOK_NO, CA_BOOK_DATE, CA_POST
FROM MCECARD.AUTOINSERTCARD
ORDER BY CA_RECID";

                        using (var cmd = new OracleCommand(insertMainSql, connection))
                        {
                            cmd.Transaction = transaction;
                            await cmd.ExecuteNonQueryAsync();
                        }

                        // 6️⃣ تحديث حالة الكوبونات
                        string updateInfoSql = @"
UPDATE MARKETSPOS.ARMYCOUPON_INFO INFO
SET AC_CHKINMCEHQ = 0
WHERE AC_CHKINMCEHQ = 1
  AND EXISTS (
      SELECT 1 FROM MCECARD.AUTOINSERTCARD A
      WHERE A.CA_BARCODE = INFO.AC_ID
  )
  AND (INFO.AC_TYPE = 1 OR (INFO.AC_TYPE = 2 AND INFO.AC_BALANCE = 0))";

                        using (var cmd = new OracleCommand(updateInfoSql, connection))
                        {
                            cmd.Transaction = transaction;
                            await cmd.ExecuteNonQueryAsync();
                        }

                        // ✅ حساب عدد الكوبونات من كل نوع
                        int type1Count = 0;
                        int type2LogCount = 0;
                        int type2PosCount = 0;

                        // عدد النوع 1
                        string countType1Sql = @"
SELECT COUNT(DISTINCT A.CA_BARCODE)
FROM MCECARD.AUTOINSERTCARD A
JOIN MARKETSPOS.ARMYCOUPON_INFO INFO ON INFO.AC_ID = A.CA_BARCODE
WHERE INFO.AC_TYPE = 1";

                        using (var cmd = new OracleCommand(countType1Sql, connection))
                        {
                            cmd.Transaction = transaction;
                            type1Count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                        }

                        // عدد النوع 2 من LOG
                        string countType2LogSql = @"
SELECT COUNT(DISTINCT A.CA_BARCODE)
FROM MCECARD.AUTOINSERTCARD A
JOIN MARKETSPOS.ARMYCOUPON_INFO INFO ON INFO.AC_ID = A.CA_BARCODE
WHERE INFO.AC_TYPE = 2
  AND EXISTS (
      SELECT 1 
      FROM MARKETSPOS.ARMYCOUPON_INFO_LOG L
      WHERE COALESCE(L.new_ac_id, L.old_ac_id) = A.CA_BARCODE
        AND NVL(L.old_ac_balance, 0) > NVL(L.new_ac_balance, 0)
  )";

                        using (var cmd = new OracleCommand(countType2LogSql, connection))
                        {
                            cmd.Transaction = transaction;
                            type2LogCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                        }

                        // عدد النوع 2 من POS (Fallback)
                        string countType2PosSql = @"
SELECT COUNT(DISTINCT A.CA_BARCODE)
FROM MCECARD.AUTOINSERTCARD A
JOIN MARKETSPOS.ARMYCOUPON_INFO INFO ON INFO.AC_ID = A.CA_BARCODE
WHERE INFO.AC_TYPE = 2
  AND NOT EXISTS (
      SELECT 1 
      FROM MARKETSPOS.ARMYCOUPON_INFO_LOG L
      WHERE COALESCE(L.new_ac_id, L.old_ac_id) = A.CA_BARCODE
        AND NVL(L.old_ac_balance, 0) > NVL(L.new_ac_balance, 0)
  )";

                        using (var cmd = new OracleCommand(countType2PosSql, connection))
                        {
                            cmd.Transaction = transaction;
                            type2PosCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                        }

                        transaction.Commit();

                        // رسالة النجاح مع التفاصيل
                        int totalCount = type1Count + type2LogCount + type2PosCount;
                        model.Message = $"تمت العملية بنجاح ✅\n\n" +
                                        $"📊 إجمالي الكوبونات المسحوبة: {totalCount}\n" +
                                        $"├─ النوع 1 (استخدام واحد): {type1Count}\n" +
                                        $"├─ النوع 2 من LOG: {type2LogCount}\n" +
                                        $"└─ النوع 2 من POS (Fallback): {type2PosCount}\n";

                        if (type2PosCount > 0)
                        {
                            model.Message += "\n⚠ تنبيه: تم احتساب بعض الكوبونات متعددة الاستخدام من POS لعدم وجود LOG.";
                        }

                        model.IsSuccess = true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        model.Message = $"حدث خطأ وتم التراجع عن العملية: {ex.Message}";
                        model.IsSuccess = false;
                        _logger.LogError(ex, "AutoInjectProcess Error");
                    }
                }
            }

            return View("AutoInject", model);
        }
        public async Task<IActionResult> AutoInjectReports(string bookNo, DateTime bookDate)
        {
            string monthYear = bookDate.ToString("MM/yyyy");
            string year = bookDate.Year.ToString();
            string month = bookDate.Month.ToString("00");

            string bookNoInput = (bookNo ?? "").Trim();
            // Don't prepend prefix, use LIKE in query to find matches
            bookNo = bookNoInput;

            // 1. Market Report
            var marketReport = new List<AutoInjectMarketReportModel>();
            string sqlMarket = $@"
                SELECT CA_MARKET_ID, MARKETSDATA.GetMarketDesc(CA_MARKET_ID) MarketName, Count(DISTINCT CA_BARCODE) CNT, Sum(to_number(CA_AMOUNT)) Total 
                FROM MCECARD.CARDS_MANUAL_CHECK 
                WHERE TO_CHAR(CA_BOOK_DATE, 'MM/YYYY') = '{monthYear}' 
                AND CA_BOOK_NO LIKE '%{bookNo}'
                GROUP BY CA_MARKET_ID 
                ORDER BY 4 DESC";

            using (var conn = new OracleConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (var cmd = new OracleCommand(sqlMarket, conn))
                {
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            marketReport.Add(new AutoInjectMarketReportModel
                            {
                                MarketId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                MarketName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                Count = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                                Total = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3))
                            });
                        }
                    }
                }
            }

            // 2. Company Report
            var companyReport = new List<AutoInjectCompanyReportModel>();
            string sqlCompany = $@"
                  SELECT B.CH_COMPANY, MCECARD.GetComDesc(B.CH_COMPANY) CoName, B.CH_BATCH_NO, Count(DISTINCT A.CA_BARCODE) CNT, Sum(to_number(A.CA_AMOUNT)) Total 
                FROM MCECARD.CARDS_MANUAL_CHECK A 
                inner JOIN MCECARD.CHARITY_CARDS B ON B.CH_BARCODE = A.CA_BARCODE 
                WHERE TO_CHAR(A.CA_BOOK_DATE, 'MM/YYYY') = '{monthYear}' 
                AND A.CA_BOOK_NO LIKE '%{bookNo}'
                GROUP BY B.CH_BATCH_NO, B.CH_COMPANY 
                ORDER BY 1, 3
                
                ";

            using (var conn = new OracleConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (var cmd = new OracleCommand(sqlCompany, conn))
                {
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            companyReport.Add(new AutoInjectCompanyReportModel
                            {
                                CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                CompanyName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                BatchNo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                Count = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                                Total = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4))
                            });
                        }
                    }
                }
            }
            
            ViewBag.BookNo = bookNo;
            ViewBag.BookDate = bookDate;
            ViewBag.CompanyReport = companyReport;

            return View(marketReport);
        }

        private async Task ExecuteNonQueryAsync(string sql)
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var command = new OracleCommand(sql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        private async Task<T> GetScalarValueAsync<T>(string sql)
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var command = new OracleCommand(sql, connection))
                {
                    var result = await command.ExecuteScalarAsync();
                    if (result == null || result == DBNull.Value)
                        return default;
                    return (T)Convert.ChangeType(result, typeof(T));
                }
            }
        }
        #endregion

    }
}
