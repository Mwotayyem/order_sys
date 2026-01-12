using Microsoft.AspNetCore.Authorization;
using MCE_Electronic_Orders.Auth;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;


namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "comrades_inquiry,orange_comrades_inquiry,receive_comrades,sales_invoices_inquiry,admin")]
    public class MepsController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ModelContext _context;
        private readonly string _connectionString;
        private readonly ILoggerFactory _loggerFactory;


        public MepsController(ModelContext context, IConfiguration configuration, ILoggerFactory loggerFactory)

        {
            _context = context;
            _configuration = configuration;
            _loggerFactory = loggerFactory;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
        }


        //[HttpGet]
        //public async Task<IActionResult> Search()
        //{
        //    // جلب قائمة الأسواق
        //    var markets = await _context.OrdersMarkets
        //        .Where(m => m.ActiveFlag == 1)
        //        .OrderBy(m => m.MarketName)
        //        .Select(m => new SelectListItem
        //        {
        //            Value = m.MarketId.ToString(),
        //            Text = m.MarketName
        //        })
        //        .ToListAsync();

        //    ViewBag.Markets = markets;

        //    var viewModel = new MepsSearchViewModel();

        //    return View(viewModel);
        //}
        [HttpGet]
        [Authorize(Roles = "sales_invoices_inquiry,admin")]
        public async Task<IActionResult> Search()
        {
            // استدعاء الأسواق باستخدام MarketHelper
            var helper = new MarketHelper(_connectionString, _loggerFactory.CreateLogger<MarketHelper>());
            var markets = await helper.GetMarketsAsync();

            if (markets == null || !markets.Any())
            {
                markets = new List<SelectListItem>
                    {
                        new SelectListItem { Text = "لا توجد أسواق متاحة", Value = "" }
                    };
            }

            ViewBag.Markets = markets;

            var viewModel = new MepsSearchViewModel();
            return View(viewModel);
        }


        private async Task<List<SelectListItem>> GetMarketsListAsync()
        {
            using (var connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                            SELECT DISTINCT 
                                MARKET_ID,
                                MARKET_NAME
                            FROM MARKETSDATA.ALL_MARKETS_POS
                            ORDER BY MARKET_NAME";

                    var markets = new List<SelectListItem>();
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            markets.Add(new SelectListItem
                            {
                                Value = reader["MARKET_ID"].ToString(),
                                Text = reader["MARKET_NAME"].ToString()
                            });
                        }
                    }
                    return markets;
                }
            }
        }


        [HttpPost]
        [Authorize(Roles = "sales_invoices_inquiry,admin")]
        public async Task<JsonResult> SearchResults(MepsSearchViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "البيانات غير صحيحة" });
            }

            try
            {
                var marketSummary = new List<MarketSummaryResult>();
                var companyPercentages = new List<CompanyPercentageResult>();

                using (var connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await connection.OpenAsync();

                    // أولاً: تنفيذ البروسيجر الموجود كما هو
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.CommandText = "COMMDIV.SP_GET_PERCENTAGE";

                        // إعداد قائمة الأسواق كنص مفصول بفاصلة
                        string branchNos = null;
                        if (model.SelectedMarketIds != null && model.SelectedMarketIds.Any())
                        {
                            branchNos = string.Join(",", model.SelectedMarketIds);
                        }

                        // إضافة معاملات الدخل
                        command.Parameters.Add(new OracleParameter("p_from_date", OracleDbType.Date)
                        {
                            Value = model.FromDate.HasValue ? (object)model.FromDate.Value : DBNull.Value
                        });

                        command.Parameters.Add(new OracleParameter("p_to_date", OracleDbType.Date)
                        {
                            Value = model.ToDate.HasValue ? (object)model.ToDate.Value.AddDays(1).AddSeconds(-1) : DBNull.Value
                        });

                        command.Parameters.Add(new OracleParameter("p_branch_nos", OracleDbType.Varchar2)
                        {
                            Value = string.IsNullOrEmpty(branchNos) ? DBNull.Value : (object)branchNos
                        });

                        command.Parameters.Add(new OracleParameter("p_min_net_value", OracleDbType.Decimal)
                        {
                            Value = model.NetValueFilter.HasValue ? (object)model.NetValueFilter.Value : DBNull.Value
                        });

                        // معاملات الإخراج للتقريرين
                        var marketCursorParameter = new OracleParameter("p_market_cursor", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        command.Parameters.Add(marketCursorParameter);

                        var companyCursorParameter = new OracleParameter("p_company_cursor", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        command.Parameters.Add(companyCursorParameter);

                        var detailsCursorParameter = new OracleParameter("p_details_cursor", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        command.Parameters.Add(detailsCursorParameter);

                        // تنفيذ البروسيجر
                        await command.ExecuteNonQueryAsync();

                        // قراءة تقرير ملخص الأسواق
                        using (var reader = ((OracleRefCursor)marketCursorParameter.Value).GetDataReader())
                        {
                            while (await reader.ReadAsync())
                            {
                                marketSummary.Add(new MarketSummaryResult
                                {
                                    MarketName = reader["MARKET_NAME"]?.ToString() ?? "",
                                    InvoiceCount = Convert.ToInt32(reader["INVOICE_COUNT"]),
                                    TotalNetValue = Convert.ToDecimal(reader["TOTAL_NETVALUE"])
                                });
                            }
                        }

                        // قراءة تقرير نسب الشركات
                        using (var reader = ((OracleRefCursor)companyCursorParameter.Value).GetDataReader())
                        {
                            while (await reader.ReadAsync())
                            {
                                companyPercentages.Add(new CompanyPercentageResult
                                {
                                    CompanyName = reader["COMP_NAME"]?.ToString() ?? "",
                                    Percentage = Convert.ToDecimal(reader["PERCENTAGE"])
                                });
                            }
                        }
                    }

                    // ثانياً: الحصول على تاريخ آخر تحديث للأسواق الموجودة في النتائج فقط
                    if (marketSummary.Any())
                    {
                        var marketNames = marketSummary.Select(m => m.MarketName).ToList();

                        var marketStoreCodeMap = await _context.OrdersMarkets
                            .Where(m => m.ActiveFlag == 1 && marketNames.Contains(m.MarketName))
                            .ToDictionaryAsync(m => m.MarketName, m => m.StoreCode.ToString());

                        var marketWarnings = new List<string>();

                        if (marketStoreCodeMap.Any())
                        {
                            foreach (var market in marketSummary)
                            {
                                if (marketStoreCodeMap.TryGetValue(market.MarketName, out string storeCode))
                                {
                                    using (var lastUpdateCmd = connection.CreateCommand())
                                    {
                                        lastUpdateCmd.CommandType = CommandType.StoredProcedure;
                                        lastUpdateCmd.CommandText = "COMMDIV.GET_LAST_DATA_UPDATE";

                                        lastUpdateCmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value = Convert.ToInt32(storeCode);
                                        lastUpdateCmd.Parameters.Add("p_date", OracleDbType.Date).Direction = ParameterDirection.Output;

                                        await lastUpdateCmd.ExecuteNonQueryAsync();

                                        var result = lastUpdateCmd.Parameters["p_date"].Value;
                                        if (result != DBNull.Value)
                                        {
                                            var oracleDate = (Oracle.ManagedDataAccess.Types.OracleDate)result;
                                            if (!oracleDate.IsNull)
                                            {
                                                var lastUpdateDate = oracleDate.Value;
                                                market.LastUpdateDate = lastUpdateDate;

                                                // ✅ التحقق من أن تاريخ النهاية أكبر من آخر تحديث
                                                if (model.ToDate.HasValue && model.ToDate.Value.Date > lastUpdateDate.Date)
                                                {
                                                    marketWarnings.Add($"⚠️ السوق ({market.MarketName}) آخر تحديث له هو بتاريخ {lastUpdateDate:dd/MM/yyyy}، والتاريخ المدخل أكبر منه ({model.ToDate:dd/MM/yyyy}). يرجى التأكد من اختيار تاريخ صالح.");
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        // 🔔 إذا في تنبيهات، رجعها للمستخدم
                        if (marketWarnings.Any())
                        {
                            return Json(new
                            {
                                success = false,
                                message = string.Join("<br/>", marketWarnings)
                            });
                        }
                    }
                }

                return Json(new
                {
                    success = true,
                    marketSummary = marketSummary,
                    companyPercentages = companyPercentages,
                    marketCount = marketSummary.Count,
                    companyCount = companyPercentages.Count
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "حدث خطأ أثناء جلب البيانات: " + ex.Message
                });
            }
        }


        [HttpPost]
        [Authorize(Roles = "store_dispensing,admin")]
        public async Task<JsonResult> GetInvoiceDetails(MepsSearchViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "البيانات غير صحيحة" });
            }

            try
            {
                var invoiceDetails = new List<InvoiceDetailResult>();

                using (var connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await connection.OpenAsync();

                    using (var command = connection.CreateCommand())
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.CommandText = "COMMDIV.SP_GET_INVOICE_DETAILS";

                        // إعداد قائمة أكواد الأسواق
                        string marketCodes = null;
                        if (model.SelectedMarketIds != null && model.SelectedMarketIds.Any())
                        {
                            marketCodes = string.Join(",", model.SelectedMarketIds);
                        }

                        // إضافة معاملات الدخل
                        command.Parameters.Add(new OracleParameter("p_from_date", OracleDbType.Date)
                        {
                            Value = model.FromDate.HasValue ? (object)model.FromDate.Value : DBNull.Value
                        });

                        command.Parameters.Add(new OracleParameter("p_to_date", OracleDbType.Date)
                        {
                            Value = model.ToDate.HasValue ? (object)model.ToDate.Value.AddDays(1).AddSeconds(-1) : DBNull.Value
                        });

                        command.Parameters.Add(new OracleParameter("p_market_codes", OracleDbType.Varchar2)
                        {
                            Value = string.IsNullOrEmpty(marketCodes) ? DBNull.Value : (object)marketCodes
                        });

                        command.Parameters.Add(new OracleParameter("p_min_net_value", OracleDbType.Decimal)
                        {
                            Value = model.NetValueFilter.HasValue ? (object)model.NetValueFilter.Value : DBNull.Value
                        });

                        // معامل الإخراج
                        var detailsCursorParameter = new OracleParameter("p_details_cursor", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        command.Parameters.Add(detailsCursorParameter);

                        // تنفيذ البروسيجر
                        await command.ExecuteNonQueryAsync();

                        // قراءة النتائج
                        using (var reader = ((OracleRefCursor)detailsCursorParameter.Value).GetDataReader())
                        {
                            while (await reader.ReadAsync())
                            {
                                invoiceDetails.Add(new InvoiceDetailResult
                                {
                                    MarketName = reader["MARKET_NAME"]?.ToString() ?? "",
                                    StoreCode = Convert.ToInt32(reader["STORE_CODE"]),
                                    ReceiptNo = Convert.ToInt32(reader["RECEIPTNO"]),
                                    PosNo = Convert.ToInt32(reader["POSNO"]),
                                    BranchNo = Convert.ToInt32(reader["BRANCHNO"]),
                                    InvoiceDate = Convert.ToDateTime(reader["CURDATETIME"]),
                                    Total = Convert.ToDecimal(reader["TOTAL"]),
                                    DiscountValue = Convert.ToDecimal(reader["DISCOUNTVALUE"]),
                                    DiscountPercent = Convert.ToDecimal(reader["DISCOUNT_PERCENT"]),
                                    NetValue = Convert.ToDecimal(reader["NETVALUE"]),
                                    PayValueCheck = Convert.ToDecimal(reader["PAYVALUECHECK"]),
                                    PayValueVisa = Convert.ToDecimal(reader["PAYVALUEVISA"])
                                });
                            }
                        }
                    }
                }

                return Json(new
                {
                    success = true,
                    data = invoiceDetails,
                    count = invoiceDetails.Count
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "حدث خطأ أثناء جلب التفاصيل: " + ex.Message
                });
            }
        }
        private async Task<DateTime?> GetLastDataUpdateAsync(int marketId)
        {
            try
            {
                using var con = new OracleConnection(_connectionString);
                using var cmd = new OracleCommand("COMMDIV.GET_LAST_DATA_UPDATE", con);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value = marketId;
                cmd.Parameters.Add("p_date", OracleDbType.Date).Direction = ParameterDirection.Output;

                await con.OpenAsync();
                await cmd.ExecuteNonQueryAsync();

                var result = cmd.Parameters["p_date"].Value;
                return result == DBNull.Value ? null : (DateTime?)((Oracle.ManagedDataAccess.Types.OracleDate)result).Value;

            }
            catch (Exception ex)
            {
                // تسجيل الخطأ
                return null;
            }
        }


        //private async Task<List<SearchResult>> GetDetailedResults(OracleConnection connection, MepsSearchViewModel model)
        //{
        //    var results = new List<SearchResult>();

        //    using (var command = connection.CreateCommand())
        //    {
        //        var sql = @"
        //            SELECT 
        //                R.CURYEAR,
        //                R.BRANCHNO AS MARKET_ID,
        //                M.MARKET_NAME,
        //                R.POSNO,
        //                R.RECEIPTNO,
        //                R.CUSTNO,
        //                R.TOTAL,
        //                R.DISCOUNTVALUE,
        //                CASE 
        //                    WHEN R.TOTAL > 0 THEN ROUND((R.DISCOUNTVALUE / R.TOTAL) * 100, 2)
        //                    ELSE 0 
        //                END AS DISCOUNT_PERCENT,
        //                R.NETVALUE,
        //                R.CURDATETIME
        //            FROM ALL_MCE.TBL_IN_POSRECEIPT R
        //            JOIN ALL_MCE.TBL_MARKETS M ON R.BRANCHNO = M.STORE_CODE
        //            WHERE R.RECEIPTTYPE = 1";

        //        var parameters = new List<OracleParameter>();

        //        if (model.FromDate.HasValue)
        //        {
        //            sql += " AND R.CURDATETIME >= :fromDate";
        //            parameters.Add(new OracleParameter("fromDate", model.FromDate.Value));
        //        }

        //        if (model.ToDate.HasValue)
        //        {
        //            sql += " AND R.CURDATETIME <= :toDate";
        //            parameters.Add(new OracleParameter("toDate", model.ToDate.Value.AddDays(1).AddSeconds(-1)));
        //        }

        //        if (model.SelectedMarketIds != null && model.SelectedMarketIds.Any())
        //        {
        //            var inClause = string.Join(",", model.SelectedMarketIds.Select((_, i) => $":market{i}"));
        //            sql += $" AND R.BRANCHNO IN ({inClause})";

        //            for (int i = 0; i < model.SelectedMarketIds.Count; i++)
        //            {
        //                parameters.Add(new OracleParameter($"market{i}", model.SelectedMarketIds[i]));
        //            }
        //        }

        //        if (model.NetValueFilter.HasValue)
        //        {
        //            sql += " AND R.NETVALUE >= :netValue";
        //            parameters.Add(new OracleParameter("netValue", model.NetValueFilter.Value));
        //        }

        //        sql += " ORDER BY R.CURDATETIME DESC";

        //        command.CommandText = sql;
        //        command.Parameters.AddRange(parameters.ToArray());

        //        using (var reader = await command.ExecuteReaderAsync())
        //        {
        //            while (await reader.ReadAsync())
        //            {
        //                results.Add(new SearchResult
        //                {
        //                    CurYear = Convert.ToInt32(reader["CURYEAR"]),
        //                    MarketId = Convert.ToInt32(reader["MARKET_ID"]),
        //                    MarketName = reader["MARKET_NAME"]?.ToString() ?? "",
        //                    PosNo = reader["POSNO"]?.ToString() ?? "",
        //                    ReceiptNo = reader["RECEIPTNO"]?.ToString() ?? "",
        //                    CustNo = reader["CUSTNO"]?.ToString() ?? "",
        //                    Total = Convert.ToDecimal(reader["TOTAL"]),
        //                    DiscountValue = Convert.ToDecimal(reader["DISCOUNTVALUE"]),
        //                    DiscountPercent = Convert.ToDecimal(reader["DISCOUNT_PERCENT"]),
        //                    NetValue = Convert.ToDecimal(reader["NETVALUE"]),
        //                    CreatedDate = Convert.ToDateTime(reader["CURDATETIME"])
        //                });
        //            }
        //        }
        //    }

        //    return results;
        //}
        // GET: Meps
        [Authorize(Roles = "comrades_inquiry,admin")]
        public async Task<IActionResult> Index()
        {
            var logger = _loggerFactory.CreateLogger<MarketHelper>();
            var helper = new MarketHelper(_connectionString, logger);

            var markets = await helper.GetMarketsAsync();

            if (markets == null || !markets.Any())
            {
                markets = new List<SelectListItem>
                {
                    new SelectListItem { Text = "لا توجد أسواق متاحة", Value = "" }
                };
            }

            ViewBag.MarketsList = new SelectList(markets, "Value", "Text");
            return View();
        }


        [HttpPost]
        [Authorize(Roles = "comrades_inquiry,admin")]
        public async Task<IActionResult> Index(decimal natNo)
        {
            if (natNo.ToString().Length == 10)
            {
                var results = await (from master in _context.MepsMasters
                                     join detail in _context.MepsDetails
                                     on master.NatNo equals detail.NatNo
                                     where master.NatNo == natNo
                                     select new meps_mixs
                                     {
                                         NatNo = master.NatNo,
                                         FullName = master.FullName,
                                         Phone = detail.Phone,
                                         NewMarket2 = detail.NewMarket2,
                                         FullPerso = detail.FullPerso,
                                         Flag = detail.Flag
                                     }).ToListAsync();

                if (results.Any())
                {
                    return View(results);
                }
                else
                {
                    ViewBag.Message = "No records found";
                    return View(new List<meps_mixs>());
                }
            }
            else
            {
                ViewBag.Message = "NatNo must be 10 digits";
                return View(new List<meps_mixs>());
            }
        }

        [HttpPost]
        public JsonResult GetNationalIdByDetails(decimal rno, decimal bno, decimal posno, string CURYEAR)
        {
            try
            {
                // استخدام سلسلة الاتصال من appsettings.json
                var connectionString = _configuration.GetConnectionString("DefaultConnection");

                using (var connection = new OracleConnection(connectionString))
                {
                    connection.Open();

                    string query = "SELECT DISTINCT NATIONAL_ID " +
                                   "FROM marketspos.ARMYCARD_POSRECEIPT " +
                                   "WHERE CURYEAR =" + CURYEAR + " " + "AND POSNO =" + posno + " " +
                                   "AND RECEIPTNO = " + rno + " " +
                                   "AND BRANCHNO = " + bno;

                    using (var command = new OracleCommand(query, connection))
                    {
                        var nationalId = command.ExecuteScalar();

                        if (nationalId != null)
                        {
                            return new JsonResult(new { success = true, nationalId = nationalId.ToString() });
                        }
                        else
                        {
                            return new JsonResult(new { success = false, message = "لم يتم العثور على الرقم الوطني بناءً على المدخلات." });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "حدث خطأ أثناء معالجة الطلب." });
            }
        }

        public JsonResult GetData(string Barcode)
        {
            try
            {
                Console.WriteLine($"Barcode received: {Barcode}");
                if (!string.IsNullOrEmpty(Barcode) && Barcode.Length >= 10)
                {
                    var connectionString = _configuration.GetConnectionString("DefaultConnection");

                    var query = @"
                        SELECT DISTINCT
                            master.NAT_NO AS NatNo,
                            master.FULL_NAME AS FullName,
                            detail.PHONE AS Phone,
                            detail.NEW_MARKET2 AS NewMarket2,
                            detail.FLAG AS Flag,
                            detail.FULL_PERSO AS FullPerso,
                            detail.PATCH_DATE AS PatchDate,
                            detail.NEW_SERIAL AS NewSerial
                        FROM
                            MARKETSPOS.MEPS_MASTER master
                        JOIN
                            MARKETSPOS.MEPS_DETAILS detail
                        ON
                            master.NAT_NO = detail.NAT_NO
                        WHERE
                            TO_CHAR(master.NAT_NO) = :Barcode";

                    using (var connection = new OracleConnection(connectionString))
                    {
                        connection.Open();

                        using (var command = new OracleCommand(query, connection))
                        {
                            command.Parameters.Add(new OracleParameter("Barcode", Barcode));

                            using (var reader = command.ExecuteReader())
                            {
                                var result = new List<object>();

                                while (reader.Read())
                                {
                                    result.Add(new
                                    {
                                        NatNo = reader["NatNo"] != DBNull.Value ? reader["NatNo"].ToString() : null,
                                        FullName = reader["FullName"] != DBNull.Value ? reader["FullName"].ToString() : null,
                                        Phone = reader["Phone"] != DBNull.Value ? reader["Phone"].ToString() : null,
                                        NewMarket2 = reader["NewMarket2"] != DBNull.Value ? reader["NewMarket2"].ToString() : null,
                                        Flag = reader["Flag"] != DBNull.Value ? Convert.ToInt32(reader["Flag"]) : (int?)null,
                                        FullPerso = reader["FullPerso"] != DBNull.Value ? reader["FullPerso"].ToString() : null,
                                        PatchDate = reader["PatchDate"] != DBNull.Value ? reader["PatchDate"].ToString() : null,
                                        NewSerial = reader["NewSerial"] != DBNull.Value ? reader["NewSerial"].ToString() : null
                                    });
                                }

                                if (result.Count > 0)
                                {
                                    return new JsonResult(new { success = true, data = result });
                                }
                                else
                                {
                                    return new JsonResult(new { success = false, message = "يرجى التحقق من الرقم الوطني." });
                                }
                            }
                        }
                    }
                }
                else
                {
                    return new JsonResult(new { success = false, message = "رقم وطني غير صالح." });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception: {ex.Message}");
                return new JsonResult(new { success = false, message = "حدث خطأ أثناء معالجة الطلب." });
            }
        }
        [HttpPost]
        public JsonResult GetLastFiveTransactions(string nationalId, DateTime? startDate, DateTime? endDate, int? year, int? branchNo, int? receiptNo, int? posNo)
        {
            var response = new GetLastFiveTransactionsResponse
            {
                Success = false,
                Message = "An error occurred",
                Transactions = new List<Transaction>()
            };

            try
            {
                Console.WriteLine($"Received request: NationalId = {nationalId}, StartDate = {startDate}, EndDate = {endDate}, Year = {year}, BranchNo = {branchNo}, ReceiptNo = {receiptNo}, PosNo = {posNo}");

                using (var connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    connection.Open();

                    string sqlQuery;

                    if (!string.IsNullOrEmpty(nationalId) && !startDate.HasValue && !endDate.HasValue && !receiptNo.HasValue)
                    {
                        // Only nationalId provided
                        sqlQuery = @"
                    WITH tt AS (
                        SELECT CURDATETIME, RECEIPTNO, BRANCHNO,
                               MARKETSDATA.GetMarketDesc(BRANCHNO) AS MARKETNAME,
                               TOTAL, DISCOUNTVALUE, NETVALUE
                        FROM MARKETSPOS.ARMYCARD_POSRECEIPT
                        WHERE NATIONAL_ID = :nationalId and DISCOUNTVALUE > 0
                        ORDER BY CURDATETIME DESC
                    )
                    SELECT CURDATETIME, RECEIPTNO, BRANCHNO,
                           MARKETSDATA.GetMarketDesc(BRANCHNO) AS MARKETNAME,
                           TOTAL, DISCOUNTVALUE, NETVALUE
                    FROM tt
                    WHERE ROWNUM <= 5
                    ORDER BY CURDATETIME DESC";
                    }
                    else if (startDate.HasValue && endDate.HasValue && !receiptNo.HasValue)
                    {
                        // NationalId and date range provided
                        sqlQuery = @"
                    WITH tt AS (
                        SELECT CURDATETIME, RECEIPTNO, BRANCHNO,
                               MARKETSDATA.GetMarketDesc(BRANCHNO) AS MARKETNAME,
                               TOTAL, DISCOUNTVALUE, NETVALUE
                        FROM MARKETSPOS.ARMYCARD_POSRECEIPT
                        WHERE NATIONAL_ID = :nationalId and DISCOUNTVALUE > 0
                          AND CURDATETIME BETWEEN :startDate AND :endDate
                        ORDER BY CURDATETIME DESC
                    )
                    SELECT CURDATETIME, RECEIPTNO, BRANCHNO,
                           MARKETSDATA.GetMarketDesc(BRANCHNO) AS MARKETNAME,
                           TOTAL, DISCOUNTVALUE, NETVALUE
                    FROM tt
                    ORDER BY CURDATETIME DESC";
                    }
                    else
                    {
                        // Year, BranchNo, ReceiptNo, PosNo provided
                        sqlQuery = @"
                    SELECT CURDATETIME, RECEIPTNO, BRANCHNO,
                           MARKETSDATA.GetMarketDesc(BRANCHNO) AS MARKETNAME,
                           TOTAL, DISCOUNTVALUE, NETVALUE
                    FROM MARKETSPOS.ARMYCARD_POSRECEIPT
                    WHERE  CURYEAR = :year
                      AND  BRANCHNO = :branchNo
                      AND  RECEIPTNO = :receiptNo
                      AND  POSNO = :posNo
                      AND DISCOUNTVALUE > 0
                    ORDER BY CURDATETIME DESC";
                    }

                    using (var command = new OracleCommand(sqlQuery, connection))
                    {
                        if (!string.IsNullOrEmpty(nationalId) && !startDate.HasValue && !endDate.HasValue && !receiptNo.HasValue)
                        {
                            command.Parameters.Add(new OracleParameter("nationalId", nationalId ?? (object)DBNull.Value));
                            //command.Parameters.Add(new OracleParameter("year", year ?? (object)DBNull.Value));
                            //command.Parameters.Add(new OracleParameter("branchNo", branchNo ?? (object)DBNull.Value));
                            //command.Parameters.Add(new OracleParameter("receiptNo", receiptNo ?? (object)DBNull.Value));
                            //command.Parameters.Add(new OracleParameter("posNo", posNo ?? (object)DBNull.Value));
                            //command.Parameters.Add(new OracleParameter("startDate", startDate.HasValue ? (object)startDate.Value : DBNull.Value));
                            //command.Parameters.Add(new OracleParameter("endDate", endDate.HasValue ? (object)endDate.Value : DBNull.Value));
                        }
                        else if (startDate.HasValue && endDate.HasValue && !receiptNo.HasValue)
                        {
                            command.Parameters.Add(new OracleParameter("nationalId", nationalId ?? (object)DBNull.Value));
                            //command.Parameters.Add(new OracleParameter("year", year ?? (object)DBNull.Value));
                            //command.Parameters.Add(new OracleParameter("branchNo", branchNo ?? (object)DBNull.Value));
                            //command.Parameters.Add(new OracleParameter("receiptNo", receiptNo ?? (object)DBNull.Value));
                            //command.Parameters.Add(new OracleParameter("posNo", posNo ?? (object)DBNull.Value));
                            command.Parameters.Add(new OracleParameter("startDate", startDate.HasValue ? (object)startDate.Value : DBNull.Value));
                            command.Parameters.Add(new OracleParameter("endDate", endDate.HasValue ? (object)endDate.Value : DBNull.Value));
                        }
                        else
                        {

                            command.Parameters.Add(new OracleParameter("year", year ?? (object)DBNull.Value));
                            command.Parameters.Add(new OracleParameter("branchNo", branchNo ?? (object)DBNull.Value));
                            command.Parameters.Add(new OracleParameter("receiptNo", receiptNo ?? (object)DBNull.Value));
                            command.Parameters.Add(new OracleParameter("posNo", posNo ?? (object)DBNull.Value));

                        }


                        using (var reader = command.ExecuteReader())
                        {
                            var transactions = new List<Transaction>();

                            while (reader.Read())
                            {
                                transactions.Add(new Transaction
                                {
                                    CURDATETIME = reader.GetDateTime(0),
                                    RECEIPTNO = reader.GetString(1),
                                    BRANCHNO = reader.GetInt32(2),
                                    MARKETNAME = reader.GetString(3),
                                    SUM_TOTAL = reader.GetDecimal(4),
                                    SUM_DISCOUNTVALUE = reader.GetDecimal(5),
                                    SUM_NETVALUE = reader.GetDecimal(6)
                                });
                            }

                            response.Success = true;
                            response.Message = transactions.Count > 0 ? "Data retrieved successfully." : "No transactions found.";
                            response.Transactions = transactions;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetLastFiveTransactions: {ex.Message}");
                response.Message = $"Error: {ex.Message}";
            }

            return Json(response);
        }
        [HttpGet]
        public IActionResult orange()
        {
            ApiResult model = null;
            if (TempData.ContainsKey("Result"))
            {
                var json = TempData["Result"]?.ToString();
                if (!string.IsNullOrEmpty(json))
                    model = JsonSerializer.Deserialize<ApiResult>(json);
            }
            ViewBag.Error = TempData["Error"];
            return View(model);
        }

        //[HttpPost]
        //public async Task<IActionResult> SearchNationalId(string nationalId)
        //{
        //    if (string.IsNullOrWhiteSpace(nationalId) || nationalId.Length != 10)
        //    {
        //        TempData["Error"] = "الرجاء إدخال رقم وطني مكون من 10 خانات.";
        //        return RedirectToAction("orange");
        //    }

        //    using (var client = new HttpClient())
        //    {
        //        var baseUrl = _configuration["ApiSettings:MepsBaseUrl"];
        //        client.BaseAddress = new Uri(baseUrl);
        //        client.DefaultRequestHeaders.Add("x-api-key", "349b65e7c23f476987bfe99357f4d085");

        //        try
        //        {
        //            var response = await client.GetAsync($"/api/MEPS/CheckStatus?natId={nationalId}");
        //            if (response.IsSuccessStatusCode)
        //            {
        //                var result = await response.Content.ReadFromJsonAsync<ApiResult>();
        //                TempData["Result"] = JsonSerializer.Serialize(result);
        //            }
        //            else
        //            {
        //                TempData["Error"] = "فشل في الاتصال بالسيرفر الخارجي.";
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            TempData["Error"] = "حدث خطأ أثناء الاتصال: " + ex.Message;
        //        }
        //    }
        //    return RedirectToAction("orange");
        //}

        // استعلام عن المستفيدين رفقاء السلاح


        public enum CheckNationalIdResult
        {
            Found,
            NotFound,
            InvalidInput,
            ConfigurationError,
            NetworkError,
            TimeoutError,
            UnexpectedError
        }
        public class NationalIdCheckResponse
        {
            public CheckNationalIdResult Status { get; set; }
            public ApiResult Data { get; set; }
            public string Message { get; set; }
        }



        private async Task<NationalIdCheckResponse> CheckNationalIdAsync(string nationalId)
        {
            if (string.IsNullOrWhiteSpace(nationalId) || nationalId.Length != 10)
                return new NationalIdCheckResponse { Status = CheckNationalIdResult.InvalidInput };

            var baseUrl = _configuration["ApiSettings:MepsBaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                var logger = _loggerFactory.CreateLogger<MepsController>();
                logger.LogWarning("MepsBaseUrl is not configured.");
                return new NationalIdCheckResponse { Status = CheckNationalIdResult.ConfigurationError };
            }

            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
            };

            using (var client = new HttpClient(handler))
            {
                client.BaseAddress = new Uri(baseUrl);
                client.DefaultRequestHeaders.Add("x-api-key", "349b65e7c23f476987bfe99357f4d085");
                client.Timeout = TimeSpan.FromSeconds(25);

                try
                {
                    var response = await client.GetAsync($"/api/MEPS/CheckStatus?natId={nationalId}");
                    if (response.IsSuccessStatusCode)
                    {
                        var jsonContent = await response.Content.ReadAsStringAsync();
                        if (string.IsNullOrWhiteSpace(jsonContent) || jsonContent.Trim() == "{}" || jsonContent.Trim() == "null")
                        {
                            return new NationalIdCheckResponse { Status = CheckNationalIdResult.NotFound };
                        }

                        var result = await response.Content.ReadFromJsonAsync<ApiResult>();
                        if (result != null && !string.IsNullOrEmpty(result.Name))
                        {
                            return new NationalIdCheckResponse
                            {
                                Status = CheckNationalIdResult.Found,
                                Data = result
                            };
                        }

                        return new NationalIdCheckResponse { Status = CheckNationalIdResult.NotFound };
                    }
                    else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        return new NationalIdCheckResponse { Status = CheckNationalIdResult.NotFound };
                    }
                }
                catch (HttpRequestException ex)
                {
                    _loggerFactory.CreateLogger<MepsController>().LogWarning(ex, "Connection issue while calling MEPS API.");
                    return new NationalIdCheckResponse { Status = CheckNationalIdResult.NetworkError, Message = ex.Message };
                }
                catch (TaskCanceledException ex)
                {
                    _loggerFactory.CreateLogger<MepsController>().LogWarning(ex, "Timeout while calling MEPS API.");
                    return new NationalIdCheckResponse { Status = CheckNationalIdResult.TimeoutError, Message = ex.Message };
                }
                catch (Exception ex)
                {
                    _loggerFactory.CreateLogger<MepsController>().LogError(ex, "Unexpected error while calling MEPS API.");
                    return new NationalIdCheckResponse { Status = CheckNationalIdResult.UnexpectedError, Message = ex.Message };
                }
            }

            return new NationalIdCheckResponse { Status = CheckNationalIdResult.UnexpectedError };
        }
        [HttpGet]
        [Authorize(Roles = "orange_comrades_inquiry,admin")]
        public IActionResult BeneficiariesComrades()
        {
            var beneficiaries = GetAllBeneficiaries();
            ViewBag.Categories = new List<string> { "وريث", "امن عام", "متفرقة (جيش)" };
            ViewBag.Message = TempData["Message"];
            ViewBag.Error = TempData["Error"];
            ViewBag.ApiResult = TempData["ApiResult"] as string;
            return View(beneficiaries);
        }

        // جلب جميع المستفيدين
        private List<BeneficiaryComrade> GetAllBeneficiaries()
        {
            var beneficiaries = new List<BeneficiaryComrade>();

            using (var connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                
                // ✅ محاولة استخدام ID أولاً، وإذا فشل استخدم ROWNUM
                string query = @"
                SELECT ID, NATIONAL_ID, PHONE, NAME, CATEGORY, CREATED_DATE, MODIFIED_DATE 
                FROM COMMDIV.ORANGE_CARDS 
                ORDER BY CREATED_DATE DESC";
                
                var command = new OracleCommand(query, connection);

                try
                {
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            beneficiaries.Add(new BeneficiaryComrade
                            {
                                Id = Convert.ToInt32(reader["ID"]),
                                NationalId = reader["NATIONAL_ID"].ToString(),
                                Phone = reader["PHONE"]?.ToString(),
                                Name = reader["NAME"].ToString(),
                                Category = reader["CATEGORY"].ToString(),
                                CreatedDate = Convert.ToDateTime(reader["CREATED_DATE"]),
                                ModifiedDate = Convert.ToDateTime(reader["MODIFIED_DATE"])
                            });
                        }
                    }
                }
                catch (OracleException ex) when (ex.Number == 904) // ORA-00904: invalid identifier
                {
                    // ⚠️ عمود ID غير موجود، استخدم ROWNUM كبديل مؤقت
                    beneficiaries.Clear();
                    string fallbackQuery = @"
                    SELECT ROWNUM AS ID, NATIONAL_ID, PHONE, NAME, CATEGORY, CREATED_DATE, MODIFIED_DATE 
                    FROM COMMDIV.ORANGE_CARDS 
                    ORDER BY CREATED_DATE DESC";
                    
                    var fallbackCommand = new OracleCommand(fallbackQuery, connection);
                    using (var reader = fallbackCommand.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            beneficiaries.Add(new BeneficiaryComrade
                            {
                                Id = Convert.ToInt32(reader["ID"]),
                                NationalId = reader["NATIONAL_ID"].ToString(),
                                Phone = reader["PHONE"]?.ToString(),
                                Name = reader["NAME"].ToString(),
                                Category = reader["CATEGORY"].ToString(),
                                CreatedDate = Convert.ToDateTime(reader["CREATED_DATE"]),
                                ModifiedDate = Convert.ToDateTime(reader["MODIFIED_DATE"])
                            });
                        }
                    }
                }
            }

            return beneficiaries;
        }
        // إضافة مستفيد جديد
        [HttpPost]
        public async Task<IActionResult> AddBeneficiary(BeneficiaryComrade beneficiary)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // التحقق من وجود الرقم في قاعدة البيانات المحلية أولاً
                    if (IsNationalIdExists(beneficiary.NationalId))
                    {
                        TempData["Error"] = "هذا الرقم الوطني موجود مسبقاً في النظام المحلي";
                        return RedirectToAction("BeneficiariesComrades");
                    }

                    // فحص الرقم الوطني عبر API
                    var response = await CheckNationalIdAsync(beneficiary.NationalId);

                    // إذا موجود خارجيًا نمنع
                    if (response?.Status == CheckNationalIdResult.Found)
                    {
                        TempData["Error"] = $"هذا الشخص موجود بالفعل في النظام الخارجي - الاسم: {response.Data?.Name}";
                        TempData["ApiResult"] = JsonSerializer.Serialize(response.Data);
                        return RedirectToAction("BeneficiariesComrades");
                    }

                    // إذا **ما كانت** الحالة NotFound (يعني أي خطأ أو مشكلة بالاتصال)
                    if (response == null || response.Status != CheckNationalIdResult.NotFound)
                    {
                        TempData["Error"] = $"تعذر الاتصال بالنظام الخارجي للتحقق من الرقم الوطني (الخطأ: {response?.Status.ToString() ?? "null"})";
                        return RedirectToAction("BeneficiariesComrades");
                    }
                    // التحقق من وجود الرقم في الجدولين (الأساسي والباك أب)
                    if (IsNationalIdExistsInBothTables(beneficiary.NationalId))
                    {
                        TempData["Error"] = "هذا الرقم الوطني موجود مسبقاً في النظام (الجدول الحالي أو orange_cards_BACKUP)";
                        return RedirectToAction("BeneficiariesComrades");
                    }


                    // إضافة المستفيد إلى قاعدة البيانات
                    // (فقط إذا كان غير موجود في API وغير موجود محلياً)
                    using (var connection = new OracleConnection(_connectionString))
                    {
                        connection.Open();
                        var command = new OracleCommand(@"
                        INSERT INTO COMMDIV.orange_cards (NATIONAL_ID, PHONE, NAME, CATEGORY, NO_DEAD) 
                        VALUES (:nationalId, :phone, :name, :category, :noDead)", connection);

                        command.Parameters.Add(":nationalId", OracleDbType.Varchar2).Value = beneficiary.NationalId;
                        command.Parameters.Add(":phone", OracleDbType.Varchar2).Value = beneficiary.Phone ?? (object)DBNull.Value;
                        command.Parameters.Add(":name", OracleDbType.Varchar2).Value = beneficiary.Name;
                        command.Parameters.Add(":category", OracleDbType.Varchar2).Value = beneficiary.Category;
                        command.Parameters.Add(":noDead", OracleDbType.Varchar2).Value = beneficiary.DeadPersonNationalId ?? (object)DBNull.Value;

                        command.ExecuteNonQuery();

                        TempData["Message"] = "تم إضافة المستفيد بنجاح";
                    }
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "حدث خطأ أثناء إضافة المستفيد: " + ex.Message;
                }
            }
            else
            {
                TempData["Error"] = "يرجى التأكد من صحة البيانات المدخلة";
            }

            return RedirectToAction("BeneficiariesComrades");
        }

        private bool IsNationalIdExistsInBothTables(string nationalId)
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                var command = new OracleCommand(@"
                SELECT COUNT(*) 
                FROM (
                    SELECT NATIONAL_ID FROM COMMDIV.orange_cards
                    UNION
                    SELECT NATIONAL_ID FROM COMMDIV.orange_cards_BACKUP
                ) t
                WHERE t.NATIONAL_ID = :nationalId", connection);

                command.Parameters.Add(":nationalId", OracleDbType.Varchar2).Value = nationalId;

                var count = Convert.ToInt32(command.ExecuteScalar());
                return count > 0;
            }
        }


        [HttpPost]
        public IActionResult BackupAndClearBeneficiaries()
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();

                    // ابدأ معاملة
                    using (var transaction = connection.BeginTransaction())
                    {
                        // 1. نسخ البيانات (بدون عمود ID إذا كان IDENTITY)
                        var insertCommand = new OracleCommand(@"
                        INSERT INTO COMMDIV.orange_cards_BACKUP
                            (NATIONAL_ID, PHONE, NAME, CATEGORY, CREATED_DATE, MODIFIED_DATE)
                        SELECT NATIONAL_ID, PHONE, NAME, CATEGORY, CREATED_DATE, MODIFIED_DATE
                        FROM COMMDIV.orange_cards
                    ", connection);
                        insertCommand.Transaction = transaction;
                        insertCommand.ExecuteNonQuery();

                        // 2. حذف البيانات من الجدول الأصلي
                        var deleteCommand = new OracleCommand(@"
                        DELETE FROM COMMDIV.orange_cards
                    ", connection);
                        deleteCommand.Transaction = transaction;
                        deleteCommand.ExecuteNonQuery();

                        // 3. إنهاء المعاملة
                        transaction.Commit();
                    }
                }

                return Json(new { success = true, message = "تم نقل البيانات وتفريغ الجدول الأصلي بنجاح." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
            }
        }


        // تحديث مستفيد
        [HttpPost]
        public IActionResult UpdateBeneficiary(int id, string nationalId, string phone, string name, string category, string deadPersonNationalId = null)
        {
            try
            {
                // التحقق من وجود المستفيد
                var currentNationalId = GetCurrentNationalId(id);
                if (currentNationalId == null)
                {
                    return Json(new { success = false, message = "لم يتم العثور على المستفيد" });
                }

                // إذا تم تغيير الرقم الوطني، التحقق منه
                var apiResult = CheckNationalIdAsync(nationalId).Result;

                // إذا موجود في النظام الخارجي نمنع
                if (apiResult != null && apiResult.Status == CheckNationalIdResult.Found && apiResult.Data != null)
                {
                    return Json(new
                    {
                        success = false,
                        message = $"الرقم الوطني موجود في النظام الخارجي - الاسم: {apiResult.Data.Name}"
                    });
                }

                // إذا الاستعلام فشل أو أعطى خطأ غير NotFound
                else if (apiResult == null || apiResult.Status != CheckNationalIdResult.NotFound)
                {
                    return Json(new
                    {
                        success = false,
                        message = $"تعذر الاتصال بالنظام الخارجي للتحقق من الرقم الوطني (الخطأ: {apiResult?.Status.ToString() ?? "null"})"
                    });
                }


                // تحديث البيانات
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();
                    var command = new OracleCommand(@"
    UPDATE COMMDIV.orange_cards 
    SET NATIONAL_ID = :nationalId, 
        PHONE = :phone, 
        NAME = :name, 
        CATEGORY = :category, 
        NO_DEAD = :noDead,
        MODIFIED_DATE = SYSDATE 
    WHERE ID = :id", connection);

                    command.Parameters.Add(":nationalId", OracleDbType.Varchar2).Value = nationalId;
                    command.Parameters.Add(":phone", OracleDbType.Varchar2).Value = phone ?? (object)DBNull.Value;
                    command.Parameters.Add(":name", OracleDbType.Varchar2).Value = name;
                    command.Parameters.Add(":category", OracleDbType.Varchar2).Value = category;
                    command.Parameters.Add(":noDead", OracleDbType.Varchar2).Value = deadPersonNationalId ?? (object)DBNull.Value;
                    command.Parameters.Add(":id", OracleDbType.Int32).Value = id;

                    int rowsAffected = command.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        return Json(new { success = false, message = "لم يتم العثور على المستفيد" });
                    }
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "خطأ في تحديث المستفيد");
                return Json(new { success = false, message = "حدث خطأ أثناء التحديث: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult DeleteBeneficiary(int id)
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();
                    var command = new OracleCommand("DELETE FROM COMMDIV.orange_cards WHERE ID = :id", connection);
                    command.Parameters.Add(":id", OracleDbType.Int32).Value = id;

                    int rowsAffected = command.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        return Json(new { success = false, message = "لم يتم العثور على المستفيد" });
                    }
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "خطأ في حذف المستفيد");
                return Json(new { success = false, message = "حدث خطأ أثناء الحذف: " + ex.Message });
            }
        }
        private string GetCurrentNationalId(int id)
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                var command = new OracleCommand("SELECT NATIONAL_ID FROM COMMDIV.orange_cards WHERE ID = :id", connection);
                command.Parameters.Add(":id", OracleDbType.Int32).Value = id;
                var result = command.ExecuteScalar();
                return result?.ToString();
            }
        }
        private bool IsNationalIdExists(string nationalId, int? excludeId = null)
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                var query = "SELECT COUNT(*) FROM COMMDIV.orange_cards WHERE NATIONAL_ID = :nationalId";
                if (excludeId.HasValue)
                    query += " AND ID != :excludeId";
                var command = new OracleCommand(query, connection);
                command.Parameters.Add(":nationalId", OracleDbType.Varchar2).Value = nationalId;
                if (excludeId.HasValue)
                    command.Parameters.Add(":excludeId", OracleDbType.Int32).Value = excludeId.Value;
                var count = Convert.ToInt32(command.ExecuteScalar());
                return count > 0;
            }
        }

        // إضافة دالة للاستعلام المباشر عن رقم وطني (اختيارية)
        [HttpPost]
        public async Task<IActionResult> CheckNationalId(string nationalId)
        {
            var apiResult = await CheckNationalIdAsync(nationalId);
            if (apiResult != null && apiResult.Status == CheckNationalIdResult.Found && apiResult.Data != null)
            {
                return Json(new
                {
                    success = true,
                    name = apiResult.Data.Name,
                    status = apiResult.Data.Stat == "is active" ? "فعالة" : "غير فعالة",
                    inheritor = apiResult.Data.Inheritor,
                    cardType = apiResult.Data.CardType
                });
            }


            return Json(new { success = false, message = "لا يمكن التحقق من الرقم الوطني" });
        }

        [HttpPost]
        public async Task<IActionResult> ValidateNationalId(string nationalId, int? excludeId = null)
        {
            try
            {
                // 1. التحقق من الصيغة
                if (string.IsNullOrWhiteSpace(nationalId) || nationalId.Length != 10 || !nationalId.All(char.IsDigit))
                {
                    return Json(new
                    {
                        success = false,
                        message = "صيغة الرقم الوطني غير صحيحة",
                        existsInDatabase = false,
                        existsInAPI = false
                    });
                }

                // 2. التحقق من وجوده محلياً
                bool existsInDb = IsNationalIdExists(nationalId, excludeId);
                if (existsInDb)
                {
                    return Json(new
                    {
                        success = false,
                        message = "الرقم الوطني موجود مسبقاً في النظام المحلي",
                        existsInDatabase = true,
                        existsInAPI = false
                    });
                }

                // 3. التحقق من وجوده في API
                var apiResult = await CheckNationalIdAsync(nationalId);
                bool existsInApi = apiResult != null && apiResult.Status == CheckNationalIdResult.Found && apiResult.Data != null && !string.IsNullOrEmpty(apiResult.Data.Name);

                if (existsInApi)
                {
                    return Json(new
                    {
                        success = false,
                        message = "الرقم الوطني موجود في النظام الخارجي",
                        existsInDatabase = false,
                        existsInAPI = true,
                        apiData = new
                        {
                            name = apiResult.Data.Name,
                            status = apiResult.Data.Stat == "is active" ? "فعالة" : "غير فعالة",
                            inheritor = apiResult.Data.Inheritor,
                            cardType = apiResult.Data.CardType
                        }
                    });
                }

                if (apiResult.Message != null)
                {
                    return Json(new
                    {
                        success = false,
                        message = apiResult.Message,
                        existsInDatabase = false,
                        existsInAPI = true,
                        apiData = new
                        {
                            name = apiResult.Data.Name,
                            status = apiResult.Data.Stat == "is active" ? "فعالة" : "غير فعالة",
                            inheritor = apiResult.Data.Inheritor,
                            cardType = apiResult.Data.CardType
                        }
                    });
                }
                else
                {

                    // 4. الرقم صالح للإضافة
                    return Json(new
                    {
                        success = true,
                        message = "يمكن إضافة هذا الرقم الوطني",
                        existsInDatabase = false,
                        existsInAPI = false
                    });
                }
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "خطأ في التحقق من الرقم الوطني");
                return Json(new
                {
                    success = false,
                    message = "حدث خطأ أثناء التحقق",
                    error = true
                });
            }
        }


        public class Transaction
        {
            public DateTime CURDATETIME { get; set; }
            public string RECEIPTNO { get; set; }
            public int BRANCHNO { get; set; }
            public string MARKETNAME { get; set; }
            public decimal SUM_TOTAL { get; set; }
            public decimal SUM_DISCOUNTVALUE { get; set; }
            public decimal SUM_NETVALUE { get; set; }
        }

        public class GetLastFiveTransactionsResponse
        {
            public bool Success { get; set; }
            public string Message { get; set; }
            public List<Transaction> Transactions { get; set; }
        }
        [HttpPost]
        [Authorize(Roles = "receive_comrades,admin")]
        public async Task<IActionResult> AddCardToSession([FromBody] string cardSequence)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(cardSequence))
                {
                    return Json(new { success = false, message = "رقم البطاقة لا يمكن أن يكون فارغاً" });
                }

                // استخراج رقم البطاقة
                string extractedCard = ExtractCardNumber(cardSequence);

                if (string.IsNullOrEmpty(extractedCard))
                {
                    return Json(new { success = false, message = "لم يتم العثور على رقم بطاقة صالح" });
                }

                // احصل على البطاقات من Session (كـ strings فقط)
                var cardSequences = GetCardSequencesFromSession();

                // إضافة البطاقة إلى Session (فقط رقم البطاقة كـ string)
                // التحقق من التكرار سيتم في JavaScript
                cardSequences.Add(extractedCard);

                // حفظ في Session
                SaveCardSequencesToSession(cardSequences);

                return Json(new
                {
                    success = true,
                    card = new
                    {
                        TempIndex = cardSequences.Count,
                        CARDSEQUENCE = extractedCard
                    },
                    message = "تم إضافة البطاقة بنجاح"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
            }
        }

        // إضافة endpoint جديد للحصول على جميع البطاقات من قاعدة البيانات للتحقق في JavaScript
        [HttpGet]
        [Authorize(Roles = "receive_comrades,admin")]
        public async Task<IActionResult> GetAllCardsFromDatabase()
        {
            try
            {
                var allCards = await _context.MCECARDSWAP
                    .AsNoTracking()
                    .Select(c => c.CARDSEQUENCE)
                    .ToListAsync();

                return Json(new { success = true, cards = allCards });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ في جلب البطاقات من قاعدة البيانات" });
            }
        }


        [HttpPost]
        [Authorize(Roles = "receive_comrades,admin")]
        public async Task<IActionResult> SaveCards()
        {
            try
            {
                var cardSequences = GetCardSequencesFromSession();

                if (!cardSequences.Any())
                {
                    return Json(new { success = false, message = "لا توجد بطاقات للحفظ" });
                }

                // التحقق النهائي من عدم وجود البطاقات (كإجراء احتياطي)
                var existingCards = await _context.MCECARDSWAP
                    .AsNoTracking()
                    .Where(c => cardSequences.Contains(c.CARDSEQUENCE))
                    .Select(c => c.CARDSEQUENCE)
                    .ToListAsync();

                if (existingCards.Any())
                {
                    return Json(new
                    {
                        success = false,
                        message = $"البطاقات التالية موجودة مسبقاً: {string.Join(", ", existingCards)}"
                    });
                }

                // 🔥 مسح جميع التتبعات والبدء من جديد
                _context.ChangeTracker.Clear();

                // 🔥 حفظ البطاقات واحدة تلو الأخرى لتجنب مشاكل التتبع
                int savedCount = 0;

                foreach (var cardSequence in cardSequences)
                {
                    try
                    {
                        // تحقق فردي من وجود البطاقة في قاعدة البيانات
                        var exists = await _context.MCECARDSWAP
                            .AsNoTracking()
                            .AnyAsync(c => c.CARDSEQUENCE == cardSequence);

                        if (exists)
                        {
                            Console.WriteLine($"تم تجاهل البطاقة المكررة: {cardSequence}");
                            continue; // تجاهل البطاقة المكررة
                        }

                        var newCard = new MCECARDSWAP
                        {
                            CARDSEQUENCE = cardSequence
                        };

                        _context.MCECARDSWAP.Add(newCard);
                        await _context.SaveChangesAsync();
                        _context.ChangeTracker.Clear();

                        savedCount++;
                    }
                    catch (Exception cardEx)
                    {
                        _context.ChangeTracker.Clear();
                        Console.WriteLine($"خطأ في حفظ البطاقة {cardSequence}: {cardEx.Message}");
                    }
                }

                // التحقق من نجاح الحفظ
                if (savedCount > 0)
                {
                    // مسح Session بعد نجاح الحفظ
                    ClearSession();

                    return Json(new
                    {
                        success = true,
                        message = $"تم حفظ {savedCount} بطاقة بنجاح",
                        savedCount = savedCount
                    });
                }
                else
                {
                    return Json(new
                    {
                        success = false,
                        message = "فشل في حفظ أي من البطاقات"
                    });
                }
            }
            catch (Exception ex)
            {
                // في حالة الخطأ العام، امسح التتبع
                _context.ChangeTracker.Clear();

                return Json(new
                {
                    success = false,
                    message = "حدث خطأ أثناء حفظ البطاقات: " + ex.Message,
                    details = ex.InnerException?.Message
                });
            }
        }
        // 🔥 Helper Methods المحسنة
        private string ExtractCardNumber(string input)
        {
            // البحث عن 16 رقم أولاً
            var match16 = System.Text.RegularExpressions.Regex.Match(input, @"\d{16}");
            if (match16.Success)
                return match16.Value;

            // البحث عن أي أرقام بين 13-19
            var matchGeneral = System.Text.RegularExpressions.Regex.Match(input, @"\d{13,19}");
            return matchGeneral.Success ? matchGeneral.Value : null;
        }

        // 🔥 تخزين أرقام البطاقات فقط كـ List<string> بدلاً من كائنات Entity
        private List<string> GetCardSequencesFromSession()
        {
            var sessionData = HttpContext.Session.GetString("CardSwapSequences");
            if (string.IsNullOrEmpty(sessionData))
                return new List<string>();

            try
            {
                return JsonSerializer.Deserialize<List<string>>(sessionData) ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        private void SaveCardSequencesToSession(List<string> cardSequences)
        {
            var json = JsonSerializer.Serialize(cardSequences);
            HttpContext.Session.SetString("CardSwapSequences", json);
        }

        // 🔥 للتوافق مع الكود القديم - تحويل strings إلى كائنات للعرض فقط
        private List<MCECARDSWAP> GetCardsFromSession()
        {
            var sequences = GetCardSequencesFromSession();
            return sequences.Select((seq, index) => new MCECARDSWAP
            {
                // ID مؤقت للعرض فقط - لن يتم حفظه في قاعدة البيانات
                ID = index + 1,
                CARDSEQUENCE = seq
            }).ToList();
        }

        private void ClearSession()
        {
            HttpContext.Session.Remove("CardSwapSequences");
            // احتفظ بمسح الـ Session القديم للتوافق
            HttpContext.Session.Remove("CardSwapList");
        }

        [HttpGet]
        [Authorize(Roles = "receive_comrades,admin")]
        public async Task<IActionResult> CARDSWAP()
        {
            var sessionCards = GetCardsFromSession();
            return View(sessionCards);
        }

        [HttpGet]
        [Authorize(Roles = "receive_comrades,admin")]
        public IActionResult GetSessionCards()
        {
            try
            {
                var cards = GetCardsFromSession();
                return Json(new { success = true, cards = cards });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ في جلب البطاقات" });
            }
        }

        [HttpPost]
        [Authorize(Roles = "receive_comrades,admin")]
        public IActionResult ClearSessionCards()
        {
            try
            {
                ClearSession();
                return Json(new { success = true, message = "تم مسح البطاقات من الجلسة" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ في مسح البطاقات" });
            }
        }
    }
}