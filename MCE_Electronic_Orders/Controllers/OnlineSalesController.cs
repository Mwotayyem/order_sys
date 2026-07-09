using Microsoft.AspNetCore.Authorization;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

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

        // GET: /OnlineSales/Index
        [HttpGet]
        public IActionResult Index()
        {
            return View(new List<OnlineSalesResult>());
        }

        // POST: /OnlineSales/Index
        [HttpPost]
        public IActionResult Index(string fromDate, string toDate, int? custType)
        {
            if (string.IsNullOrEmpty(fromDate) || string.IsNullOrEmpty(toDate))
            {
                ViewBag.Error = "يرجى تحديد تاريخ من وتاريخ إلى";
                ViewBag.FromDate = fromDate;
                ViewBag.ToDate = toDate;
                ViewBag.CustType = custType;
                return View(new List<OnlineSalesResult>());
            }

            DateTime dtFrom, dtTo;
            if (!DateTime.TryParse(fromDate, out dtFrom) || !DateTime.TryParse(toDate, out dtTo))
            {
                ViewBag.Error = "صيغة التاريخ غير صحيحة";
                ViewBag.FromDate = fromDate;
                ViewBag.ToDate = toDate;
                ViewBag.CustType = custType;
                return View(new List<OnlineSalesResult>());
            }

            var results = new List<OnlineSalesResult>();

            try
            {
                using (var conn = new OracleConnection(_connectionString))
                {
                    conn.Open();
                    using (var cmd = new OracleCommand("COMMDIV.PRO_POS_RECEIPTS_BY_CUSTTYPE", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // P_CUSTTYPE – pass null if "الكل" is selected
                        var pCustType = new OracleParameter("P_CUSTTYPE", OracleDbType.Decimal);
                        if (custType.HasValue)
                            pCustType.Value = custType.Value;
                        else
                            pCustType.Value = DBNull.Value;
                        cmd.Parameters.Add(pCustType);

                        cmd.Parameters.Add(new OracleParameter("P_FROMDATE", OracleDbType.Date) { Value = dtFrom });
                        cmd.Parameters.Add(new OracleParameter("P_TODATE", OracleDbType.Date) { Value = dtTo });

                        var pResult = new OracleParameter("P_RESULT", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        cmd.Parameters.Add(pResult);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                results.Add(new OnlineSalesResult
                                {
                                    BranchNo = reader["BRANCHNO"] != DBNull.Value ? Convert.ToInt32(reader["BRANCHNO"]) : 0,
                                    BranchName = reader["BRANCHNAME"]?.ToString() ?? "",
                                    ReceiptNo = reader["RECEIPTNO"] != DBNull.Value ? Convert.ToInt64(reader["RECEIPTNO"]) : 0,
                                    PosNo = reader["POSNO"] != DBNull.Value ? Convert.ToInt32(reader["POSNO"]) : 0,
                                    CurDateTime = reader["CURDATETIME"] != DBNull.Value ? Convert.ToDateTime(reader["CURDATETIME"]) : (DateTime?)null,
                                    CurYear = reader["CURYEAR"] != DBNull.Value ? Convert.ToInt32(reader["CURYEAR"]) : 0,
                                    CashierName = reader["CASHIERNAME"]?.ToString() ?? "",
                                    CustRef = reader["CUSTREF"]?.ToString() ?? "",
                                    ReceiptType = reader["RECEIPTTYPE"] != DBNull.Value ? Convert.ToInt32(reader["RECEIPTTYPE"]) : 0,
                                    CustType = reader["CUSTTYPE"]?.ToString() ?? "",
                                    RealTotal = reader["REAL_TOTAL"] != DBNull.Value ? Convert.ToDecimal(reader["REAL_TOTAL"]) : 0
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "حدث خطأ أثناء تنفيذ الاستعلام: " + ex.Message;
            }

            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;
            ViewBag.CustType = custType;

            return View(results);
        }

        // === Result Model ===
        public class OnlineSalesResult
        {
            public int BranchNo { get; set; }
            public string BranchName { get; set; }
            public long ReceiptNo { get; set; }
            public int PosNo { get; set; }
            public DateTime? CurDateTime { get; set; }
            public int CurYear { get; set; }
            public string CashierName { get; set; }
            public string CustRef { get; set; }
            public int ReceiptType { get; set; }
            public string CustType { get; set; }
            public decimal RealTotal { get; set; }
        }
    }
}
