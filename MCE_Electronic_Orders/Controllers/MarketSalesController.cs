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
        public class ItemGroup
        {
            public string GROUP_1 { get; set; }
            public string GROUP_DESC { get; set; }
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
        public IActionResult marketreport()
        {
            var markets = GetMarkets();
            ViewBag.Markets = markets;

            var itemGroups = GetItemGroups();
            ViewBag.ItemGroups = itemGroups;
            return View();
        }


        private List<ItemGroup> GetItemGroups()
        {
            List<ItemGroup> itemGroups = new List<ItemGroup>();

            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                try
                {
                    connection.Open();
                    string query = "SELECT GROUP_1, GROUP_DESC FROM commdiv.ITEM_GROUP_1 ORDER BY GROUP_DESC";

                    using (OracleCommand command = new OracleCommand(query, connection))
                    {
                        using (OracleDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                itemGroups.Add(new ItemGroup
                                {
                                    GROUP_1 = reader["GROUP_1"].ToString(),
                                    GROUP_DESC = reader["GROUP_DESC"].ToString()
                                });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // يمكنك معالجة الخطأ هنا أو تسجيله
                    Console.WriteLine(ex.Message);
                }
            }

            return itemGroups;
        }



        [HttpGet]
        public JsonResult GetEoqData(string marketId, string foodNonfood)
        {
            try
            {
                // التحقق من المدخلات
                if (string.IsNullOrEmpty(marketId) || string.IsNullOrEmpty(foodNonfood))
                {
                    return Json(new { success = false, message = "الرجاء تحديد السوق ومجموعة المنتجات" });
                }

                // تحويل معرف السوق إلى رقم
                if (!int.TryParse(marketId, out int marketIdInt))
                {
                    return Json(new { success = false, message = "معرف السوق غير صحيح" });
                }

                var result = GetEoqDataFromDatabase(marketIdInt, foodNonfood);
                return Json(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
            }
        }

        private List<EoqData> GetEoqDataFromDatabase(int marketId, string foodNonfood)
        {
            List<EoqData> result = new List<EoqData>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                connection.Open();

                // تصحيح: استدعاء صحيح للإجراء المخزن مع جميع المعاملات
                using (OracleCommand command = new OracleCommand())
                {
                    command.Connection = connection;
                    command.CommandText = "commdiv.Get_eoq3_Data";
                    command.CommandType = CommandType.StoredProcedure;

                    // إضافة المعاملات
                    command.Parameters.Add("p_food_nonfood", OracleDbType.Varchar2).Value = foodNonfood;
                    command.Parameters.Add("p_MarketID", OracleDbType.Int32).Value = marketId;

                    // مهم: إضافة معامل مؤشر الإخراج
                    OracleParameter outputCursor = new OracleParameter();
                    outputCursor.ParameterName = "p_result_cursor";
                    outputCursor.OracleDbType = OracleDbType.RefCursor;
                    outputCursor.Direction = ParameterDirection.Output;
                    command.Parameters.Add(outputCursor);

                    // تنفيذ الإجراء وقراءة النتائج
                    using (OracleDataAdapter adapter = new OracleDataAdapter(command))
                    {
                        System.Data.DataTable dataTable = new System.Data.DataTable();
                        adapter.Fill(dataTable);

                        // تحويل البيانات إلى كائنات EoqData
                        foreach (DataRow row in dataTable.Rows)
                        {
                            result.Add(new EoqData
                            {
                                ItemCode = row["ITEM_CODE"]?.ToString() ?? "",
                                ShortName = row["SHORT_NAME"]?.ToString() ?? "",
                                Group1 = row["GROUP_1"]?.ToString() ?? "",
                                AgrmntNo = row["AGRMNTNO"]?.ToString() ?? "",
                                CompNo = row["COPMNO"]?.ToString() ?? "",
                                SalePrice = row["SALEPRICE"] != DBNull.Value ? Convert.ToDecimal(row["SALEPRICE"]) : 0,
                                SevenDaysSalesQty = row["7days_sales_QTY"] != DBNull.Value ? Convert.ToDecimal(row["7days_sales_QTY"]) : 0,
                                LastYearSales = row["last_year_sales"] != DBNull.Value ? Convert.ToDecimal(row["last_year_sales"]) : 0,
                                Eoq = row["EOQ"] != DBNull.Value ? Convert.ToDecimal(row["EOQ"]) : 0,
                                JardQty = row["JARDQTY"] != DBNull.Value ? Convert.ToDecimal(row["JARDQTY"]) : 0,
                                Plus = row["PLUS"] != DBNull.Value ? Convert.ToDecimal(row["PLUS"]) : 0,
                                Voucher = row["VOUCHER"] != DBNull.Value ? Convert.ToDecimal(row["VOUCHER"]) : 0,
                                Sales = row["SALES"] != DBNull.Value ? Convert.ToDecimal(row["SALES"]) : 0,
                                Stock = row["stock"] != DBNull.Value ? Convert.ToDecimal(row["stock"]) : 0
                            });
                        }

                    }
                }
            }

            return result;
        }
        // نموذج بيانات لتخزين نتائج البروسيجر
        public class EoqData
        {
            public string ItemCode { get; set; }
            public string ShortName { get; set; }
            public string Group1 { get; set; }
            public string AgrmntNo { get; set; }
            public string CompNo { get; set; }
            public decimal SalePrice { get; set; }
            public decimal SevenDaysSalesQty { get; set; }
            public decimal LastYearSales { get; set; }
            public decimal Eoq { get; set; }
            public decimal JardQty { get; set; }
            public decimal Plus { get; set; }
            public decimal Voucher { get; set; }
            public decimal Sales { get; set; }
            public decimal Stock { get; set; }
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