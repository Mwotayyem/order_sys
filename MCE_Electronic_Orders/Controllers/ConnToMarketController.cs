using ClosedXML.Excel; // ✅ استدعاء المكتبة
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;

namespace MCE_Electronic_Orders.Controllers
{
    public class ConnToMarket : Controller
    {
        private readonly IConfiguration _configuration;

        public ConnToMarket(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // الأكشن الرئيسي للتقرير
        public IActionResult Index(DateTime? fromDate, DateTime? toDate, string selectedMarket, string closeType)
        {
            DataSet ds = null;

            if (!string.IsNullOrEmpty(selectedMarket))
            {
                // الحصول على TNS_NAME للسوق المحدد
                string tnsName = GetTnsNameForMarket(selectedMarket);

                if (!string.IsNullOrEmpty(tnsName))
                {
                    ds = GetReportData(fromDate, toDate, closeType, selectedMarket, tnsName);
                }
            }

            ViewData["SelectedMarket"] = selectedMarket;
            ViewData["CloseType"] = closeType;

            return View(ds);
        }

        // الأكشن لجلب الأسواق (Dropdown) - مع إضافة معالجة الأخطاء
        [HttpGet]
        public JsonResult GetMarketsJson()
        {
            var markets = new List<object>();

            // خريطة التحويل للقيم المطلوبة
            var marketIdMap = new Dictionary<string, string>
            {
                { "2", "216" },
                { "3", "202" },
                { "4", "100" },
                { "7", "225" },
                { "8", "132" }
                // إذا في أرقام أخرى، أضفها هنا
            };

            try
            {
                string connString = _configuration.GetConnectionString("DefaultConnection");
                using (var conn = new OracleConnection(connString))
                {
                    // لاحظ أضفت TNS_NAME في كل استعلام محتمل
                    string[] possibleQueries =
                    {
                        "SELECT MARKET_ID AS BRANCHNO, MARKET_NAME AS MARKETNAME, TNS_NAME FROM MARKETS WHERE ACTIVE_FLAG = 1 ORDER BY MARKET_NAME",
                        "SELECT MARKET_ID AS BRANCHNO, MARKET_NAME AS MARKETNAME, TNS_NAME FROM ORION.MARKETS WHERE ACTIVE_FLAG = 1 ORDER BY MARKET_NAME",
                        "SELECT MARKET_ID AS BRANCHNO, MARKETNAME, TNS_NAME FROM MARKETS WHERE ACTIVE_FLAG = 1 ORDER BY MARKETNAME",
                        "SELECT MARKET_ID AS BRANCHNO, MARKETDESC AS MARKETNAME, TNS_NAME FROM MARKETS ORDER BY MARKETDESC"
                    };

                    conn.Open();
                    foreach (string query in possibleQueries)
                    {
                        try
                        {
                            using (var cmd = new OracleCommand(query, conn))
                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    string originalId = reader["BRANCHNO"].ToString();

                                    // استبدل بالقيمة الجديدة إذا موجودة في الخريطة
                                    string mappedId = marketIdMap.ContainsKey(originalId)
                                        ? marketIdMap[originalId]
                                        : originalId;

                                    markets.Add(new
                                    {
                                        Value = mappedId,
                                        Text = reader["MARKETNAME"].ToString(),
                                        TnsName = reader["TNS_NAME"].ToString()
                                    });
                                }

                                break; // إذا نجح الاستعلام، اخرج من الحلقة
                            }
                        }
                        catch (OracleException)
                        {
                            continue;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }

            return Json(markets);
        }

        // دالة جديدة للحصول على TNS_NAME للسوق المحدد
        private string GetTnsNameForMarket(string marketId)
        {
            try
            {
                string connString = _configuration.GetConnectionString("DefaultConnection");
                using (var conn = new OracleConnection(connString))
                {
                    // خريطة التحويل العكسية للبحث بالـ MARKET_ID الأصلي
                    var reverseMarketIdMap = new Dictionary<string, string>
                    {
                        { "216", "2" },
                        { "202", "3" },
                        { "100", "4" },
                        { "225", "7" },
                        { "132", "8" }
                    };

                    // التحقق إذا كان المرسل هو القيمة المحولة، نحتاج للبحث بالقيمة الأصلية
                    string searchId = reverseMarketIdMap.ContainsKey(marketId)
                        ? reverseMarketIdMap[marketId]
                        : marketId;

                    string[] possibleQueries =
                    {
                        "SELECT TNS_NAME FROM MARKETS WHERE MARKET_ID = :marketId AND ACTIVE_FLAG = 1",
                        "SELECT TNS_NAME FROM ORION.MARKETS WHERE MARKET_ID = :marketId AND ACTIVE_FLAG = 1"
                    };

                    conn.Open();
                    foreach (string query in possibleQueries)
                    {
                        try
                        {
                            using (var cmd = new OracleCommand(query, conn))
                            {
                                cmd.Parameters.Add(new OracleParameter("marketId", searchId));
                                var result = cmd.ExecuteScalar();
                                if (result != null)
                                {
                                    return result.ToString();
                                }
                            }
                        }
                        catch (OracleException)
                        {
                            continue;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // في حالة الخطأ، إرجاع null
                return null;
            }
            return null;
        }

        // دالة جلب التقرير المعدلة لاستخدام TNS
        private DataSet GetReportData(DateTime? fromDate, DateTime? toDate, string closeType, string marketNo, string tnsName)
        {
            var ds = new DataSet();
            try
            {
                // بناء connection string مع TNS_NAME المحدد
                string connStr = $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.70.60)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME={tnsName})));Persist Security Info=True;User Id=orion;Password=orion;";

                using (var conn = new OracleConnection(connStr))
                {
                    conn.Open();

                    string closeFilter = " AND XZ_TYPE = 'Z' ";

                    // ✅ الاستعلام المعدل مع الأعمدة الجديدة
                    string sql1 = @"
                        SELECT 
                            XZ_DATE AS التاريخ,
                            USR_NAME AS المستخدم,
                            XZ_VOUCHER AS رقم_الوصل,

                            -- المبيعات والعمليات
                            XZ_CASHSALES AS م_النقد,
                            XZ_INCASHSALES AS مدخل_النقد,

                            -- ✅ الفيزا
                            XZ_CREDITSALES AS الفيزا,

                            -- ✅ الكوبونات
                            XZ_COUPONSALES AS الكوبونات,

                            -- ✅ صافي الطلبات
                            (XZ_TALBATVALUE - XZ_TALBATRETURN) AS صافي_طلبات,

                            -- ✅ الذمم
                            XZ_RECEIVABLEVALUE AS الذمم,

                            -- ✅ صافي المبيعات النقدية
                            (XZ_CASHSALES - XZ_RETURNAMOUNT) AS صافي_المبيعات_النقدية, 

                            -- ✅ اجمالي محسوب (كل القيم مع بعض)
                            (NVL(XZ_CREDITSALES,0) 
                             + NVL(XZ_COUPONSALES,0) 
                             + NVL((XZ_CASHSALES - XZ_RETURNAMOUNT),0) 
                             + NVL((XZ_TALBATVALUE - XZ_TALBATRETURN),0) 
                             + NVL(XZ_RECEIVABLEVALUE,0)
                             + NVL((XZ_INCASHSALES - (XZ_CASHSALES - XZ_RETURNAMOUNT)),0)) AS اجمالي_المبيعات,

                            -- ✅ الفرق
                            (XZ_INCASHSALES - (XZ_CASHSALES - XZ_RETURNAMOUNT)) AS الفرق,

                            -- ✅ الحقول الجديدة (فارغة حالياً)
                            CAST(NULL AS NUMBER) AS النقد_بالوصل,
                            CAST(NULL AS NUMBER) AS فرق_النقد,
                            CAST(NULL AS NUMBER) AS اجمالي_الوصل,
                            CAST(NULL AS NUMBER) AS فرق_الاجمالي

                        FROM ORION.IN_POSXZ
                        LEFT JOIN ORION.SYS_USERS 
                            ON SYS_USERS.USR_NUMBER = IN_POSXZ.XZ_CASHEIR
                        WHERE XZ_DATE BETWEEN :fromDate AND :toDate " + closeFilter + @"
                        ORDER BY XZ_SERIAL";

                    // باقي الاستعلامات زي ما هي
                    var queries = new Dictionary<string, string>
                    {
                        { "Details", sql1 },
                        { "Summary", @"SELECT NVL(SUM(XZ_CASHSALES - XZ_RETURNAMOUNT),0) AS CashSales,
                                              NVL(SUM(XZ_INCASHSALES),0) AS InCashSales,
                                              NVL(SUM(XZ_CREDITSALES),0) AS VisaSales,
                                              NVL(SUM(XZ_COUPONSALES),0) AS CponSales,
                                              NVL(SUM(XZ_RETURNAMOUNT),0) AS RSales
                                       FROM ORION.IN_POSXZ
                                       WHERE XZ_DATE BETWEEN :fromDate AND :toDate " + closeFilter }
                    };

                    foreach (var q in queries)
                    {
                        using (var cmd = new OracleCommand(q.Value, conn))
                        {
                            cmd.Parameters.Add(new OracleParameter("fromDate", fromDate ?? DateTime.Now.AddDays(-7)));
                            cmd.Parameters.Add(new OracleParameter("toDate", toDate ?? DateTime.Now));

                            using (var da = new OracleDataAdapter(cmd))
                            {
                                da.Fill(ds, q.Key);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                var dt = new DataTable("Error");
                dt.Columns.Add("Message");
                dt.Rows.Add(ex.Message);
                ds.Tables.Add(dt);
            }
            return ds;
        }

        [HttpGet]
        public IActionResult ExportToExcel(DateTime? fromDate, DateTime? toDate, string selectedMarket, string closeType)
        {
            if (string.IsNullOrEmpty(selectedMarket))
                return BadRequest("يجب اختيار السوق أولاً.");

            // الحصول على TNS_NAME للسوق المحدد
            string tnsName = GetTnsNameForMarket(selectedMarket);

            if (string.IsNullOrEmpty(tnsName))
                return BadRequest("لم يتم العثور على معلومات الاتصال للسوق المحدد.");

            var ds = GetReportData(fromDate, toDate, closeType, selectedMarket, tnsName);

            using (var workbook = new XLWorkbook())
            {
                foreach (DataTable table in ds.Tables)
                {
                    var worksheet = workbook.Worksheets.Add(table.TableName);

                    // ✅ إدخال الأعمدة
                    for (int col = 0; col < table.Columns.Count; col++)
                    {
                        worksheet.Cell(1, col + 1).Value = table.Columns[col].ColumnName;
                        worksheet.Cell(1, col + 1).Style.Font.Bold = true;
                        worksheet.Cell(1, col + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
                    }

                    // ✅ إدخال البيانات
                    for (int row = 0; row < table.Rows.Count; row++)
                    {
                        for (int col = 0; col < table.Columns.Count; col++)
                        {
                            var cellValue = table.Rows[row][col];
                            worksheet.Cell(row + 2, col + 1).Value = cellValue == DBNull.Value ? null : cellValue.ToString();
                        }
                    }

                    worksheet.Columns().AdjustToContents(); // ✅ ضبط عرض الأعمدة
                }

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content,
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"MarketReport_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
                }
            }
        }

        // إضافة action للتحقق من الجداول المتاحة
        [HttpGet]
        public JsonResult CheckTables()
        {
            var tables = new List<object>();

            try
            {
                string connString = _configuration.GetConnectionString("DefaultConnection");

                using (var conn = new OracleConnection(connString))
                {
                    conn.Open();

                    // استعلام للحصول على جميع الجداول المتاحة
                    string sql = @"SELECT TABLE_NAME, OWNER 
                                  FROM ALL_TABLES 
                                  WHERE TABLE_NAME LIKE '%POS%' OR TABLE_NAME LIKE '%MARKET%' OR TABLE_NAME LIKE '%USER%'
                                  ORDER BY OWNER, TABLE_NAME";

                    using (var cmd = new OracleCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tables.Add(new
                            {
                                Owner = reader["OWNER"].ToString(),
                                TableName = reader["TABLE_NAME"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }

            return Json(tables);
        }
    }
}