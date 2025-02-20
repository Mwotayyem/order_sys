using System;
using System.Collections.Generic;
using System.Data;
using Oracle.ManagedDataAccess.Client;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Drawing.Charts;
using DocumentFormat.OpenXml.EMMA;
using Microsoft.Extensions.Hosting;
using Microsoft.Owin.BuilderProperties;

namespace MCE_Electronic_Orders.Controllers
{
    public class MarketSalesController : Controller
    {
        private readonly IConfiguration _configuration;

        public MarketSalesController(IConfiguration configuration)
        {
            _configuration = configuration;

        }

        public class Market
        {
            public string MarketName { get; set; }
            public string IpAddress { get; set; }
            public string StoreCode { get; set; }
        }

        public class SalesData
        {
            public string BranchNo { get; set; }
            public string Year { get; set; }
            public DateTime Date { get; set; }
            public decimal SalesAmount { get; set; }
            public decimal CashSales { get; set; }
            public decimal ReturnAmount { get; set; }
            public int SalesCount { get; set; }
            public int ReturnCount { get; set; }
            public decimal InCashSales { get; set; }
            public decimal CreditSales { get; set; }
            public decimal ReceivableValue { get; set; }
            public int TalbatCount { get; set; }
            public decimal TalbatReturn { get; set; }
            public int TalbatReturnCount { get; set; }
            public decimal CouponSales { get; set; }
            public int VisaCount { get; set; }
            public int Serial { get; set; }
            public string PosNo { get; set; }
            public decimal TalbatValue { get; set; }
            public decimal Voucher { get; set; }
            public string UserName { get; set; }
        }

        public IActionResult Index()
        {
            var markets = GetMarkets();
            ViewBag.Markets = markets;
            return View();
        }

        private List<Market> GetMarkets()
        {
            var markets = new List<Market>();
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var conn = new OracleConnection(connectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT MARKET_NAME, IP_ADDRESS, STORE_CODE FROM COMMDIV.MARKETS";
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            markets.Add(new Market
                            {
                                MarketName = reader["MARKET_NAME"].ToString(),
                                IpAddress = reader["IP_ADDRESS"].ToString(),
                                StoreCode = reader["STORE_CODE"].ToString()
                            });
                        }
                    }
                }
            }
            return markets;
        }


        [HttpGet]
        public JsonResult GetSalesData(string ipAddress, DateTime startDate, DateTime endDate)
        {
            var connection = $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={ipAddress})(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=ORION;Password=ORION;";
            var salesDataList = new List<SalesData>();

            using (var conn = new OracleConnection(connection))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
SELECT  
    XZ_BRANCHNO,
    XZ_YEAR,
    XZ_DATE,
    XZ_SALESAMOUNT,
    XZ_CASHSALES,
    XZ_RETURNAMOUNT,
    XZ_SALESCOUNT,
    XZ_RETURNCOUNT,
    XZ_INCASHSALES,
    XZ_CREDITSALES,
    XZ_RECEIVABLEVALUE,
    XZ_TALBATCOUNT,
    XZ_TALBATRETURN,
    XZ_TALBATRETURNCOUNT,
    XZ_COUPONSALES,
    XZ_VISACOUNT,
    XZ_SERIAL,
    XZ_POSNO,
    XZ_TALBATVALUE,
    XZ_VOUCHER,
    USR_NAME
FROM ORION.V_POSXZ 
WHERE TRUNC(XZ_DATE) BETWEEN TRUNC(:p_start_date) AND TRUNC(:p_end_date)
ORDER BY XZ_DATE, XZ_SERIAL ";




                    cmd.Parameters.Add(new OracleParameter
                    {
                        ParameterName = "p_start_date",
                        OracleDbType = OracleDbType.Date,
                        Value = startDate.Date
                    });

                    cmd.Parameters.Add(new OracleParameter
                    {
                        ParameterName = "p_end_date",
                        OracleDbType = OracleDbType.Date,
                        Value = endDate.Date
                    });

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            try
                            {
                                var salesData = new SalesData
                                {
                                    BranchNo = reader["XZ_BRANCHNO"]?.ToString(),
                                    Year = reader["XZ_YEAR"]?.ToString(),
                                    Date = reader["XZ_DATE"] != DBNull.Value ?
                                        Convert.ToDateTime(reader["XZ_DATE"]) : DateTime.MinValue,
                                    SalesAmount = reader["XZ_SALESAMOUNT"] != DBNull.Value ?
                                        Convert.ToDecimal(reader["XZ_SALESAMOUNT"]) : 0,
                                    CashSales = reader["XZ_CASHSALES"] != DBNull.Value ?
                                        Convert.ToDecimal(reader["XZ_CASHSALES"]) : 0,
                                    ReturnAmount = reader["XZ_RETURNAMOUNT"] != DBNull.Value ?
                                        Convert.ToDecimal(reader["XZ_RETURNAMOUNT"]) : 0,
                                    SalesCount = reader["XZ_SALESCOUNT"] != DBNull.Value ?
                                        Convert.ToInt32(reader["XZ_SALESCOUNT"]) : 0,
                                    ReturnCount = reader["XZ_RETURNCOUNT"] != DBNull.Value ?
                                        Convert.ToInt32(reader["XZ_RETURNCOUNT"]) : 0,
                                    InCashSales = reader["XZ_INCASHSALES"] != DBNull.Value ?
                                        Convert.ToDecimal(reader["XZ_INCASHSALES"]) : 0,
                                    CreditSales = reader["XZ_CREDITSALES"] != DBNull.Value ?
                                        Convert.ToDecimal(reader["XZ_CREDITSALES"]) : 0,
                                    ReceivableValue = reader["XZ_RECEIVABLEVALUE"] != DBNull.Value ?
                                        Convert.ToDecimal(reader["XZ_RECEIVABLEVALUE"]) : 0,
                                    TalbatCount = reader["XZ_TALBATCOUNT"] != DBNull.Value ?
                                        Convert.ToInt32(reader["XZ_TALBATCOUNT"]) : 0,
                                    TalbatReturn = reader["XZ_TALBATRETURN"] != DBNull.Value ?
                                        Convert.ToDecimal(reader["XZ_TALBATRETURN"]) : 0,
                                    TalbatReturnCount = reader["XZ_TALBATRETURNCOUNT"] != DBNull.Value ?
                                        Convert.ToInt32(reader["XZ_TALBATRETURNCOUNT"]) : 0,
                                    CouponSales = reader["XZ_COUPONSALES"] != DBNull.Value ?
                                        Convert.ToDecimal(reader["XZ_COUPONSALES"]) : 0,
                                    VisaCount = reader["XZ_VISACOUNT"] != DBNull.Value ?
                                        Convert.ToInt32(reader["XZ_VISACOUNT"]) : 0,
                                    Serial = reader["XZ_SERIAL"] != DBNull.Value ?
                                        Convert.ToInt32(reader["XZ_SERIAL"]) : 0,
                                    PosNo = reader["XZ_POSNO"]?.ToString(),
                                    TalbatValue = reader["XZ_TALBATVALUE"] != DBNull.Value ?
                                        Convert.ToDecimal(reader["XZ_TALBATVALUE"]) : 0,
                                    Voucher = reader["XZ_VOUCHER"] != DBNull.Value ?
                                        Convert.ToDecimal(reader["XZ_VOUCHER"]) : 0,
                                    UserName = reader["USR_NAME"]?.ToString()
                                };

                                salesDataList.Add(salesData);
                            }
                            catch (Exception ex)
                            {
                                throw new Exception($"خطأ في معالجة البيانات: {ex.Message}");
                            }
                        }
                    }
                }
            }

            return Json(salesDataList);
        }
    }
    }