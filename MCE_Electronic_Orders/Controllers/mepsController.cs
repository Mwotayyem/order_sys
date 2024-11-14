using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using System.Collections.Generic;
using System;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using System.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCE_Electronic_Orders.Controllers
{
    public class MepsController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ModelContext _context;

        public MepsController(ModelContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }


        [HttpGet]
        public async Task<IActionResult> Search()
        {
            // تعديل استرجاع الأسواق لتكون كقائمة SelectListItem
            var markets = await _context.OrdersMarkets
                .Where(m => m.ActiveFlag == 1)
                .OrderBy(m => m.MarketName)
                .Select(m => new SelectListItem
                {
                    Value = m.StoreCode.ToString(),
                    Text = m.MarketName
                })
                .ToListAsync();

            // تخزين قائمة الأسواق في ViewBag
            ViewBag.Markets = markets;

            var viewModel = new MepsSearchViewModel
            {
                Results = new List<SearchResult>()
            };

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

        // MepsController.cs
        [HttpPost]
        public async Task<JsonResult> SearchResults(MepsSearchViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "البيانات غير صحيحة" });
            }

            using (var connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
            {
                await connection.OpenAsync();
                using (var command = connection.CreateCommand())
                {
                    var marketIdsCondition = "";
                    if (model.SelectedMarketIds != null && model.SelectedMarketIds.Any())
                    {
                        marketIdsCondition = "MARKET_ID IN (" + string.Join(",", model.SelectedMarketIds) + ")";
                    }
                    else
                    {
                        marketIdsCondition = "1=1";
                    }

                    // إضافة شرط القيمة
                    string netValueCondition = "NETVALUE > 0"; // القيمة الافتراضية
                    if (model.NetValueFilter.HasValue)
                    {
                        netValueCondition = $"NETVALUE >= {model.NetValueFilter.Value}";
                    }

                    command.CommandText = $@"
                SELECT 
                    CURYEAR, MARKET_ID, MARKET_NAME, POSNO, 
                    RECEIPTNO, CUSTNO, TOTAL, DISCOUNTVALUE, 
                    DISCOUNTPERCENT, NETVALUE, CREATED_DATE
                FROM MARKETSDATA.ALL_MARKETS_POS
                WHERE 
                    {marketIdsCondition}
                    AND {netValueCondition}
                    AND (
                        (:fromDate IS NULL AND :toDate IS NULL) 
                        OR 
                        (CREATED_DATE BETWEEN :fromDate AND :toDate)
                    )";

                    command.Parameters.Add(new OracleParameter("fromDate", OracleDbType.Date)
                    {
                        Value = model.FromDate.HasValue ? (object)model.FromDate.Value : DBNull.Value
                    });

                    command.Parameters.Add(new OracleParameter("toDate", OracleDbType.Date)
                    {
                        Value = model.ToDate.HasValue ? (object)model.ToDate.Value.AddDays(1).AddSeconds(-1) : DBNull.Value
                    });

                    var results = new List<SearchResult>();
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            results.Add(new SearchResult
                            {
                                CurYear = Convert.ToInt32(reader["CURYEAR"]),
                                MarketId = Convert.ToInt32(reader["MARKET_ID"]),
                                MarketName = reader["MARKET_NAME"].ToString(),
                                PosNo = reader["POSNO"].ToString(),
                                ReceiptNo = reader["RECEIPTNO"].ToString(),
                                CustNo = reader["CUSTNO"].ToString(),
                                Total = Convert.ToDecimal(reader["TOTAL"]),
                                DiscountValue = Convert.ToDecimal(reader["DISCOUNTVALUE"]),
                                DiscountPercent = Convert.ToDecimal(reader["DISCOUNTPERCENT"]),
                                NetValue = Convert.ToDecimal(reader["NETVALUE"]),
                                CreatedDate = Convert.ToDateTime(reader["CREATED_DATE"])
                            });
                        }
                    }

                    var totals = new
                    {
                        TotalSum = results.Sum(x => x.Total),
                        DiscountSum = results.Sum(x => x.DiscountValue),
                        NetSum = results.Sum(x => x.NetValue)
                    };

                    return Json(new
                    {
                        success = true,
                        data = results,
                        totals = totals,
                        count = results.Count
                    });
                }
            }
        }

        // GET: Meps
        public IActionResult Index()
        {
            var activeMarkets = _context.OrdersMarkets
                .Where(m => m.ActiveFlag == 1)
                .Select(m => new { m.MarketId, m.MarketName })
                .ToList();

            ViewBag.MarketsList = new SelectList(activeMarkets, "MarketId", "MarketName");

            return View();
        }

        [HttpPost]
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
        public JsonResult GetNationalIdByDetails(decimal rno, decimal bno, decimal posno ,string CURYEAR)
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
                                   "WHERE CURYEAR =" + CURYEAR+" "+ "AND POSNO ="  + posno + " " +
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
    }
}