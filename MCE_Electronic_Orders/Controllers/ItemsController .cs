using MCE_Electronic_Orders;
using MCE_Electronic_Orders.Auth;
using Microsoft.AspNetCore.Authorization;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore; // ✅ EF Core فقط
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.TeamFoundation.Common;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Data;
// using System.Data.Entity; // ❌ احذف هذا السطر تماماً
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

[Route("Items")]
[Authorize(Roles = "enter_materials,attach_images,edit_prices,approve_prices,inquiry_market_materials,market_analysis,inquiry_materials,dispensed_quantities_report,coupons_inquiry,admin")]
public class ItemsController : Controller
{
    private readonly string _connectionString;
    private readonly ILogger<ItemsController> _logger;
    private readonly ModelContext _context;



    public ItemsController(IConfiguration configuration, ILogger<ItemsController> logger, ModelContext context)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection");
        _logger = logger;
        _context = context;
        
        // Set EPPlus license context (required for EPPlus 5.0+)
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }
    [HttpGet("CouponInfo")]
    [Authorize(Roles = "coupons_inquiry,admin")]
    public async Task<IActionResult> CouponInfo()
    {
        // Fetch company list for dropdown
        List<SelectListItem> companyList = await GetCompanyList();
        ViewBag.CompanyList = companyList;

        return View("CouponInfo");
    }

    private async Task<List<SelectListItem>> GetCompanyList()
    {
        List<SelectListItem> companyList = new List<SelectListItem>();

        try  
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "MCECARD.GetCharityCompanies";
                    command.CommandType = CommandType.StoredProcedure;

                    var refCursor = new OracleParameter
                    {
                        ParameterName = "P_CURSOR",
                        OracleDbType = OracleDbType.RefCursor,
                        Direction = ParameterDirection.Output
                    };
                    command.Parameters.Add(refCursor);

                    await command.ExecuteNonQueryAsync();

                    using (var reader = ((OracleRefCursor)refCursor.Value).GetDataReader())
                    {
                        while (await reader.ReadAsync())
                        {
                            companyList.Add(new SelectListItem
                            {
                                Value = reader["CH_COM_ID"].ToString(),
                                Text = reader["CH_COM_DESC"].ToString()
                            });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving company list");
            companyList.Add(new SelectListItem 
            { 
                Value = "", 
                Text = "خطأ في جلب البيانات: " + ex.Message 
            });
        }

        return companyList;
    }

    [HttpGet("GetItemData")]
    [Authorize(Roles = "inquiry_materials,admin")]
    public async Task<IActionResult> GetItemData()
    {
        var viewModel = new ItemViewModel();
        viewModel.Groups = await GetGroupsAsync();
        return View(viewModel);
    }

    [HttpGet("/Items/Offers")]
    [Authorize(Roles = "inquiry_market_materials,admin")]
    public IActionResult Offers()
    {
        return View();
    }
    [HttpPost("/Items/Offers")]
    public async Task<IActionResult> Offers(int offerYear, string fromDate, string toDate)
    {
        List<dynamic> results = new List<dynamic>();
        string query = @"SELECT DISTINCT OFFRESID, ITEMNO, ITEMSHORTNAME, ITEM_CURR_PRICE, ITEM_OFFER_PRICE, ITEM_MCE_COST, ITEM_COMPANY_COST, SUM(ITEMQTY) AS TotalQty,
                            (SUM(ITEMQTY) * ITEM_COMPANY_COST) AS CompanyCost,
                            (SUM(ITEMQTY) * ITEM_MCE_COST) AS MCECost
                        FROM ALL_MCE.TBL_IN_POSRECEIPTDTL
                        INNER JOIN COMMDIV.OFFER_ITEMS@LIVE_MCE B ON B.OFFER_NO = TBL_IN_POSRECEIPTDTL.OFFRESID
                            AND B.ITEM_CODE = TBL_IN_POSRECEIPTDTL.ITEMNO
                            AND B.OFFER_YEAR = :offerYear
                        WHERE CREATED_DATE BETWEEN TO_DATE(:fromDate, 'DD/MM/YYYY HH24:MI:SS') AND TO_DATE(:toDate, 'DD/MM/YYYY HH24:MI:SS')
                            AND OFFRESID <> 0
                        GROUP BY OFFRESID, ITEMNO, ITEMSHORTNAME, ITEM_CURR_PRICE, ITEM_OFFER_PRICE, ITEM_MCE_COST, ITEM_COMPANY_COST
                        ORDER BY OFFRESID";

        using (OracleConnection conn = new OracleConnection(_connectionString))
        using (OracleCommand cmd = new OracleCommand(query, conn))
        {
            cmd.Parameters.Add(new OracleParameter("offerYear", offerYear));
            cmd.Parameters.Add(new OracleParameter("fromDate", fromDate));
            cmd.Parameters.Add(new OracleParameter("toDate", toDate));

            try
            {
                await conn.OpenAsync();
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        results.Add(new
                        {
                            OFFRESID = reader["OFFRESID"].ToString(),
                            ITEMNO = reader["ITEMNO"].ToString(),
                            ITEMSHORTNAME = reader["ITEMSHORTNAME"].ToString(),
                            ITEM_CURR_PRICE = reader["ITEM_CURR_PRICE"].ToString(),
                            ITEM_OFFER_PRICE = reader["ITEM_OFFER_PRICE"].ToString(),
                            ITEM_MCE_COST = reader["ITEM_MCE_COST"].ToString(),
                            ITEM_COMPANY_COST = reader["ITEM_COMPANY_COST"].ToString(),
                            TotalQty = reader["TotalQty"].ToString(),
                            CompanyCost = reader["CompanyCost"].ToString(),
                            MCECost = reader["MCECost"].ToString()
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing SQL query.");
                ViewBag.Error = "حدث خطأ أثناء جلب البيانات.";
                return View();
            }
        }

        return View(results);
    }
    [HttpGet("GetCouponInfo/{barcode}")]
    public async Task<IActionResult> GetCouponInfo(string barcode)
    {   
        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "MCECARD.GetCouponInfo";
                    command.CommandType = CommandType.StoredProcedure;

                    command.Parameters.Add("P_BARCODE", OracleDbType.Varchar2).Value = barcode;
                    
                    var refCursor = new OracleParameter
                    {
                        ParameterName = "P_CURSOR",
                        OracleDbType = OracleDbType.RefCursor,
                        Direction = ParameterDirection.Output
                    };
                    command.Parameters.Add(refCursor);

                    await command.ExecuteNonQueryAsync();

                    using (var reader = ((OracleRefCursor)refCursor.Value).GetDataReader())
                    {
                        var results = GetDynamicResult(reader);
                        
                        if (results.Count > 0)
                        {
                            // Calculate stats for single result
                            int soldCount = 0;
                            int unsoldCount = 0;
                            var firstRow = results[0];
                            if (firstRow.ContainsKey("حالة البيع"))
                            {
                                string s = firstRow["حالة البيع"]?.ToString() ?? "";
                                if (s.Contains("غير مباع")) unsoldCount = 1;
                                else if (s.Contains("مباع")) soldCount = 1;
                            }

                            return Json(new { 
                                result = results[0], 
                                soldCount = soldCount, 
                                unsoldCount = unsoldCount 
                            });
                        }
                        return NotFound(new { message = "الكوبون غير موجود" });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving coupon information for barcode: {Barcode}", barcode);
            return StatusCode(500, new { message = "حدث خطأ أثناء جلب معلومات الكوبون" });
        }
    }


    [HttpGet("GetCouponInfoBySerial")]
    public async Task<IActionResult> GetCouponInfoBySerial(string serial, string batchNo, string company)
    {
        if (string.IsNullOrEmpty(company))
        {
            return BadRequest(new { message = "الرجاء اختيار الشركة" });
        }

        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "MCECARD.GetCouponInfoBySerial";
                    command.CommandType = CommandType.StoredProcedure;

                    // Pass parameters. SP should handle NULLs if logic requires.
                    // Based on previous code, logic differs if serial is present. 
                    // We assume the SP handles this logic now.
                    
                    command.Parameters.Add("P_SERIAL", OracleDbType.Varchar2).Value = (object)serial ?? DBNull.Value;
                    command.Parameters.Add("P_BATCHNO", OracleDbType.Varchar2).Value = (object)batchNo ?? DBNull.Value;
                    command.Parameters.Add("P_COMPANY", OracleDbType.Varchar2).Value = company;

                    var refCursor = new OracleParameter
                    {
                        ParameterName = "P_CURSOR",
                        OracleDbType = OracleDbType.RefCursor,
                        Direction = ParameterDirection.Output
                    };
                    command.Parameters.Add(refCursor);

                    await command.ExecuteNonQueryAsync();

                    using (var reader = ((OracleRefCursor)refCursor.Value).GetDataReader())
                    {
                        var results = GetDynamicResult(reader);

                        if (results.Count > 0)
                        {
                            // Calculate stats for multiple results
                            int soldCount = 0;
                            int unsoldCount = 0;
                            foreach (var row in results)
                            {
                                if (row.ContainsKey("حالة البيع"))
                                {
                                    string s = row["حالة البيع"]?.ToString() ?? "";
                                    if (s.Contains("غير مباع")) unsoldCount++;
                                    else if (s.Contains("مباع")) soldCount++;
                                }
                            }

                            return Json(new { 
                                results = results, 
                                soldCount = soldCount, 
                                unsoldCount = unsoldCount 
                            });
                        }
                        return NotFound(new { message = "لا توجد نتائج للبحث" });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving coupon information. Serial: {Serial}, BatchNo: {BatchNo}, Company: {Company}", serial, batchNo, company);
            return StatusCode(500, new { message = "حدث خطأ أثناء جلب معلومات الكوبون" });
        }
    }

    [HttpGet("GetCouponUsageDetails/{barcode}")]
    public async Task<IActionResult> GetCouponUsageDetails(string barcode)
    {
        if (string.IsNullOrEmpty(barcode))
        {
            return BadRequest(new { message = "الباركود مطلوب" });
        }

        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "MCECARD.GetCouponRECEIPTSInfo";
                    command.CommandType = CommandType.StoredProcedure;

                    command.Parameters.Add("P_SERIAL", OracleDbType.Varchar2).Value = barcode;
                    
                    var refCursor = new OracleParameter
                    {
                        ParameterName = "P_CURSOR",
                        OracleDbType = OracleDbType.RefCursor,
                        Direction = ParameterDirection.Output
                    };
                    command.Parameters.Add(refCursor);

                    await command.ExecuteNonQueryAsync();

                    using (var reader = ((OracleRefCursor)refCursor.Value).GetDataReader())
                    {
                        var results = GetDynamicResult(reader);
                        return Json(new { success = true, results = results });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving coupon usage details for barcode: {Barcode}", barcode);
            return StatusCode(500, new { message = "حدث خطأ أثناء جلب تفاصيل الاستخدام" });
        }
    }
      
    private List<Dictionary<string, object>> GetDynamicResult(OracleDataReader reader)
    {
        var results = new List<Dictionary<string, object>>();
        var columnNames = new List<string>();

        for (int i = 0; i < reader.FieldCount; i++)
        {
            columnNames.Add(reader.GetName(i));
        }

        while (reader.Read())
        {
            var row = new Dictionary<string, object>();
            foreach (var col in columnNames)
            {
                var val = reader[col];
                row[col] = val == DBNull.Value ? null : val;
            }
            results.Add(row);
        }
        return results;
    }

    //[HttpGet("TransactionHistory")]
    //public IActionResult TransactionHistory()
    //{
    //    // جلب الأسواق
    //    List<SelectListItem> markets = new List<SelectListItem>();
    //    using (OracleConnection conn = new OracleConnection(_connectionString))
    //    {
    //        conn.Open();
    //        using (OracleCommand cmd = new OracleCommand(
    //            "SELECT STORE_CODE, MARKET_NAME FROM COMMDIV.MARKETS", conn))
    //        {
    //            using (OracleDataReader reader = cmd.ExecuteReader())
    //            {
    //                while (reader.Read())
    //                {
    //                    markets.Add(new SelectListItem
    //                    {
    //                        Value = reader["STORE_CODE"].ToString(),
    //                        Text = reader["MARKET_NAME"].ToString()
    //                    });
    //                }
    //            }
    //        }
    //    }
    //    ViewBag.Markets = markets;
    //    return View();
    //}


    [HttpGet("TransactionHistory")]
    [Authorize(Roles = "dispensed_quantities_report,admin")]
    public async Task<IActionResult> TransactionHistory()
    {
        var helper = new MarketHelper(_connectionString, _logger);
        ViewBag.Markets = await helper.GetMarketsAsync();

        return View();
    }



    [HttpPost]
    public JsonResult GetTransactionDetails([FromBody] TransactionRequest request)
    {
        if (request == null || string.IsNullOrEmpty(request.itemCode))
        {
            return Json(new { error = "Invalid input parameters" });
        }

        List<object> results = new List<object>();
        string[] itemCodes = request.itemCode.Split(',', StringSplitOptions.RemoveEmptyEntries);

        try
        {
            using (OracleConnection conn = new OracleConnection(_connectionString))
            {
                conn.Open();
                foreach (var code in itemCodes)
                {
                    using (OracleCommand cmd = new OracleCommand("COMMDIV.GET_TRANSACTION_DETAILS", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // إضافة المعاملات للبروسيدر
                        cmd.Parameters.Add("P_ITEMCODE", OracleDbType.Varchar2).Value = code.Trim();

                        // تحويل التواريخ وتعيين قيم افتراضية إذا لم تُمرر
                        DateTime fromDateTime = new DateTime(2025, 1, 1); // تاريخ افتراضي
                        DateTime toDateTime = DateTime.Now; // التاريخ الحالي

                        if (!string.IsNullOrEmpty(request.fromDate))
                        {
                            if (DateTime.TryParse(request.fromDate, out DateTime parsedFromDate))
                            {
                                fromDateTime = parsedFromDate;
                            }
                        }

                        if (!string.IsNullOrEmpty(request.toDate))
                        {
                            if (DateTime.TryParse(request.toDate, out DateTime parsedToDate))
                            {
                                toDateTime = parsedToDate;
                            }
                        }

                        cmd.Parameters.Add("P_FROMDATE", OracleDbType.Date).Value = fromDateTime;
                        cmd.Parameters.Add("P_TODATE", OracleDbType.Date).Value = toDateTime;

                        // معالجة marketCode - تمرير null إذا لم يُحدد
                        if (request.marketCode.HasValue)
                        {
                            cmd.Parameters.Add("P_MARKETCODE", OracleDbType.Int32).Value = request.marketCode.Value;
                        }
                        else
                        {
                            cmd.Parameters.Add("P_MARKETCODE", OracleDbType.Int32).Value = DBNull.Value;
                        }

                        // إضافة معامل RefCursor للإخراج
                        var refCursor = new OracleParameter
                        {
                            ParameterName = "CUR",
                            OracleDbType = OracleDbType.RefCursor,
                            Direction = ParameterDirection.Output
                        };
                        cmd.Parameters.Add(refCursor);

                        // تنفيذ البروسيدر
                        cmd.ExecuteNonQuery();

                        // قراءة النتائج من RefCursor
                        using (var reader = ((OracleRefCursor)refCursor.Value).GetDataReader())
                        {
                            while (reader.Read())
                            {
                                results.Add(new
                                {
                                    itemName = SafeGetString(reader, "ITEMNAME"),
                                    itemCode = SafeGetString(reader, "ITEMCODE"),
                                    netQuantity = SafeGetDecimal(reader, "صافي"),
                                    averagePrice = SafeGetDecimal(reader, "AVERAGEPRICE"),
                                    issueQty = SafeGetDecimal(reader, "صرف"),
                                    returnQty = SafeGetDecimal(reader, "مرتجع"),
                                    rotatedToQty = SafeGetDecimal(reader, "تدوير اليه"),
                                    rotatedFromQty = SafeGetDecimal(reader, "تدوير منه")
                                });
                            }
                        }
                    }
                }
            }

            return Json(results);
        }
        catch (Exception ex)
        {
            return Json(new
            {
                error = ex.Message,
                stackTrace = ex.StackTrace,
                innerException = ex.InnerException?.Message,
                requestData = new
                {
                    itemCode = request.itemCode,
                    fromDate = request.fromDate,
                    toDate = request.toDate,
                    marketCode = request.marketCode
                }
            });
        }
    }

    // دوال مساعدة آمنة لقراءة البيانات
    private string SafeGetString(OracleDataReader reader, string columnName)
    {
        try
        {
            int ordinal = reader.GetOrdinal(columnName);
            if (reader.IsDBNull(ordinal))
                return "";

            object value = reader.GetValue(ordinal);
            return value?.ToString() ?? "";
        }
        catch
        {
            return "";
        }
    }

    private decimal SafeGetDecimal(OracleDataReader reader, string columnName)
    {
        try
        {
            int ordinal = reader.GetOrdinal(columnName);
            if (reader.IsDBNull(ordinal))
                return 0m;

            object value = reader.GetValue(ordinal);

            // محاولة تحويل القيمة بطرق مختلفة
            if (value == null) return 0m;

            if (value is decimal dec)
                return dec;

            if (value is double dbl)
                return (decimal)dbl;

            if (value is float flt)
                return (decimal)flt;

            if (value is int intVal)
                return (decimal)intVal;

            if (value is long longVal)
                return (decimal)longVal;

            // محاولة التحويل من نص
            if (decimal.TryParse(value.ToString(), out decimal result))
                return result;

            return 0m;
        }
        catch
        {
            return 0m;
        }
    }





    [HttpGet]
    public IActionResult ExportTransactionToExcel(string itemCode, DateTime? fromDate, DateTime? toDate, int marketCode = 0)
    {
        if (string.IsNullOrEmpty(itemCode) && marketCode == 0)
        {
            return BadRequest("Invalid request parameters");
        }

        List<object> results = new List<object>();
        string[] itemCodes = itemCode.Split(',', StringSplitOptions.RemoveEmptyEntries);

        try
        {
            using (OracleConnection conn = new OracleConnection(_connectionString))
            {
                conn.Open();
                foreach (var code in itemCodes)
                {
                    using (OracleCommand cmd = new OracleCommand("GET_TRANSACTION_DETAILS", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("P_ITEMCODE", OracleDbType.Varchar2).Value = code.Trim();
                        cmd.Parameters.Add("P_FROMDATE", OracleDbType.Date).Value = fromDate;
                        cmd.Parameters.Add("P_TODATE", OracleDbType.Date).Value = toDate;
                        cmd.Parameters.Add("P_MARKETCODE", OracleDbType.Int32).Value =
                            (marketCode == 0 ? (int?)null : marketCode);

                        var refCursor = new OracleParameter
                        {
                            ParameterName = "CUR",
                            OracleDbType = OracleDbType.RefCursor,
                            Direction = ParameterDirection.Output
                        };
                        cmd.Parameters.Add(refCursor);

                        // Execute the stored procedure
                        cmd.ExecuteNonQuery();

                        // Read from the RefCursor
                        using (var reader = ((OracleRefCursor)refCursor.Value).GetDataReader())
                        {
                            while (reader.Read())
                            {
                                results.Add(new
                                {
                                    ItemName = SafeGetString(reader, "ITEMNAME"),
                                    ItemCode = SafeGetString(reader, "ITEMCODE"),
                                    NetQuantity = SafeGetDecimal(reader, "صافي"),
                                    AveragePrice = SafeGetDecimal(reader, "AVERAGEPRICE"),
                                    IssueQty = SafeGetDecimal(reader, "صرف"),
                                    ReturnQty = SafeGetDecimal(reader, "مرتجع"),
                                    RotatedToQty = SafeGetDecimal(reader, "تدوير اليه"),
                                    RotatedFromQty = SafeGetDecimal(reader, "تدوير منه")
                                });
                            }
                        }
                    }
                }
            }

            // إنشاء حزمة إكسل (Excel Package)
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("سجل المعاملات");

                // إضافة الرؤوس
                worksheet.Cells[1, 1].Value = "اسم المادة";
                worksheet.Cells[1, 2].Value = "رقم المادة";
                worksheet.Cells[1, 3].Value = "السعر";
                worksheet.Cells[1, 4].Value = "صرف";
                worksheet.Cells[1, 5].Value = "مرتجع";
                worksheet.Cells[1, 6].Value = "تدوير اليه";
                worksheet.Cells[1, 7].Value = "تدوير منه";
                worksheet.Cells[1, 8].Value = "الكمية الصافية";

                // تنسيق الرؤوس
                using (var range = worksheet.Cells[1, 1, 1, 8])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                    range.Style.Border.BorderAround(OfficeOpenXml.Style.ExcelBorderStyle.Thin);
                }

                // إضافة البيانات
                int row = 2;
                decimal totalQuantity = 0;
                decimal totalPrice = 0;
                decimal totalIssue = 0;
                decimal totalReturn = 0;
                decimal totalRotatedTo = 0;
                decimal totalRotatedFrom = 0;

                foreach (dynamic item in results)
                {
                    worksheet.Cells[row, 1].Value = item.ItemName;
                    worksheet.Cells[row, 2].Value = item.ItemCode;
                    worksheet.Cells[row, 3].Value = item.AveragePrice;
                    worksheet.Cells[row, 4].Value = item.IssueQty;
                    worksheet.Cells[row, 5].Value = item.ReturnQty;
                    worksheet.Cells[row, 6].Value = item.RotatedToQty;
                    worksheet.Cells[row, 7].Value = item.RotatedFromQty;
                    worksheet.Cells[row, 8].Value = item.NetQuantity;

                    // تنسيق الخلايا الرقمية
                    worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
                    using (var range = worksheet.Cells[row, 4, row, 8])
                    {
                        range.Style.Numberformat.Format = "#,##0";
                    }

                    totalQuantity += item.NetQuantity;
                    totalPrice += item.AveragePrice;
                    totalIssue += item.IssueQty;
                    totalReturn += item.ReturnQty;
                    totalRotatedTo += item.RotatedToQty;
                    totalRotatedFrom += item.RotatedFromQty;

                    row++;
                }

                // إضافة الإجماليات
                worksheet.Cells[row, 1].Value = "المجموع";
                worksheet.Cells[row, 3].Value = results.Count > 0 ? totalPrice / results.Count : 0; // متوسط السعر
                worksheet.Cells[row, 4].Value = totalIssue;
                worksheet.Cells[row, 5].Value = totalReturn;
                worksheet.Cells[row, 6].Value = totalRotatedTo;
                worksheet.Cells[row, 7].Value = totalRotatedFrom;
                worksheet.Cells[row, 8].Value = totalQuantity;

                // تنسيق الإجماليات
                using (var range = worksheet.Cells[row, 1, row, 8])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                    range.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Double;
                }

                // تنسيق الأرقام في الإجماليات
                worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
                using (var range = worksheet.Cells[row, 4, row, 8])
                {
                    range.Style.Numberformat.Format = "#,##0";
                }

                // أوتوفيت لجميع الأعمدة
                worksheet.Cells.AutoFitColumns();

                // RTL دعم (للنص العربي)
                worksheet.View.RightToLeft = true;

                // تحويل الحزمة إلى مصفوفة بايت
                var content = package.GetAsByteArray();

                // إعداد اسم الملف
                string fileName = $"سجل_المعاملات_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                // إرجاع الملف
                return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }
        catch (Exception ex)
        {
            return BadRequest("Error: " + ex.Message);
        }
    }

    // Add this class to match the incoming JSON structure
    public class TransactionRequest
    {
        public string itemCode { get; set; }
        public string fromDate { get; set; }  // تغيير إلى string
        public string toDate { get; set; }    // تغيير إلى string
        public int? marketCode { get; set; }
    }

    public class AgreementRequest
    {
        public int AgrmntNo { get; set; }
        public long CompNo { get; set; }
    }

    [HttpPost("GetDataByAgrmntNo")]
    public JsonResult GetDataByAgrmntNo([FromBody] AgreementRequest request)
    {
        try
        {
            Console.WriteLine($"Received AgrmntNo: {request.AgrmntNo}, CompNo: {request.CompNo}");

            var items = _context.CommdivViews
                .Where(m => m.AgrmntNo == request.AgrmntNo.ToString() &&
                            (m.AgrmntCompCode == request.CompNo || request.CompNo == 0))
                .Select(o => new
                {
                    o.FullName,
                    o.ItemCode,
                    o.ItemSalesPrice,
                    o.Barcode,
                    o.AgrmntNo,
                    o.AgrmntCompCode,
                    o.CompName,
                    o.BrandName,
                    o.VolumeCapicity,
                    o.VolumeUnit,
                    o.Country,
                    o.COST_PRICE
                })
                .ToList();

            return Json(items.Count > 0 ? items : null);
        }
        catch (Exception ex)
        {
            return Json(new { error = ex.InnerException?.ToString() ?? ex.Message });
        }
    }

    [HttpGet("SearchItems")]
    public async Task<IActionResult> SearchItems(string searchTerm, string selectedGroup, string searchType = "auto")
    {
        var viewModel = new ItemViewModel();

        // تحميل المجموعات فقط عند الحاجة
        if (string.IsNullOrWhiteSpace(searchTerm) && string.IsNullOrWhiteSpace(selectedGroup))
        {
            viewModel.Groups = await GetGroupsAsync();
            return View("GetItemData", viewModel);
        }

        try
        {
            // البحث بالمجموعة
            if (!string.IsNullOrWhiteSpace(selectedGroup) && string.IsNullOrWhiteSpace(searchTerm))
            {
                viewModel.Groups = await GetGroupsAsync();
                return await SearchByGroup(selectedGroup, viewModel);
            }

            // البحث بالاتفاقية (10 أرقام)
            if (!string.IsNullOrWhiteSpace(searchTerm) && searchTerm.Length == 10 && long.TryParse(searchTerm, out long agreementNo))
            {
                return await SearchByAgreementOptimized(agreementNo.ToString(), viewModel);
            }

            // البحث العادي (كود أو باركود)
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                return await SearchByCodeOrBarcodeOptimized(searchTerm, viewModel, searchType);
            }

            viewModel.Groups = await GetGroupsAsync();
            return View("GetItemData", viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching for items");
            viewModel.Message = "حدث خطأ أثناء البحث";
            viewModel.Groups = await GetGroupsAsync();
            return View("GetItemData", viewModel);
        }
    }


    private async Task<IActionResult> SearchByAgreementOptimized(string agreementNo, ItemViewModel viewModel)
    {
        // استعلام واحد فقط
        var agreementData = await _context.CommdivViews
            .Where(m => m.AgrmntNo == agreementNo)
            .ToListAsync(); // جلب كل شيء مرة واحدة

        if (!agreementData.Any())
        {
            viewModel.Groups = await GetGroupsAsync();
            viewModel.Message = "لا توجد بيانات لهذه الاتفاقية";
            return View("GetItemData", viewModel);
        }

        var firstItem = agreementData.First();
        bool canViewCost = User.IsInRole("view_cost_price") || User.IsInRole("view_cost_price ");
        var items = agreementData.Select(i => new AgreementItemViewModel
        {
            ItemCode = i.ItemCode,
            Barcode = i.Barcode,
            FullName = i.FullName,
            SalesPrice = i.ItemSalesPrice ?? 0,
            CostPrice = canViewCost ? (i.COST_PRICE ?? 0) : 0,
            Country = i.Country,
            VolumeUnit = i.VolumeUnit,
            VolumeCapacity = i.VolumeCapicity,
            BrandName = i.BrandName
        }).ToList();

        // جلب التواريخ بالتوازي
        var itemCodes = items.Select(i => i.ItemCode).Distinct().ToList();

        var lastTransactionTask = FetchLastTransactionDatesBatch(itemCodes);
        var lastSaleDatesTask = FetchLastSaleDatesBatch(itemCodes);

        await Task.WhenAll(lastTransactionTask, lastSaleDatesTask);

        var lastTransactionDates = await lastTransactionTask;
        var lastSaleDates = await lastSaleDatesTask;

        foreach (var item in items)
        {
            if (lastTransactionDates.TryGetValue(item.ItemCode, out DateTime lastTransactionDate))
            {
                item.LastTransactionDate = lastTransactionDate;
            }

            if (lastSaleDates.TryGetValue(item.ItemCode, out DateTime lastSaleDate))
            {
                item.LastSaleDate = lastSaleDate;
            }
        }

        var agreementViewModel = new AgreementViewModel
        {
            AgreementNo = firstItem.AgrmntNo,
            CompanyCode = firstItem.AgrmntCompCode,
            CompanyName = firstItem.CompName,
            StartDate = firstItem.AgrmntStartDate,
            EndDate = firstItem.AgrmntEndDate,
            Items = items
        };

        return View("AgreementDetails", agreementViewModel);
    }

    private async Task<IActionResult> SearchByCodeOrBarcodeOptimized(string searchTerm, ItemViewModel viewModel, string searchType = "auto")
    {
        using (var connection = new OracleConnection(_connectionString))
        {
            await connection.OpenAsync();

            // تحديد شرط البحث بناءً على نوع البحث
            string whereClause;
            string orderByClause = ""; // لترتيب النتائج بحيث يظهر تطابق رقم المادة أولاً

            switch (searchType?.ToLower())
            {
                case "itemcode":
                    whereClause = "WHERE A.ITEM_CODE = :searchTerm";
                    break;
                case "barcode":
                    whereClause = "WHERE B.ITEM_BARCODE = :searchTerm";
                    break;
                default: // auto
                    // التعديل هنا: البحث عن تطابق في الكود أو الباركود
                    // مع إعطاء الأولوية لتطابق الكود في الترتيب
                    whereClause = "WHERE A.ITEM_CODE = :searchTerm OR B.ITEM_BARCODE = :searchTerm";
                    
                    // ترتيب النتائج: 
                    // 1. تطابق كود المادة (الأولوية القصوى)
                    // 2. نوع السعر (1 = عادي يظهر قبل 8 = عقبة)
                    // 3. الاسم
                    orderByClause = "ORDER BY CASE WHEN A.ITEM_CODE = :searchTerm THEN 1 ELSE 2 END, B.ITEM_PRICE_TYPE, A.SHORT_NAME";
                    break;
            }

            var itemCommand = new OracleCommand($@"
        SELECT 
            A.ITEM_CODE, 
            A.SHORT_NAME, 
            B.ITEM_PRICE_TYPE, 
            B.ITEM_BARCODE, 
            B.ITEM_SALE_PRICE
        FROM ITEMS A 
        JOIN ITEM_PRICE B ON A.ITEM_CODE = B.ITEM_CODE 
        {whereClause}
        {orderByClause}", connection);

            itemCommand.Parameters.Add(new OracleParameter("searchTerm", searchTerm));

            using (var reader = await itemCommand.ExecuteReaderAsync())
            {
                bool foundItem = false;

                while (await reader.ReadAsync())
                {
                    // في حال وجود أكثر من نتيجة (بسبب اختلاف الباركود لنفس المادة)، نأخذ أول نتيجة فقط 
                    // لأن الترتيب يضمن لنا الأفضلية (كود المادة أولاً)
                    if (!foundItem)
                    {
                        viewModel.ItemNo = reader["ITEM_CODE"].ToString();
                        viewModel.ItemCode = reader["ITEM_BARCODE"].ToString();
                        viewModel.ItemName = reader["SHORT_NAME"].ToString();
                        foundItem = true;
                    }

                    decimal itemPriceType = Convert.ToDecimal(reader["ITEM_PRICE_TYPE"]);
                    decimal itemSalePrice = Convert.ToDecimal(reader["ITEM_SALE_PRICE"]);

                    if (itemPriceType != 8)
                    {
                        viewModel.ItemPrice = itemSalePrice;
                    }
                    else if (itemPriceType == 8)
                    {
                        viewModel.AqabaPrice = itemSalePrice;
                    }
                }

                if (foundItem)
                {
                    // ✅ تحميل البيانات الأساسية فقط - أسرع بكثير
                    // ✅ استخدام رقم المادة المحلول (viewModel.ItemNo) بدلاً من searchTerm
                    // لتجنب التداخل مع باركود مادة أخرى عند البحث بالكود
                    await Task.WhenAll(
                        FetchCostPriceAndItemAge(viewModel),
                        FetchOffersData(viewModel.ItemNo, viewModel),
                        FetchAgreementsData(viewModel.ItemNo, viewModel),
                        GetGroupsAndAssign(viewModel)
                    );

                    // ✅ باقي البيانات ستُحمّل عبر AJAX
                    return View("GetItemData", viewModel);
                }
            }

            var searchResults = await SearchByNameOptimized(searchTerm);
            return View("SearchResults", searchResults);
        }
    }

    // دالة مساعدة لتحميل Groups
    private async Task GetGroupsAndAssign(ItemViewModel viewModel)
    {
        viewModel.Groups = await GetGroupsAsync();
    }

    // ✅ API لجلب أسعار Orion و Aqaba
    [HttpGet("GetItemPricesAsync")]
    public async Task<IActionResult> GetItemPricesAsync(string itemCode)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return Json(new { success = false, message = "رقم المادة مطلوب" });
        }

        try
        {
            var orionPrice = await FetchOrionPrice(itemCode);
            var aqabaBranchPrice = await FetchAqabaBranchPrice(itemCode);

            return Json(new
            {
                success = true,
                orionPrice = orionPrice.ToString("N2"),
                aqabaBranchPrice = aqabaBranchPrice.ToString("N2")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching prices for {ItemCode}", itemCode);
            return Json(new { success = false, message = "حدث خطأ" });
        }
    }

    // ✅ API لجلب بيانات المخازن
    [HttpGet("GetStoreDataAsync")]
    public async Task<IActionResult> GetStoreDataAsync(string itemCode)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return Json(new { success = false, message = "رقم المادة مطلوب" });
        }

        try
        {
            var viewModel = new ItemViewModel();
            await FetchStoreData(itemCode, viewModel);

            return Json(new
            {
                success = true,
                data = viewModel.StoreData
                    .GroupBy(s => s.store)
                    .Select(g => new
                    {
                        linkNo = string.Join(", ", g.Select(s => s.MssLinkno).Where(l => !string.IsNullOrEmpty(l)).Distinct()),
                        quantity = g.Sum(s => s.MssCqty).ToString("N2"),
                        store = g.Key.ToString("0.##"),
                        status = g.Any(s => s.MSS_STOP == "موقوفة") ? "موقوفة" : "غير موقوفة",
                        details = string.Join("\r\n", g.Select(s => $"الرابط {s.MssLinkno}: {s.MssCqty:N2}")) // تفاصيل للـ Tooltip
                    })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching store data for {ItemCode}", itemCode);
            return Json(new { success = false, message = "حدث خطأ" });
        }
    }

    // ✅ API لجلب بيانات MOH
    [HttpGet("GetMohDataAsync")]
    public async Task<IActionResult> GetMohDataAsync(string itemCode, string agreementNo)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return Json(new { success = false, message = "رقم المادة مطلوب" });
        }

        try
        {
            var viewModel = new ItemViewModel();

            // إضافة الاتفاقية مؤقتاً للدالة
            if (!string.IsNullOrEmpty(agreementNo))
            {
                viewModel.ItemAgreements.Add(new ItemAgreement
                {
                    AggAgrmntNo = int.Parse(agreementNo)
                });
            }

            await FetchMohData(itemCode, viewModel);

            return Json(new
            {
                success = true,
                data = viewModel.MohData.Select(m => new
                {
                    linkNo = m.JLinlkno,
                    nnn = m.JNnn,
                    status = m.InspectionStatus
                })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching MOH data for {ItemCode}", itemCode);
            return Json(new { success = false, message = "حدث خطأ" });
        }
    }

    // ✅ API لجلب تواريخ آخر صرف ومبيع
    [HttpGet("GetLastDatesAsync")]
    public async Task<IActionResult> GetLastDatesAsync(string itemCode)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return Json(new { success = false, message = "رقم المادة مطلوب" });
        }

        try
        {
            var viewModel = new ItemViewModel { ItemNo = itemCode };

            await Task.WhenAll(
                FetchLastTransactionDateSingle(viewModel),
                FetchLastSaleDateSingle(viewModel)
            );

            return Json(new
            {
                success = true,
                lastTransactionDate = viewModel.LastTransactionDate?.ToString("dd/MM/yyyy") ?? "لا يوجد",
                lastSaleDate = viewModel.LastSaleDate?.ToString("dd/MM/yyyy") ?? "لا يوجد"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching last dates for {ItemCode}", itemCode);
            return Json(new { success = false, message = "حدث خطأ" });
        }
    }

    // ✅ API للتحقق من وجود صورة
    [HttpGet("CheckItemImageAsync")]
    public async Task<IActionResult> CheckItemImageAsync(string itemCode)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return Json(new { success = false });
        }

        try
        {
            var hasImage = await CheckItemImageExists(itemCode);
            return Json(new { success = true, hasImage = hasImage });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking image for {ItemCode}", itemCode);
            return Json(new { success = false });
        }
    }// ✅ إضافة هاتين الدالتين المساعدتين
    private async Task FetchOrionPriceAsync(string itemCode, ItemViewModel viewModel)
    {
        viewModel.OrionPrice = await FetchOrionPrice(itemCode);
    }

    private async Task FetchAqabaBranchPriceAsync(string itemCode, ItemViewModel viewModel)
    {
        viewModel.AqabaBranchPrice = await FetchAqabaBranchPrice(itemCode);
    }





    private async Task FetchCostPriceAndItemAge(ItemViewModel viewModel)
    {
        var costData = await _context.CommdivViews
            .Where(i => i.ItemCode == viewModel.ItemNo)
            .OrderByDescending(i => i.AgrmntEndDate)
            .Select(i => i.COST_PRICE)
            .FirstOrDefaultAsync();

        bool canViewCost = User.IsInRole("view_cost_price") || User.IsInRole("view_cost_price ");
        viewModel.CostPrice = canViewCost ? (costData ?? 0) : 0;

        // جلب عمر المادة
        using (var connection = new OracleConnection(_connectionString))
        {
            await connection.OpenAsync();

            var command = new OracleCommand(@"
                SELECT START_DATE, END_DATE
                FROM (
                    SELECT C.START_DATE, C.END_DATE
                    FROM COMMDIV.STORE_CHECK_ITEMS_DTL D
                    JOIN COMMDIV.STORE_CHECK_ITEMS_CHECK_DTL C ON D.SEQ = C.SEQ_DTL
                    WHERE D.ITEMNO = :itemNo
                    ORDER BY C.END_DATE DESC
                )
                WHERE ROWNUM = 1", connection);

            command.Parameters.Add(new OracleParameter("itemNo", viewModel.ItemNo));

            using (var reader = await command.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    var startDate = reader["START_DATE"] as DateTime?;
                    var endDate = reader["END_DATE"] as DateTime?;

                    if (startDate.HasValue && endDate.HasValue)
                    {
                        viewModel.ItemAge = CalculateItemAge(startDate.Value, endDate.Value);
                    }
                    else
                    {
                        viewModel.ItemAge = "—";
                    }
                }
                else
                {
                    viewModel.ItemAge = "—";
                }
            }
        }
    }




    // دالة لجلب آخر تاريخ صرف لمادة واحدة
    private async Task FetchLastTransactionDateSingle(ItemViewModel viewModel)
    {
        var dates = await FetchLastTransactionDatesBatch(new List<string> { viewModel.ItemNo });
        if (dates.TryGetValue(viewModel.ItemNo, out DateTime lastDate))
        {
            viewModel.LastTransactionDate = lastDate;
        }
    }

    private async Task FetchLastSaleDateSingle(ItemViewModel viewModel)
    {
        var dates = await FetchLastSaleDatesBatch(new List<string> { viewModel.ItemNo });
        if (dates.TryGetValue(viewModel.ItemNo, out DateTime lastDate))
        {
            viewModel.LastSaleDate = lastDate;
        }
    }
    private async Task<Dictionary<string, DateTime>> FetchLastTransactionDatesBatch(List<string> itemCodes)
    {
        var result = new Dictionary<string, DateTime>();

        if (!itemCodes.Any()) return result;

        using (var connection = new OracleConnection(_connectionString))
        {
            await connection.OpenAsync();

            // تقسيم الأكواد إلى دفعات صغيرة لتجنّب تجاوز حد bind لـ Varchar2 (4000 بايت)
            // وحد قائمة IN (1000) في Oracle عند الاتفاقيات الكبيرة ذات المواد الكثيرة.
            const int BATCH_SIZE = 400;
            var batches = itemCodes
                .Select((code, index) => new { code, index })
                .GroupBy(x => x.index / BATCH_SIZE)
                .Select(g => g.Select(x => x.code).ToList());

            foreach (var batch in batches)
            {
                // استخدام الـ Stored Procedure الموجود — دفعة واحدة لكل استدعاء
                var itemCodesParam = string.Join(",", batch);

                using (var command = new OracleCommand("GetLastTransactionDates", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.Add(new OracleParameter("p_item_codes", OracleDbType.Varchar2)).Value = itemCodesParam;

                    var refCursor = new OracleParameter
                    {
                        ParameterName = "p_cursor",
                        OracleDbType = OracleDbType.RefCursor,
                        Direction = ParameterDirection.Output
                    };
                    command.Parameters.Add(refCursor);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var itemCode = reader["HIS_STNO"].ToString();
                            if (reader["LAST_TRANSACTION_DATE"] != DBNull.Value)
                            {
                                result[itemCode] = Convert.ToDateTime(reader["LAST_TRANSACTION_DATE"]);
                            }
                        }
                    }
                }
            }
        }

        return result;
    }







    private async Task<Dictionary<string, DateTime>> FetchLastSaleDatesBatch(List<string> itemCodes)
    {
        var result = new Dictionary<string, DateTime>();

        if (!itemCodes.Any()) return result;

        using (var connection = new OracleConnection(_connectionString))
        {
            await connection.OpenAsync();

            // تقسيم إلى مجموعات من 1000 لتجنب مشاكل Oracle IN clause
            var batches = itemCodes
                .Select((code, index) => new { code, index })
                .GroupBy(x => x.index / 1000)
                .Select(g => g.Select(x => x.code).ToList());

            foreach (var batch in batches)
            {
                // استخدام loop للتنفيذ الأمن
                foreach (var itemCode in batch)
                {
                    try
                    {
                        using (var command = new OracleCommand("GET_LAST_SALE_DATE", connection))
                        {
                            command.CommandType = CommandType.StoredProcedure;
                            command.Parameters.Add("P_ITEM_NO", OracleDbType.Varchar2, ParameterDirection.Input).Value = itemCode;
                            command.Parameters.Add("P_LAST_SALE_DATE", OracleDbType.Date, ParameterDirection.Output);

                            await command.ExecuteNonQueryAsync();

                            var output = command.Parameters["P_LAST_SALE_DATE"].Value;

                            if (output != null && output != DBNull.Value)
                            {
                                if (output is OracleDate oracleDate && !oracleDate.IsNull)
                                {
                                    result[itemCode] = oracleDate.Value;
                                }
                                else if (output is DateTime dateTime)
                                {
                                    result[itemCode] = dateTime;
                                }
                            }
                        }
                    }
                    catch
                    {
                        // تجاهل الأخطاء للمواد الفردية
                    }
                }
            }
        }

        return result;
    }





    private async Task<List<AgreementItemViewModel>> SearchByNameOptimized(string searchTerm)
    {
        // جلب البيانات مرة واحدة
        var allItems = await _context.CommdivViews
            .Where(i => i.FullName.Contains(searchTerm))
            .ToListAsync();

        // معالجة في الذاكرة
        bool canViewCost = User.IsInRole("view_cost_price") || User.IsInRole("view_cost_price ");
        var searchResults = allItems
            .GroupBy(i => i.ItemCode)
            .Select(g => g.OrderByDescending(i => i.AgrmntNo).First())
            .Take(5000)
            .Select(i => new AgreementItemViewModel
            {
                ItemCode = i.ItemCode,
                FullName = i.FullName,
                SalesPrice = i.ItemSalesPrice ?? 0,
                Barcode = i.Barcode,
                CostPrice = canViewCost ? (i.COST_PRICE ?? 0) : 0,
                Country = i.Country,
                VolumeUnit = i.VolumeUnit,
                VolumeCapacity = i.VolumeCapicity,
                BrandName = i.BrandName,
                CompanyName = i.CompName,
                AgrmntNo = i.AgrmntNo,
                AgrmntStartDate = i.AgrmntStartDate?.Date,
                AgrmntEndDate = i.AgrmntEndDate?.Date
            })
            .ToList();

        // جلب التواريخ دفعة واحدة
        if (searchResults.Any())
        {
            var itemCodes = searchResults.Select(i => i.ItemCode).Distinct().ToList();
            var lastTransactionDates = await FetchLastTransactionDatesBatch(itemCodes);

            foreach (var item in searchResults)
            {
                if (lastTransactionDates.TryGetValue(item.ItemCode, out DateTime lastDate))
                {
                    item.LastTransactionDate = lastDate;
                }
            }
        }

        return searchResults;
    }



    private async Task<List<AgreementItemViewModel>> SearchItemsByGroupOptimized(string group1, string group2, string group3)
    {
        // الحصول على رموز المواد من المجموعة
        List<string> itemCodes;

        using (var connection = new OracleConnection(_connectionString))
        {
            await connection.OpenAsync();

            var itemCodesCommand = new OracleCommand(@"
            SELECT DISTINCT ITEM_CODE
            FROM ITEMS 
            WHERE GROUP_1 = :group1 
                AND GROUP_2 = :group2 
                AND GROUP_3 = :group3", connection);

            itemCodesCommand.Parameters.Add(new OracleParameter("group1", group1));
            itemCodesCommand.Parameters.Add(new OracleParameter("group2", group2));
            itemCodesCommand.Parameters.Add(new OracleParameter("group3", group3));

            itemCodes = new List<string>();
            using (var reader = await itemCodesCommand.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    itemCodes.Add(reader["ITEM_CODE"].ToString());
                }
            }
        }

        if (!itemCodes.Any())
        {
            return new List<AgreementItemViewModel>();
        }

        // الحصول على البيانات من CommdivViews لكل المواد دفعة واحدة
        var searchResults = new List<AgreementItemViewModel>();

        // تقسيم إلى مجموعات من 1000 لتجنب مشاكل IN clause
        var batches = itemCodes.Select((code, index) => new { code, index })
                               .GroupBy(x => x.index / 1000)
                               .Select(g => g.Select(x => x.code).ToList());

        foreach (var batch in batches)
        {
            // ✅ الحل: جلب البيانات أولاً ثم المعالجة في الذاكرة
            var batchData = await _context.CommdivViews
                .Where(i => batch.Contains(i.ItemCode))
                .ToListAsync(); // جلب البيانات من قاعدة البيانات

            // الآن يمكننا استخدام ?? و ?. لأننا في الذاكرة وليس Expression Tree
            bool canViewCost = User.IsInRole("view_cost_price") || User.IsInRole("view_cost_price ");
            var groupedData = batchData
                .GroupBy(i => i.ItemCode)
                .Select(g => g.OrderByDescending(i => i.AgrmntNo).FirstOrDefault());

            foreach (var item in groupedData)
            {
                if (item != null)
                {
                    searchResults.Add(new AgreementItemViewModel
                    {
                        ItemCode = item.ItemCode,
                        FullName = item.FullName,
                        SalesPrice = item.ItemSalesPrice ?? 0,
                        Barcode = item.Barcode,
                        CostPrice = canViewCost ? (item.COST_PRICE ?? 0) : 0,
                        Country = item.Country,
                        VolumeUnit = item.VolumeUnit,
                        VolumeCapacity = item.VolumeCapicity,
                        BrandName = item.BrandName,
                        CompanyName = item.CompName,
                        AgrmntNo = item.AgrmntNo,
                        AgrmntStartDate = item.AgrmntStartDate?.Date,
                        AgrmntEndDate = item.AgrmntEndDate?.Date
                    });
                }
            }
        }

        // جلب التواريخ بالتوازي - ✅ مصححة
        if (searchResults.Any())
        {
            var codes = searchResults.Select(i => i.ItemCode).Distinct().ToList();

            var lastTransactionTask = FetchLastTransactionDatesBatch(codes); // ✅ صحيح
            var lastSaleDatesTask = FetchLastSaleDatesBatch(codes); // ✅ صحيح

            await Task.WhenAll(lastTransactionTask, lastSaleDatesTask);

            var lastTransactionDates = await lastTransactionTask;
            var lastSaleDates = await lastSaleDatesTask;

            foreach (var item in searchResults)
            {
                if (lastTransactionDates.TryGetValue(item.ItemCode, out DateTime lastDate))
                {
                    item.LastTransactionDate = lastDate;
                }

                if (lastSaleDates.TryGetValue(item.ItemCode, out DateTime lastSaleDate))
                {
                    item.LastSaleDate = lastSaleDate;
                }
            }
        }

        return searchResults.Take(5000).ToList();
    }
    private string CalculateItemAge(DateTime start, DateTime end)
    {
        int years = end.Year - start.Year;
        int months = end.Month - start.Month;
        int days = end.Day - start.Day;

        if (days < 0)
        {
            months--;
            DateTime previousMonth = end.AddMonths(-1);
            days += DateTime.DaysInMonth(previousMonth.Year, previousMonth.Month);
        }

        if (months < 0)
        {
            years--;
            months += 12;
        }

        List<string> parts = new List<string>();

        if (years > 0)
            parts.Add($"{years} سنة");

        if (months > 0)
            parts.Add($"{months} شهر");

        if (days > 0)
            parts.Add($"{days} يوم");

        return parts.Count > 0 ? string.Join(" و ", parts) : "0 يوم";
    }
    private async Task<decimal> FetchOrionPrice(string itemCode)
    {
        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new OracleCommand())
                {
                    command.Connection = connection;
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandText = "COMMDIV.GET_ORION_ITEM_PRICE";

                    command.Parameters.Add("p_item_code", OracleDbType.Varchar2).Value = itemCode;
                    command.Parameters.Add("p_price", OracleDbType.Decimal).Direction = ParameterDirection.Output;

                    await command.ExecuteNonQueryAsync();

                    var priceParam = command.Parameters["p_price"];

                    if (priceParam.Value == null || priceParam.Value == DBNull.Value)
                        return 0;

                    var value = priceParam.Value;

                    if (value is OracleDecimal oracleDecimal)
                    {
                        if (oracleDecimal.IsNull)
                            return 0;

                        return oracleDecimal.Value;
                    }
                    else if (value is decimal decimalValue)
                    {
                        return decimalValue;
                    }
                    else if (value is double doubleValue)
                    {
                        return (decimal)doubleValue;
                    }
                    else if (decimal.TryParse(value.ToString(), out decimal parsedValue))
                    {
                        return parsedValue;
                    }

                    return 0;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching Orion price for item {ItemCode}", itemCode);
            return 0;
        }
    }


    // أضف هذه الـ Methods في ItemsController الخاص بك

    [HttpGet("GetItemPriceHistory")]
    public async Task<IActionResult> GetItemPriceHistory(string itemCode)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return Json(new { success = false, message = "رقم المادة مطلوب" });
        }

        try
        {
            var priceHistory = new List<ItemPriceHistoryViewModel>();

            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new OracleCommand("GET_ITEM_PRICE_HISTORY", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    // إضافة المعاملات
                    command.Parameters.Add("P_ITEM_CODE", OracleDbType.Varchar2, ParameterDirection.Input).Value = itemCode;

                    var refCursor = new OracleParameter
                    {
                        ParameterName = "P_CURSOR",
                        OracleDbType = OracleDbType.RefCursor,
                        Direction = ParameterDirection.Output
                    };
                    command.Parameters.Add(refCursor);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            priceHistory.Add(new ItemPriceHistoryViewModel
                            {
                                ItemCode = reader["ITEM_CODE"].ToString(),
                                ItemPriceType = reader["ITEM_PRICE_TYPE"] != DBNull.Value
                                    ? Convert.ToDecimal(reader["ITEM_PRICE_TYPE"])
                                    : 0,
                                ItemSalePrice = reader["ITEM_SALE_PRICE"] != DBNull.Value
                                    ? Convert.ToDecimal(reader["ITEM_SALE_PRICE"])
                                    : 0,
                                VtrnDate = reader["VTRN_DATE"] != DBNull.Value
                                    ? Convert.ToDateTime(reader["VTRN_DATE"])
                                    : DateTime.MinValue
                            });
                        }
                    }
                }
            }

            return Json(new
            {
                success = true,
                data = priceHistory.Select(p => new
                {
                    itemCode = p.ItemCode,
                    priceType = p.ItemPriceType,
                    salePrice = p.ItemSalePrice.ToString("N2"),
                    date = p.VtrnDate.ToString("dd/MM/yyyy hh:mm:ss tt", new System.Globalization.CultureInfo("ar-JO"))
                })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching price history for item: {ItemCode}", itemCode);
            return Json(new { success = false, message = "حدث خطأ أثناء جلب سجل الأسعار" });
        }
    }

    private async Task<decimal> FetchAqabaBranchPrice(string itemCode)
    {
        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new OracleCommand())
                {
                    command.Connection = connection;
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandText = "COMMDIV.GET_AQABA_ITEM_PRICE";

                    command.Parameters.Add("p_item_code", OracleDbType.Varchar2).Value = itemCode;
                    command.Parameters.Add("p_price", OracleDbType.Decimal).Direction = ParameterDirection.Output;

                    await command.ExecuteNonQueryAsync();

                    var priceParam = command.Parameters["p_price"];

                    if (priceParam.Value == null || priceParam.Value == DBNull.Value)
                        return 0;

                    var value = priceParam.Value;

                    if (value is OracleDecimal oracleDecimal)
                    {
                        if (oracleDecimal.IsNull)
                            return 0;

                        return oracleDecimal.Value;
                    }
                    else if (value is decimal decimalValue)
                    {
                        return decimalValue;
                    }
                    else if (value is double doubleValue)
                    {
                        return (decimal)doubleValue;
                    }
                    else if (decimal.TryParse(value.ToString(), out decimal parsedValue))
                    {
                        return parsedValue;
                    }

                    return 0;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching Aqaba branch price for item {ItemCode}", itemCode);
            return 0;
        }
    }

    // إضافة هذا الكنترولر اكشن لجلب الأسعار بشكل غير متزامن

    [ResponseCache(Duration = 300, VaryByQueryKeys = new[] { "itemCode" })]
    [HttpGet("GetItemPrices")]
    public async Task<IActionResult> GetItemPrices(string itemCode)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return Json(new
            {
                success = false,
                message = "رقم المادة مطلوب"
            });
        }

        try
        {
            // ✅ استدعاء الدوال بدون تمرير connection
            var orionPrice = await FetchOrionPrice(itemCode);
            var aqabaBranchPrice = await FetchAqabaBranchPrice(itemCode);

            return Json(new
            {
                success = true,
                orionPrice = orionPrice,
                aqabaBranchPrice = aqabaBranchPrice
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching item prices for {ItemCode}. Error: {Error}", itemCode, ex.Message);

            // ✅ إرجاع استجابة JSON حتى في حالة الخطأ
            return Json(new
            {
                success = false,
                message = "حدث خطأ أثناء جلب الأسعار",
                error = ex.Message // يمكن إزالة هذا في الـ Production
            });
        }
    }
    [HttpGet("GetItemImage/{itemCode}")]
    public async Task<IActionResult> GetItemImage(string itemCode)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return NotFound();
        }

        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                var command = new OracleCommand(@"
                SELECT IMAGE_FILE 
                FROM COMMDIV.ITEM_IMAGES 
                WHERE ITEM_CODE = :itemCode 
                AND ROWNUM = 1", connection);

                command.Parameters.Add(new OracleParameter("itemCode", itemCode));

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        if (reader["IMAGE_FILE"] != DBNull.Value)
                        {
                            byte[] imageData = (byte[])reader["IMAGE_FILE"];
                            return File(imageData, "image/jpeg");
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving image for item: {ItemCode}", itemCode);
        }

        // إرجاع صورة افتراضية في حالة عدم وجود صورة أو حدوث خطأ
        return NotFound();
    }

    private async Task<bool> CheckItemImageExists(string itemCode)
    {
        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                var command = new OracleCommand(@"
            SELECT COUNT(*) 
            FROM COMMDIV.ITEM_IMAGES 
            WHERE ITEM_CODE = :itemCode", connection);

                command.Parameters.Add(new OracleParameter("itemCode", itemCode));

                var count = await command.ExecuteScalarAsync();
                return Convert.ToInt32(count) > 0;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking image existence for item: {ItemCode}", itemCode);
            return false;
        }
    }


    // إضافة method جديد للبحث بالمجموعة
    private async Task<IActionResult> SearchByGroup(string selectedGroup, ItemViewModel viewModel)
    {
        try
        {
            // تحليل المجموعة المختارة للحصول على GROUP_1, GROUP_2, GROUP_3
            var groupParts = selectedGroup.Split(',');
            if (groupParts.Length != 3)
            {
                viewModel.Message = "خطأ في تحليل المجموعة المختارة";
                return View("GetItemData", viewModel);
            }

            var group1 = groupParts[0];
            var group2 = groupParts[1];
            var group3 = groupParts[2];

            // البحث في قاعدة البيانات باستخدام المجموعات مع البيانات الكاملة
            var searchResults = await SearchItemsByGroup(group1, group2, group3);

            if (searchResults.Any())
            {
                return View("SearchResults", searchResults);
            }
            else
            {
                viewModel.Message = "لا توجد مواد في المجموعة المختارة";
                return View("GetItemData", viewModel);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching by group");
            viewModel.Message = "حدث خطأ أثناء البحث في المجموعة";
            return View("GetItemData", viewModel);
        }
    }
    // إضافة method للبحث بالمجموعة
    private async Task<List<AgreementItemViewModel>> SearchItemsByGroup(string group1, string group2, string group3)
    {
        var searchResults = new List<AgreementItemViewModel>();

        // الحصول على رموز المواد
        List<string> itemCodes;
        using (var connection = new OracleConnection(_connectionString))
        {
            await connection.OpenAsync();

            var itemCodesCommand = new OracleCommand(@"
                SELECT DISTINCT ITEM_CODE
                FROM ITEMS 
                WHERE GROUP_1 = :group1 
                    AND GROUP_2 = :group2 
                    AND GROUP_3 = :group3", connection);

            itemCodesCommand.Parameters.Add(new OracleParameter("group1", group1));
            itemCodesCommand.Parameters.Add(new OracleParameter("group2", group2));
            itemCodesCommand.Parameters.Add(new OracleParameter("group3", group3));

            itemCodes = new List<string>();
            using (var reader = await itemCodesCommand.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    itemCodes.Add(reader["ITEM_CODE"].ToString());
                }
            }
        }

        if (!itemCodes.Any())
        {
            return searchResults;
        }

        // تقسيم إلى مجموعات من 1000
        var batches = itemCodes
            .Select((code, index) => new { code, index })
            .GroupBy(x => x.index / 1000)
            .Select(g => g.Select(x => x.code).ToList())
            .ToList();

        foreach (var batch in batches)
        {
            // جلب البيانات من DB
            var batchData = await _context.CommdivViews
                .Where(i => batch.Contains(i.ItemCode))
                .ToListAsync();

            // معالجة في الذاكرة
            var grouped = batchData
                .GroupBy(i => i.ItemCode)
                .Select(g => g.OrderByDescending(i => i.AgrmntNo).First());

            foreach (var item in grouped)
            {
                searchResults.Add(new AgreementItemViewModel
                {
                    ItemCode = item.ItemCode,
                    FullName = item.FullName,
                    SalesPrice = item.ItemSalesPrice ?? 0,
                    Barcode = item.Barcode,
                    CostPrice = item.COST_PRICE ?? 0,
                    Country = item.Country,
                    VolumeUnit = item.VolumeUnit,
                    VolumeCapacity = item.VolumeCapicity,
                    BrandName = item.BrandName,
                    CompanyName = item.CompName,
                    AgrmntNo = item.AgrmntNo,
                    AgrmntStartDate = item.AgrmntStartDate?.Date,
                    AgrmntEndDate = item.AgrmntEndDate?.Date
                });
            }
        }

        // جلب التواريخ دفعة واحدة بالتوازي
        if (searchResults.Any())
        {
            var codes = searchResults.Select(i => i.ItemCode).Distinct().ToList();

            var lastTransactionTask = FetchLastTransactionDatesBatch(codes);
            var lastSaleDatesTask = FetchLastSaleDatesBatch(codes);

            await Task.WhenAll(lastTransactionTask, lastSaleDatesTask);

            var lastTransactionDates = await lastTransactionTask;
            var lastSaleDates = await lastSaleDatesTask;

            foreach (var item in searchResults)
            {
                if (lastTransactionDates.TryGetValue(item.ItemCode, out DateTime lastDate))
                {
                    item.LastTransactionDate = lastDate;
                }

                if (lastSaleDates.TryGetValue(item.ItemCode, out DateTime lastSaleDate))
                {
                    item.LastSaleDate = lastSaleDate;
                }
            }
        }

        return searchResults.Take(5000).ToList();
    }


    // إضافة method للبحث بالاسم (منفصلة للتنظيم)
    private async Task<List<AgreementItemViewModel>> SearchByName(string searchTerm)
    {
        var searchResults = _context.CommdivViews
            .Where(i => i.FullName.Contains(searchTerm))
            .ToList() // جلب البيانات أولاً
            .GroupBy(i => i.ItemCode)
            .Select(g => g.OrderByDescending(i => i.AgrmntNo).First())
            .Select(i => new AgreementItemViewModel
            {
                ItemCode = i.ItemCode,
                FullName = i.FullName,
                SalesPrice = i.ItemSalesPrice ?? 0,
                Barcode = i.Barcode,
                CostPrice = i.COST_PRICE ?? 0,
                Country = i.Country,
                VolumeUnit = i.VolumeUnit,
                VolumeCapacity = i.VolumeCapicity,
                BrandName = i.BrandName,
                CompanyName = i.CompName,
                AgrmntNo = i.AgrmntNo,
                AgrmntStartDate = i.AgrmntStartDate?.Date,
                AgrmntEndDate = i.AgrmntEndDate?.Date
            })
            .Take(5000)
            .ToList();

        // إضافة تاريخ آخر صرف - استخدام FetchLastTransactionDatesBatch بدون connection
        if (searchResults.Any())
        {
            var itemCodes = searchResults.Select(i => i.ItemCode).Distinct().ToList();
            var lastTransactionDates = await FetchLastTransactionDatesBatch(itemCodes); // ✅ صحيح

            foreach (var item in searchResults)
            {
                if (lastTransactionDates.TryGetValue(item.ItemCode, out DateTime lastDate))
                {
                    item.LastTransactionDate = lastDate;
                }
            }
        }

        return searchResults;
    }

    private async Task FetchMohData(string itemCode, ItemViewModel viewModel)
    {
        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                // First get the agreement number from ItemAgreements if it exists
                var agreementNo = viewModel.ItemAgreements.FirstOrDefault()?.AggAgrmntNo.ToString();

                var mohCommand = new OracleCommand(@"
        SELECT DISTINCT J_LINLKNO, J_NNN 
        FROM JEHADJ.MOH 
        WHERE SYS_MINOR = :itemCode 
        AND J_LINLKNO = :agreementNo", connection);

                mohCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));
                mohCommand.Parameters.Add(new OracleParameter("agreementNo", agreementNo ?? ""));

                using (var reader = await mohCommand.ExecuteReaderAsync())
                {
                    var tempList = new List<MohDataViewModel>();
                    bool hasInspectionData = false;

                    while (await reader.ReadAsync())
                    {
                        hasInspectionData = true;
                        tempList.Add(new MohDataViewModel
                        {
                            JLinlkno = reader["J_LINLKNO"]?.ToString(),
                            JNnn = reader["J_NNN"]?.ToString(),
                            InspectionStatus = "تم المعاينة"
                        });
                    }

                    if (!hasInspectionData && !string.IsNullOrEmpty(agreementNo))
                    {
                        tempList.Add(new MohDataViewModel
                        {
                            JLinlkno = agreementNo,
                            JNnn = "",
                            InspectionStatus = "لم يتم المعاينة"
                        });
                    }

                    viewModel.MohData = tempList
                        .GroupBy(x => new { x.JLinlkno, x.JNnn })
                        .Select(g => g.First())
                        .ToList();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching MOH data for item: {ItemCode}", itemCode);
        }
    }
    private async Task FetchStoreData(string itemCode, ItemViewModel viewModel)
    {
        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                var storeCommand = new OracleCommand(@"
       SELECT 
    MSS_LINKNO,
    MSS_STORE,
    SUM(MSS_CQTY) AS MSS_CQTY,
    MSS_STOP
FROM ARMYINV.MASTER_STORE
WHERE MSS_STNO = :itemCode
GROUP BY MSS_LINKNO, MSS_STORE, MSS_STOP
ORDER BY MSS_CQTY DESC", connection);

                storeCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));

                using (var reader = await storeCommand.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        viewModel.StoreData.Add(new StoreViewModel
                        {
                            MssLinkno = reader["MSS_LINKNO"]?.ToString(),
                            MssCqty = reader["MSS_CQTY"] != DBNull.Value
                                ? Convert.ToInt32(reader["MSS_CQTY"])
                                : 0,
                            store = reader["MSS_STORE"] != DBNull.Value
                                ? Convert.ToInt32(reader["MSS_STORE"])
                                : 0,
                            MSS_STOP = reader["MSS_STOP"] != DBNull.Value
                                ? "موقوفة"
                                : "غير موقوفة"
                        });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching store data for item: {ItemCode}", itemCode);
        }
    }


    private async Task<Dictionary<string, DateTime>> FetchLastTransactionDates(OracleConnection connection, List<string> itemCodes)
    {
        var transactionDates = new Dictionary<string, DateTime>();

        if (itemCodes == null || itemCodes.Count == 0)
            return transactionDates;

        var itemCodesParam = string.Join(",", itemCodes);

        using (var command = new OracleCommand("GetLastTransactionDates", connection))
        {
            command.CommandType = CommandType.StoredProcedure;

            // إضافة معلمة الإدخال
            command.Parameters.Add(new OracleParameter("p_item_codes", OracleDbType.Varchar2)).Value = itemCodesParam;

            // إضافة معلمة الإخراج (REF CURSOR)
            var refCursor = new OracleParameter
            {
                ParameterName = "p_cursor",
                OracleDbType = OracleDbType.RefCursor,
                Direction = ParameterDirection.Output
            };
            command.Parameters.Add(refCursor);

            using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    var itemCode = reader["HIS_STNO"].ToString();
                    if (reader["LAST_TRANSACTION_DATE"] != DBNull.Value)
                    {
                        transactionDates[itemCode] = Convert.ToDateTime(reader["LAST_TRANSACTION_DATE"]);
                    }
                }
            }
        }

        return transactionDates;
    }
    private async Task FetchLastSaleDate(OracleConnection connection, string itemNo, ItemViewModel viewModel)
    {
        try
        {
            using (var command = new OracleCommand("GET_LAST_SALE_DATE", connection))
            {
                command.CommandType = CommandType.StoredProcedure;

                // إضافة المعاملات
                command.Parameters.Add("P_ITEM_NO", OracleDbType.Varchar2, ParameterDirection.Input).Value = itemNo;
                command.Parameters.Add("P_LAST_SALE_DATE", OracleDbType.Date, ParameterDirection.Output);

                await command.ExecuteNonQueryAsync();

                // استخراج النتيجة مع التعامل الصحيح مع OracleDate
                var result = command.Parameters["P_LAST_SALE_DATE"].Value;

                if (result != null && result != DBNull.Value)
                {
                    // التحقق من نوع البيانات والتحويل المناسب
                    if (result is Oracle.ManagedDataAccess.Types.OracleDate oracleDate)
                    {
                        // التحويل من OracleDate إلى DateTime
                        if (!oracleDate.IsNull)
                        {
                            viewModel.LastSaleDate = oracleDate.Value;
                        }
                        else
                        {
                            viewModel.LastSaleDate = null;
                        }
                    }
                    else if (result is DateTime dateTime)
                    {
                        viewModel.LastSaleDate = dateTime;
                    }
                    else
                    {
                        // محاولة تحويل مباشر كـ fallback
                        viewModel.LastSaleDate = DateTime.Parse(result.ToString());
                    }
                }
                else
                {
                    viewModel.LastSaleDate = null;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching last sale date for item: {ItemNo}", itemNo);
            viewModel.LastSaleDate = null; // تأكد من إعادة تعيين القيمة عند حدوث خطأ
        }
    }

    private async Task<List<GroupViewModel>> GetGroupsAsync()
    {
        var groups = new List<GroupViewModel>();

        using (var connection = new OracleConnection(_connectionString))
        {
            await connection.OpenAsync();

            using (var command = new OracleCommand("COMMDIV.GET_GROUPS", connection))
            {
                command.CommandType = CommandType.StoredProcedure;

                var parameter = new OracleParameter("p_cursor", OracleDbType.RefCursor);
                parameter.Direction = ParameterDirection.Output;
                command.Parameters.Add(parameter);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        groups.Add(new GroupViewModel
                        {
                            GroupDesc = reader[0].ToString(),
                            Group1 = reader[1].ToString(),
                            Group2 = reader[2].ToString(),
                            Group3 = reader[3].ToString()
                        });
                    }
                }
            }
        }

        return groups;
    }

    private async Task FetchOffersData(string itemCode, ItemViewModel viewModel)
    {
        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                var offerCommand = new OracleCommand(@"
SELECT 
    a.OFFER_NO, 
    b.ITEM_BARCODE, 
    a.OFFER_START_DATE, 
    a.OFFER_END_DATE, 
    b.ITEM_CODE, 
    b.ITEM_OFFER_PRICE, 
    b.ITEM_CURR_PRICE,
    a.PRINT_DATE
FROM COMMDIV.OFFERS a 
INNER JOIN COMMDIV.OFFER_ITEMS b 
ON a.OFFER_NO = b.OFFER_NO 
AND a.OFFER_YEAR = b.OFFER_YEAR  
WHERE a.OFFER_YEAR = TO_CHAR(SYSDATE, 'YYYY')
AND (b.ITEM_CODE = :itemCode OR b.ITEM_BARCODE = :itemCode)
AND TO_DATE(SYSDATE, 'dd/MM/yyyy') BETWEEN TO_DATE(a.OFFER_START_DATE, 'dd/MM/yyyy') 
AND TO_DATE(a.OFFER_END_DATE, 'dd/MM/yyyy')", connection);

                offerCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));

                using (var offerReader = await offerCommand.ExecuteReaderAsync())
                {
                    while (await offerReader.ReadAsync())
                    {
                        viewModel.ItemOffers.Add(new ItemOffer
                        {
                            OffSerial = Convert.ToInt32(offerReader["OFFER_NO"]),
                            OffItemNo = offerReader["ITEM_CODE"].ToString(),
                            OffItemBarcode = offerReader["ITEM_BARCODE"].ToString(),
                            OffItemOldPrice = Convert.ToDecimal(offerReader["ITEM_CURR_PRICE"]),
                            OffItemNewPrice = Convert.ToDecimal(offerReader["ITEM_OFFER_PRICE"]),
                            OffStDate = Convert.ToDateTime(offerReader["OFFER_START_DATE"]),
                            OffEnDate = Convert.ToDateTime(offerReader["OFFER_END_DATE"]),
                            OffIsActive = (DateTime.Now >= Convert.ToDateTime(offerReader["OFFER_START_DATE"]) &&
                                         DateTime.Now <= Convert.ToDateTime(offerReader["OFFER_END_DATE"])) ? "فعالة" : "غير فعالة",
                            OffPrintDate = offerReader["PRINT_DATE"] == DBNull.Value ? null : Convert.ToDateTime(offerReader["PRINT_DATE"])
                        });
                    }

                    // الترتيب حسب التاريخ (الأحدث أولاً)
                    viewModel.ItemOffers = viewModel.ItemOffers.OrderByDescending(o => o.OffStDate).ToList();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching offers");
            viewModel.Message = "حدث خطأ أثناء استرجاع بيانات العروض: " + ex.Message;
        }
    }

    private async Task FetchAgreementsData(string itemCode, ItemViewModel viewModel)
    {
        try
        {
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                var agreementCommand = new OracleCommand(@"
    SELECT AGRMNT_NO, AGRMNT_COMP_CODE, AGRMNT_START_DATE, AGRMNT_END_DATE, STATUS, 
           AMANAT_FLAG, AGR_SERVICES,
           (SELECT COMP_NAME FROM COMPANIES N WHERE N.COMP_CODE = AGRMNT_COMP_CODE) AS COMP_NAME 
    FROM COMMDIV.AGREEMENTS 
    WHERE AGRMNT_NO IN (
        SELECT MAX(AGRMNT_NO) 
        FROM AGREEMENT_ITEMS
        WHERE ITEM_CODE = :itemCode
)", connection);

                agreementCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));

                using (var agreementReader = await agreementCommand.ExecuteReaderAsync())
                {
                    while (await agreementReader.ReadAsync())
                    {
                        viewModel.ItemAgreements.Add(new ItemAgreement
                        {
                            AggAgrmntNo = (int)Convert.ToInt64(agreementReader["AGRMNT_NO"]),
                            AggStDate = Convert.ToDateTime(agreementReader["AGRMNT_START_DATE"]),
                            AggEnDate = Convert.ToDateTime(agreementReader["AGRMNT_END_DATE"]),
                            AggStatus = Convert.ToInt32(agreementReader["STATUS"]) == 1 ? "فعالة" : "غير فعالة",
                            CompanyName = agreementReader["COMP_NAME"].ToString(),
                            AggComCode = (int)Convert.ToInt64(agreementReader["AGRMNT_COMP_CODE"]),
                            AmanatStatus = agreementReader["AMANAT_FLAG"] != DBNull.Value && Convert.ToInt32(agreementReader["AMANAT_FLAG"]) == 1
                                ? "يصرف أمانات"
                                : "لا يصرف أمانات",
                            AgrServicesStatus = agreementReader["AGR_SERVICES"] != DBNull.Value && Convert.ToInt32(agreementReader["AGR_SERVICES"]) == 1
                                ? "يصرف 90000"
                                : "لا يصرف 90000"
                        });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching agreements");
            viewModel.Message = "حدث خطأ أثناء استرجاع بيانات الاتفاقيات: " + ex.Message;
        }
    }


    [HttpPost]
    [Route("ExportToExcel2")] // إضافة تعريف المسار هنا
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportToExcel2(string filterValue, string visibleItems)
    {

        try
        {
            // التحقق من صلاحية مشاهدة سعر التكلفة - إن لم تتوفر يُحذف العمود من ملف الإكسل بالكامل
            bool canViewCost = User.IsInRole("view_cost_price") || User.IsInRole("view_cost_price ");

            var query = _context.CommdivViews.AsNoTracking();

            // If there are filtered items, only export those
            if (!string.IsNullOrEmpty(visibleItems))
            {
                var itemCodes = visibleItems.Split(',');
                query = query.Where(i => itemCodes.Contains(i.ItemCode));
            }

            var searchResults = query
                .Select(i => new
                {
                    i.ItemCode,
                    i.FullName,
                    i.ItemSalesPrice,
                    i.Barcode,
                    i.COST_PRICE,
                    i.Country,
                    i.VolumeUnit,
                    i.VolumeCapicity,
                    i.BrandName,
                    i.CompName,
                    i.AgrmntNo,
                    i.AgrmntStartDate,
                    i.AgrmntEndDate
                })
                .AsEnumerable()
                .GroupBy(i => i.ItemCode)
                .Select(g => g.OrderByDescending(i => i.AgrmntNo).First())
                .Select(i => new AgreementItemViewModel
                {
                    ItemCode = i.ItemCode,
                    FullName = i.FullName,
                    SalesPrice = i.ItemSalesPrice ?? 0,
                    Barcode = i.Barcode,
                    CostPrice = i.COST_PRICE ?? 0,
                    Country = i.Country,
                    VolumeUnit = i.VolumeUnit,
                    VolumeCapacity = i.VolumeCapicity,
                    BrandName = i.BrandName,
                    CompanyName = i.CompName,
                    AgrmntNo = i.AgrmntNo,
                    AgrmntStartDate = i.AgrmntStartDate.HasValue ? i.AgrmntStartDate.Value.Date : (DateTime?)null,
                    AgrmntEndDate = i.AgrmntEndDate.HasValue ? i.AgrmntEndDate.Value.Date : (DateTime?)null
                })
                .Take(5000)
                .ToList();

            // إضافة تاريخ آخر صرف لكل مادة
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();
                // استخراج جميع الأكواد الموجودة في `searchResults`
                var itemCodes = searchResults.Select(i => i.ItemCode).Distinct().ToList();

                // جلب جميع تواريخ آخر صرف مرة واحدة
                var lastTransactionDates = await FetchLastTransactionDates(connection, itemCodes);

                // ربط كل مادة بتاريخها
                foreach (var item in searchResults)
                {
                    if (lastTransactionDates.TryGetValue(item.ItemCode, out DateTime lastDate))
                    {
                        item.LastTransactionDate = lastDate;
                    }
                }

            }

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("نتائج البحث");

                // بناء العناوين ديناميكياً: يُحذف عمود "سعر التكلفة" عند عدم توفر الصلاحية
                var headersList = new List<string>
                {
                    "رقم المادة",
                    "الباركود",
                    "اسم المادة",
                    "الاتفاقية",
                    "بداية الاتفاقية",
                    "نهاية الاتفاقية",
                    "البلد"
                };
                if (canViewCost)
                {
                    headersList.Add("سعر التكلفة");
                }
                headersList.Add("السعر");
                headersList.Add("الشركة");
                headersList.Add("تاريخ آخر صرف");
                string[] headers = headersList.ToArray();

                // كتابة العناوين
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[1, i + 1].Value = headers[i];
                }

                // تنسيق العناوين
                using (var range = worksheet.Cells[1, 1, 1, headers.Length])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
                    range.Style.Font.Color.SetColor(Color.Black);
                }

                // كتابة البيانات (أرقام الأعمدة ديناميكية حسب توفر عمود سعر التكلفة)
                int row = 2;
                int costCol = canViewCost ? 8 : 0;
                int salesCol = canViewCost ? 9 : 8;
                int companyCol = canViewCost ? 10 : 9;
                int lastTransCol = canViewCost ? 11 : 10;

                foreach (var item in searchResults)
                {
                    worksheet.Cells[row, 1].Value = item.ItemCode;
                    worksheet.Cells[row, 2].Value = item.Barcode;
                    worksheet.Cells[row, 3].Value = item.FullName;
                    worksheet.Cells[row, 4].Value = item.AgrmntNo;
                    worksheet.Cells[row, 5].Value = item.AgrmntStartDate;
                    worksheet.Cells[row, 6].Value = item.AgrmntEndDate;
                    worksheet.Cells[row, 7].Value = item.Country;
                    if (canViewCost)
                    {
                        worksheet.Cells[row, costCol].Value = item.CostPrice;
                    }
                    worksheet.Cells[row, salesCol].Value = item.SalesPrice;
                    worksheet.Cells[row, companyCol].Value = item.CompanyName;
                    worksheet.Cells[row, lastTransCol].Value = item.LastTransactionDate; // إضافة تاريخ آخر صرف
                    row++;
                }

                // تنسيق التواريخ
                worksheet.Cells[2, 5, row - 1, 6].Style.Numberformat.Format = "yyyy-mm-dd";
                worksheet.Cells[2, lastTransCol, row - 1, lastTransCol].Style.Numberformat.Format = "yyyy-mm-dd"; // تنسيق تاريخ آخر صرف

                // تنسيق الأرقام (سعر التكلفة إن وُجد + السعر)
                if (canViewCost)
                {
                    worksheet.Cells[2, costCol, row - 1, salesCol].Style.Numberformat.Format = "#,##0.00";
                }
                else
                {
                    worksheet.Cells[2, salesCol, row - 1, salesCol].Style.Numberformat.Format = "#,##0.00";
                }

                // تعديل عرض الأعمدة تلقائياً
                worksheet.Cells.AutoFitColumns();

                // Right-to-left layout for Arabic
                worksheet.View.RightToLeft = true;

                var fileBytes = package.GetAsByteArray();
                string fileName = $"نتائج_البحث_{DateTime.Now:yyyy-MM-dd}.xlsx";
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting to Excel");
            return BadRequest("حدث خطأ أثناء تصدير البيانات");
        }
    }
    [HttpGet("ExportToExcel")]
    public IActionResult ExportToExcel(string agreementNo)
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial; // إضافة الترخيص
        try
        {
            // التحقق من صلاحية مشاهدة سعر التكلفة - إن لم تتوفر يُحذف العمود من ملف الإكسل بالكامل
            bool canViewCost = User.IsInRole("view_cost_price") || User.IsInRole("view_cost_price ");

            // جلب البيانات المرتبطة فقط برقم الاتفاقية
            var items = _context.CommdivViews
                .Where(i => i.AgrmntNo == agreementNo)
                .Select(i => new
                {
                    ItemCode = i.ItemCode,
                    Barcode = i.Barcode,
                    FullName = i.FullName,
                    SalesPrice = i.ItemSalesPrice ?? 0,
                    CostPrice = i.COST_PRICE ?? 0,
                    Country = i.Country,
                    VolumeUnit = i.VolumeUnit,
                    VolumeCapacity = i.VolumeCapicity,
                    BrandName = i.BrandName
                })
                .ToList();

            if (!items.Any())
            {
                return BadRequest("لا توجد بيانات مرتبطة برقم الاتفاقية المحدد.");
            }

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Items");

                if (canViewCost)
                {
                    // إضافة أسماء الأعمدة (مع سعر التكلفة)
                    worksheet.Cells["A1"].Value = "رمز المادة";
                    worksheet.Cells["B1"].Value = "الباركود";
                    worksheet.Cells["C1"].Value = "اسم المادة";
                    worksheet.Cells["D1"].Value = "سعر البيع";
                    worksheet.Cells["E1"].Value = "سعر التكلفة";
                    worksheet.Cells["F1"].Value = "البلد";
                    worksheet.Cells["G1"].Value = "الماركة";
                    worksheet.Cells["H1"].Value = "الحجم";
                    worksheet.Cells["I1"].Value = "وحدة القياس";

                    // تنسيق الأعمدة
                    using (var range = worksheet.Cells["A1:I1"])
                    {
                        range.Style.Font.Bold = true;
                        range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                    }

                    worksheet.Cells["A2"].LoadFromCollection(items, false);
                }
                else
                {
                    // بدون صلاحية: لا يُدرج عمود سعر التكلفة إطلاقاً
                    worksheet.Cells["A1"].Value = "رمز المادة";
                    worksheet.Cells["B1"].Value = "الباركود";
                    worksheet.Cells["C1"].Value = "اسم المادة";
                    worksheet.Cells["D1"].Value = "سعر البيع";
                    worksheet.Cells["E1"].Value = "البلد";
                    worksheet.Cells["F1"].Value = "الماركة";
                    worksheet.Cells["G1"].Value = "الحجم";
                    worksheet.Cells["H1"].Value = "وحدة القياس";

                    // تنسيق الأعمدة
                    using (var range = worksheet.Cells["A1:H1"])
                    {
                        range.Style.Font.Bold = true;
                        range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                    }

                    var itemsNoCost = items.Select(i => new
                    {
                        i.ItemCode,
                        i.Barcode,
                        i.FullName,
                        i.SalesPrice,
                        i.Country,
                        i.BrandName,
                        i.VolumeCapacity,
                        i.VolumeUnit
                    }).ToList();

                    worksheet.Cells["A2"].LoadFromCollection(itemsNoCost, false);
                }

                // حفظ الملف في الذاكرة
                var stream = new MemoryStream();
                package.SaveAs(stream);

                stream.Position = 0;
                var fileName = $"Items_{agreementNo}.xlsx";
                var contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                return File(stream, contentType, fileName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting data to Excel");
            return BadRequest("حدث خطأ أثناء التصدير");
        }
    }


}

/*
==================================================================================
STORED PROCEDURES DEFINITIONS (For Reference)
==================================================================================

-- 1. GetCouponInfo
CREATE OR REPLACE PROCEDURE MCECARD.GetCouponInfo (
    P_BARCODE IN VARCHAR2,
    P_CURSOR OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN P_CURSOR FOR
        SELECT 
            A.CH_BARCODE AS "باركود الكوبون",
            MCECARD.GetComDesc(A.CH_COMPANY) AS "الشركة",
            A.CH_BATCH_NO AS "رقم الدفعة",
            A.CH_SERIAL AS "الرقم التسلسلي",
            TO_NUMBER(A.CH_AMOUNT) AS "قيمة الكوبون الأصلية",
            DECODE(B.AC_ISACTIVE, 1, 'فعّال', 'غير فعّال') AS "حالة الكوبون",
            DECODE(B.AC_CHKINMARKET, 1, 'غير مباع', 'مباع') AS "حالة البيع",
            DECODE(B.AC_CHKINMARKET, 1, '', MARKETSDATA.GetMarketDesc(C.BRANCHNO)) AS "السوق",
            TO_CHAR(C.CURDATETIME, 'DD/MM/YYYY') AS "التاريخ",
            C.RECEIPTNO AS "رقم الفاتورة",
            C.POSNO AS "رقم النقطة",
            NVL(C.PAYVALUECHECK, 0) AS "المبلغ المستخدم من الكوبون",
            TO_NUMBER(B.AC_BALANCE) AS "الرصيد المتبقي",
            CASE 
                WHEN C.PAYVALUECHECKNUMBER IS NOT NULL THEN 'كوبون'
                ELSE 'كاش'
            END AS "نوع الدفع"
        FROM MCECARD.CHARITY_CARDS A
        LEFT JOIN MARKETSPOS.ARMYCOUPON_INFO B
            ON B.AC_ID = A.CH_BARCODE
        LEFT JOIN MARKETSPOS.ARMYCOUPON_POSRECEIPT C
            ON C.PAYVALUECHECKNUMBER = A.CH_BARCODE
        WHERE A.CH_BARCODE = P_BARCODE
        ORDER BY C.CURDATETIME ASC;
END;
/

-- 2. GetCouponInfoBySerial
CREATE OR REPLACE PROCEDURE MCECARD.GetCouponInfoBySerial (
    P_SERIAL IN VARCHAR2,
    P_BATCHNO IN VARCHAR2,
    P_COMPANY IN VARCHAR2,
    P_CURSOR OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN P_CURSOR FOR
        SELECT 
            A.CH_BARCODE AS "باركود الكوبون",
            MCECARD.GetComDesc(A.CH_COMPANY) AS "الشركة",
            A.CH_BATCH_NO AS "رقم الدفعة",
            A.CH_SERIAL AS "الرقم التسلسلي",
            TO_NUMBER(A.CH_AMOUNT) AS "قيمة الكوبون الأصلية",
            DECODE(B.AC_ISACTIVE, 1, 'فعّال', 'غير فعّال') AS "حالة الكوبون",
            DECODE(B.AC_CHKINMARKET, 1, 'غير مباع', 'مباع') AS "حالة البيع",
            DECODE(B.AC_CHKINMARKET, 1, '', MARKETSDATA.GetMarketDesc(C.BRANCHNO)) AS "السوق",
            TO_CHAR(C.CURDATETIME, 'DD/MM/YYYY') AS "التاريخ",
            C.RECEIPTNO AS "رقم الفاتورة",
            C.POSNO AS "رقم النقطة",
            NVL(C.PAYVALUECHECK, 0) AS "المبلغ المستخدم من الكوبون",
            TO_NUMBER(B.AC_BALANCE) AS "الرصيد المتبقي",
            CASE 
                WHEN C.PAYVALUECHECKNUMBER IS NOT NULL THEN 'كوبون'
                ELSE 'كاش'
            END AS "نوع الدفع"
        FROM MCECARD.CHARITY_CARDS A 
        LEFT JOIN MARKETSPOS.ARMYCOUPON_INFO B 
            ON B.AC_ID = A.CH_BARCODE
        LEFT JOIN MARKETSPOS.ARMYCOUPON_POSRECEIPT C 
            ON C.PAYVALUECHECKNUMBER = A.CH_BARCODE
        WHERE LTRIM(A.CH_COMPANY, '0') = P_COMPANY
          AND (A.CH_BATCH_NO = P_BATCHNO OR P_BATCHNO IS NULL)
          AND (P_SERIAL IS NULL OR A.CH_SERIAL = P_SERIAL)
        ORDER BY C.CURDATETIME ASC;
END;
/
==================================================================================
*/