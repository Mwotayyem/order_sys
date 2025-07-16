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
using Oracle.ManagedDataAccess.Types;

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
        public class DetailedItemGroup
        {
            public string GROUP_DESC { get; set; }
            public string GROUP_1 { get; set; }
            public string GROUP_2 { get; set; }
            public string GROUP_3 { get; set; }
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

            // تأكد من وجود هذا السطر
            var detailedGroups = GetDetailedGroups();
            ViewBag.DetailedGroups = detailedGroups;

            return View();
        }


        // دالة جديدة للحصول على المجموعات المفصلة
        private List<DetailedItemGroup> GetDetailedGroups()
        {
            List<DetailedItemGroup> detailedGroups = new List<DetailedItemGroup>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                try
                {
                    connection.Open();

                    using (OracleCommand command = new OracleCommand())
                    {
                        command.Connection = connection;
                        command.CommandText = "COMMDIV.GET_GROUPS";
                        command.CommandType = CommandType.StoredProcedure;

                        // معامل مؤشر الإخراج
                        OracleParameter outputCursor = new OracleParameter("p_cursor", OracleDbType.RefCursor);
                        outputCursor.Direction = ParameterDirection.Output;
                        command.Parameters.Add(outputCursor);

                        // تنفيذ الإجراء
                        command.ExecuteNonQuery();

                        // قراءة النتائج من المؤشر
                        using (OracleDataReader reader = ((OracleRefCursor)outputCursor.Value).GetDataReader())
                        {
                            while (reader.Read())
                            {
                                detailedGroups.Add(new DetailedItemGroup
                                {
                                    GROUP_DESC = reader[0]?.ToString() ?? "",
                                    GROUP_1 = reader["GROUP_1"]?.ToString() ?? "",
                                    GROUP_2 = reader["GROUP_2"]?.ToString() ?? "",
                                    GROUP_3 = reader["GROUP_3"]?.ToString() ?? ""
                                });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"خطأ في GetDetailedGroups: {ex.Message}");
                    throw new Exception($"فشل في جلب المجموعات المفصلة: {ex.Message}", ex);
                }
            }

            return detailedGroups;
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
                                    GROUP_1 = reader["GROUP_1"]?.ToString() ?? "",
                                    GROUP_DESC = reader["GROUP_DESC"]?.ToString() ?? ""
                                });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"خطأ في GetItemGroups: {ex.Message}");
                    // إضافة تسجيل مفصل للخطأ
                    throw new Exception($"فشل في جلب مجموعات الأصناف: {ex.Message}", ex);
                }
            }

            return itemGroups;
        }

        [HttpGet]
        public JsonResult GetEoqData(string marketId, string foodNonfood, string foodNonfood2 = "", string foodNonfood3 = "")
        {
            try
            {
                // التحقق من صحة المدخلات
                if (string.IsNullOrWhiteSpace(marketId) || string.IsNullOrWhiteSpace(foodNonfood))
                {
                    return Json(new
                    {
                        success = false,
                        message = "الرجاء تحديد السوق ومجموعة المنتجات",
                        error_code = "INVALID_INPUT"
                    });
                }

                // تحويل معرف السوق إلى رقم
                if (!int.TryParse(marketId, out int marketIdInt) || marketIdInt <= 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "معرف السوق غير صحيح",
                        error_code = "INVALID_MARKET_ID"
                    });
                }

                var result = GetEoqDataFromDatabase(marketIdInt, foodNonfood, foodNonfood2, foodNonfood3);
                return Json(new
                {
                    success = true,
                    data = result,
                    count = result.Count
                });
            }
            catch (OracleException oex)
            {
                // معالجة خاصة لأخطاء Oracle
                string errorMessage = GetOracleErrorMessage(oex);
                return Json(new
                {
                    success = false,
                    message = errorMessage,
                    error_code = $"ORA-{oex.Number}",
                    technical_details = oex.Message
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "حدث خطأ في النظام",
                    error_code = "SYSTEM_ERROR",
                    technical_details = ex.Message
                });
            }
        }

        private string GetOracleErrorMessage(OracleException oex)
        {
            switch (oex.Number)
            {
                case 1008:
                    return "ليست كل المتغيرات مربوطة بالاستعلام";
                case 6512:
                    return "خطأ في تنفيذ الإجراء المخزن";
                case 942:
                    return "الجدول أو العرض غير موجود";
                case 1017:
                    return "اسم المستخدم أو كلمة المرور غير صحيحة";
                case 12154:
                    return "لا يمكن الاتصال بقاعدة البيانات";
                default:
                    return $"خطأ في قاعدة البيانات: {oex.Message}";
            }
        }

        private List<EoqData> GetEoqDataFromDatabase(int marketId, string foodNonfood, string foodNonfood2 = "", string foodNonfood3 = "")
        {
            List<EoqData> result = new List<EoqData>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                try
                {
                    connection.Open();

                    using (OracleCommand command = new OracleCommand())
                    {
                        command.Connection = connection;
                        command.CommandText = "COMMDIV.Get_eoq3_Data";
                        command.CommandType = CommandType.StoredProcedure;

                        // تعيين timeout أطول للاستعلامات المعقدة
                        command.CommandTimeout = 300; // 5 دقائق

                        // إضافة المعاملات بالترتيب الصحيح
                        command.Parameters.Add(new OracleParameter("p_food_nonfood", OracleDbType.Varchar2, foodNonfood, ParameterDirection.Input));
                        command.Parameters.Add(new OracleParameter("p_food_nonfood2", OracleDbType.Varchar2, foodNonfood2, ParameterDirection.Input));
                        command.Parameters.Add(new OracleParameter("p_food_nonfood3", OracleDbType.Varchar2, foodNonfood3, ParameterDirection.Input));
                        command.Parameters.Add(new OracleParameter("p_MarketID", OracleDbType.Int32, marketId, ParameterDirection.Input));

                        // معامل مؤشر الإخراج
                        OracleParameter outputCursor = new OracleParameter("p_result_cursor", OracleDbType.RefCursor);
                        outputCursor.Direction = ParameterDirection.Output;
                        command.Parameters.Add(outputCursor);

                        // تنفيذ الإجراء
                        command.ExecuteNonQuery();

                        // قراءة النتائج من المؤشر
                        using (OracleDataReader reader = ((OracleRefCursor)outputCursor.Value).GetDataReader())
                        {
                            while (reader.Read())
                            {
                                result.Add(new EoqData
                                {
                                    MasterCode = GetSafeString(reader, "MASTER_CODE"),
                                    ItemCode = GetSafeString(reader, "ITEM_CODE"),
                                    ShortName = GetSafeString(reader, "SHORT_NAME"),
                                    Group1 = GetSafeString(reader, "GROUP_1"),
                                    AgrmntNo = GetSafeString(reader, "AGRMNTNO"),
                                    CompNo = GetSafeString(reader, "COPMNO"),
                                    SalePrice = GetSafeDecimal(reader, "SALEPRICE"),
                                    SevenDaysSalesQty = GetSafeDecimal(reader, "7days_sales_QTY"),
                                    LastYearSales = GetSafeDecimal(reader, "last_year_sales"),
                                    Eoq = GetSafeDecimal(reader, "EOQ"),
                                    JardQty = GetSafeDecimal(reader, "JARDQTY"),
                                    Plus = GetSafeDecimal(reader, "PLUS"),
                                    Voucher = GetSafeDecimal(reader, "VOUCHER"),
                                    Sales = GetSafeDecimal(reader, "SALES"),
                                    Stock = GetSafeDecimal(reader, "STOCK")
                                });
                            }
                        }
                    }
                }
                catch (OracleException oex)
                {
                    Console.WriteLine($"Oracle خطأ في GetEoqDataFromDatabase: {oex.Message}");
                    Console.WriteLine($"رقم الخطأ: {oex.Number}");
                    throw new Exception($"خطأ في قاعدة البيانات: {GetOracleErrorMessage(oex)}", oex);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"خطأ عام في GetEoqDataFromDatabase: {ex.Message}");
                    throw;
                }
            }

            return result;
        }
        // دوال مساعدة لاستخراج البيانات بأمان
        private string GetSafeString(OracleDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                return reader.IsDBNull(ordinal) ? "" : reader.GetString(ordinal);
            }
            catch
            {
                return "";
            }
        }

        private decimal GetSafeDecimal(OracleDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                return reader.IsDBNull(ordinal) ? 0 : reader.GetDecimal(ordinal);
            }
            catch
            {
                return 0;
            }
        }

        // نموذج بيانات محسن
        public class EoqData
        {
            public string MasterCode { get; set; } = "";
            public string ItemCode { get; set; } = "";
            public string ShortName { get; set; } = "";
            public string Group1 { get; set; } = "";
            public string AgrmntNo { get; set; } = "";
            public string CompNo { get; set; } = "";
            public decimal SalePrice { get; set; } = 0;
            public decimal SevenDaysSalesQty { get; set; } = 0;
            public decimal LastYearSales { get; set; } = 0;
            public decimal Eoq { get; set; } = 0;
            public decimal JardQty { get; set; } = 0;
            public decimal Plus { get; set; } = 0;
            public decimal Voucher { get; set; } = 0;
            public decimal Sales { get; set; } = 0;
            public decimal Stock { get; set; } = 0;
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