using Microsoft.AspNetCore.Authorization;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "OnlineSales,admin")]
    public class OnlineSalesController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ModelContext _context;
        private readonly string _connectionString;
        private readonly ILoggerFactory _loggerFactory;

        public OnlineSalesController(ModelContext context, IConfiguration configuration, ILoggerFactory loggerFactory)
        {
            _context = context;
            _configuration = configuration;
            _loggerFactory = loggerFactory;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
        }

        // =====================================================
        //  GET /OnlineSales/Index
        // =====================================================
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.Markets        = GetOnlineMarkets();
            ViewBag.SelectedMarkets = new List<int>();
            ViewBag.FromDate       = DateTime.Today.ToString("yyyy-MM-dd");
            ViewBag.ToDate         = DateTime.Today.ToString("yyyy-MM-dd");
            ViewBag.CustType       = (int?)null;
            return View(new List<OnlineSalesSummary>());
        }

        // =====================================================
        //  POST /OnlineSales/Index
        // =====================================================
        [HttpPost]
        public IActionResult Index(string fromDate, string toDate, int? custType,
                                   List<int> selectedMarkets)
        {
            var markets = GetOnlineMarkets();
            ViewBag.Markets = markets;

            selectedMarkets = selectedMarkets ?? new List<int>();

            // --- Basic validation ---
            if (string.IsNullOrEmpty(fromDate) || string.IsNullOrEmpty(toDate))
            {
                ViewBag.Error = "يرجى تحديد تاريخ من وتاريخ إلى";
                SetViewBags(fromDate, toDate, custType, selectedMarkets);
                return View(new List<OnlineSalesSummary>());
            }

            if (!DateTime.TryParse(fromDate, out DateTime dtFrom) ||
                !DateTime.TryParse(toDate,   out DateTime dtTo))
            {
                ViewBag.Error = "صيغة التاريخ غير صحيحة";
                SetViewBags(fromDate, toDate, custType, selectedMarkets);
                return View(new List<OnlineSalesSummary>());
            }

            if (!selectedMarkets.Any())
            {
                ViewBag.Error = "يرجى اختيار سوق واحد على الأقل";
                SetViewBags(fromDate, toDate, custType, selectedMarkets);
                return View(new List<OnlineSalesSummary>());
            }

            // --- Validate each market's last data update ---
            var errorMessages  = new List<string>();
            var validMarketIds = new List<int>();

            foreach (var marketId in selectedMarkets)
            {
                var marketName = markets.FirstOrDefault(m => m.StoreCode == marketId)?.MarketName
                                 ?? marketId.ToString();

                DateTime? lastDate = GetLastDataUpdate(marketId);

                if (lastDate.HasValue && dtTo > lastDate.Value)
                {
                    // Date check failed – report but still collect; do NOT query this market
                    errorMessages.Add(
                        $"التاريخ المحدد ({dtTo:dd/MM/yyyy}) أكبر من آخر تاريخ محدث " +
                        $"للبيانات في {marketName} ({lastDate.Value:dd/MM/yyyy}). " +
                        $"يرجى اختيار تاريخ أقل أو مساوي لآخر تحديث.");
                }
                else
                {
                    // Date check passed
                    validMarketIds.Add(marketId);
                }
            }

            if (errorMessages.Any())
                ViewBag.ErrorsList = errorMessages;

            // --- Query valid markets ---
            var results = new List<OnlineSalesSummary>();

            if (validMarketIds.Any())
            {
                try
                {
                    results = QueryPosReceipts(dtFrom, dtTo, custType, validMarketIds);
                }
                catch (Exception ex)
                {
                    ViewBag.Error = "حدث خطأ أثناء تنفيذ الاستعلام: " + ex.Message;
                }
            }

            SetViewBags(fromDate, toDate, custType, selectedMarkets);
            return View(results);
        }

        // =====================================================
        //  HELPER: Load markets list from GET_ONLINE_MARKETS
        // =====================================================
        private List<MarketItem> GetOnlineMarkets()
        {
            var list = new List<MarketItem>();
            try
            {
                using (var conn = new OracleConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new OracleCommand("COMMDIV.GET_ONLINE_MARKETS", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add(new OracleParameter("P_CURSOR", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        });
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                list.Add(new MarketItem
                                {
                                    StoreCode  = reader["STORE_CODE"]  != DBNull.Value ? Convert.ToInt32(reader["STORE_CODE"])  : 0,
                                    MarketName = reader["MARKET_NAME"]?.ToString() ?? ""
                                });
                            }
                        }
                    }
                }
            }
            catch { /* return empty list on error */ }
            return list;
        }

        // =====================================================
        //  HELPER: Check last data update for one market
        // =====================================================
        private DateTime? GetLastDataUpdate(int marketId)
        {
            try
            {
                using (var conn = new OracleConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new OracleCommand("COMMDIV.GET_LAST_DATA_UPDATE", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add(new OracleParameter("P_MARKET_ID", OracleDbType.Decimal)
                        {
                            Value = marketId
                        });

                        var pDate = new OracleParameter("P_DATE", OracleDbType.Date)
                        {
                            Direction = ParameterDirection.Output
                        };
                        cmd.Parameters.Add(pDate);

                        cmd.ExecuteNonQuery();

                        if (pDate.Value != null && pDate.Value != DBNull.Value)
                        {
                            var oraDate = (OracleDate)pDate.Value;
                            if (!oraDate.IsNull)
                                return oraDate.Value;
                        }
                        return null;
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        // =====================================================
        //  HELPER: Query PRO_POS_RECEIPTS_BY_CUSTTYPE
        // =====================================================
        private List<OnlineSalesSummary> QueryPosReceipts(
            DateTime dtFrom, DateTime dtTo, int? custType, List<int> validMarkets)
        {
            var list = new List<OnlineSalesSummary>();

            using (var conn = new OracleConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new OracleCommand("COMMDIV.PRO_POS_RECEIPTS_BY_CUSTTYPE", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    var pCust = new OracleParameter("P_CUSTTYPE", OracleDbType.Decimal);
                    pCust.Value = custType.HasValue ? (object)custType.Value : DBNull.Value;
                    cmd.Parameters.Add(pCust);

                    cmd.Parameters.Add(new OracleParameter("P_FROMDATE", OracleDbType.Date) { Value = dtFrom });
                    cmd.Parameters.Add(new OracleParameter("P_TODATE",   OracleDbType.Date) { Value = dtTo   });
                    cmd.Parameters.Add(new OracleParameter("P_RESULT",   OracleDbType.RefCursor)
                    {
                        Direction = ParameterDirection.Output
                    });

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int branchNo = reader["BRANCHNO"] != DBNull.Value
                                           ? Convert.ToInt32(reader["BRANCHNO"]) : 0;

                            // Filter to selected + validated markets only
                            if (!validMarkets.Contains(branchNo)) continue;

                            list.Add(new OnlineSalesSummary
                            {
                                BranchNo        = branchNo,
                                BranchName      = reader["BRANCHNAME"]?.ToString() ?? "",
                                ReceiptType     = reader["RECEIPTTYPE"] != DBNull.Value ? Convert.ToInt32(reader["RECEIPTTYPE"]) : 0,
                                ReceiptTypeDesc = reader["RECEIPTTYPE_DESC"]?.ToString() ?? "",
                                RealTotal       = reader["REAL_TOTAL"] != DBNull.Value ? Convert.ToDecimal(reader["REAL_TOTAL"]) : 0m
                            });
                        }
                    }
                }
            }

            return list.OrderBy(r => r.BranchNo).ThenBy(r => r.ReceiptType).ToList();
        }

        // =====================================================
        //  HELPER: SetViewBags
        // =====================================================
        private void SetViewBags(string from, string to, int? type, List<int> selectedMarkets)
        {
            ViewBag.FromDate        = from;
            ViewBag.ToDate          = to;
            ViewBag.CustType        = type;
            ViewBag.SelectedMarkets = selectedMarkets ?? new List<int>();
        }

        // =====================================================
        //  INNER MODELS
        // =====================================================

        public class MarketItem
        {
            public int    StoreCode  { get; set; }
            public string MarketName { get; set; }
        }

        public class OnlineSalesSummary
        {
            public int      BranchNo        { get; set; }
            public string   BranchName      { get; set; }
            public int      ReceiptType     { get; set; }
            public string   ReceiptTypeDesc { get; set; }
            public decimal  RealTotal       { get; set; }
        }
    }
}
