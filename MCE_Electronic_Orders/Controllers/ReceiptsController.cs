using ClosedXML.Excel;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "LATE_RECEIPTS,admin")]
    public class ReceiptsController : Controller
    {
        private readonly string _connectionString;
        private readonly UserManager<AppUser> _userManager;

        public ReceiptsController(IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _userManager = userManager;
        }

        public IActionResult Index()
        {
            var model = new SarfModel();
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Search(SarfModel model)
        {
            if (ModelState.IsValid)
            {
                if (model.IsLateReceipts)
                {
                    model.Results = await GetLateReceiptsFromProcAsync(model.DaysLate);
                }
                else
                {
                    model.Results = await GetLateReceiptsAsync(model.FromDate, model.ToDate);
                }
                ViewBag.Searched = true;
            }
            return View("Index", model);
        }

        [HttpPost]
        public async Task<IActionResult> ExportToExcel(DateTime fromDate, DateTime toDate, bool isLateReceipts, int daysLate)
        {
            List<ReceiptModel> data;
            if (isLateReceipts)
            {
                data = await GetLateReceiptsFromProcAsync(daysLate);
            }
            else
            {
                data = await GetLateReceiptsAsync(fromDate, toDate);
            }

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("تقرير الوصولات المتأخرة");

                // ✅ إضافة العناوين بالعربية
                worksheet.Cell(1, 1).Value = "رقم الوصل";
                worksheet.Cell(1, 2).Value = "تاريخ الوصل";
                worksheet.Cell(1, 3).Value = "تاريخ طباعة الوصل";
                
                int nextCol = 4;
                if (!isLateReceipts)
                {
                    worksheet.Cell(1, nextCol++).Value = "تاريخ التحويل الى فاتورة (التسليم)";
                    worksheet.Cell(1, nextCol++).Value = "رقم الفاتورة";
                    worksheet.Cell(1, nextCol++).Value = "قيمة الفاتورة";
                }
                
                worksheet.Cell(1, nextCol++).Value = "ملاحظات";
                worksheet.Cell(1, nextCol++).Value = "اسم السوق";
                worksheet.Cell(1, nextCol++).Value = "اسم الشركة";
                
                if (!isLateReceipts)
                {
                    worksheet.Cell(1, nextCol++).Value = "المدة المقررة للتسليم";
                }
                
                worksheet.Cell(1, nextCol++).Value = "الفرق بالأيام";

                // ✅ تنسيق العناوين
                if (isLateReceipts)
                {
                    worksheet.Cell(1, nextCol++).Value = "TOTAL_PRICE";
                }

                var headerRange = worksheet.Range(1, 1, 1, nextCol - 1);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
                headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thick;

                // ✅ تعبئة البيانات
                int row = 2;
                foreach (var item in data)
                {
                    worksheet.Cell(row, 1).Value = item.RECIPT_NO;
                    worksheet.Cell(row, 2).Value = item.ENT_DATE?.ToString("dd/MM/yyyy");
                    worksheet.Cell(row, 3).Value = item.PRINT_DATE?.ToString("dd/MM/yyyy");
                    
                    int nextDataCol = 4;
                    if (!isLateReceipts)
                    {
                        worksheet.Cell(row, nextDataCol++).Value = item.VOUCHER_DATE?.ToString("dd/MM/yyyy");
                        worksheet.Cell(row, nextDataCol++).Value = item.MAX_HIS_VOUCHER;
                        worksheet.Cell(row, nextDataCol++).Value = item.TOTAL_PRICE;
                    }
                    
                    worksheet.Cell(row, nextDataCol++).Value = item.NOTES;
                    worksheet.Cell(row, nextDataCol++).Value = item.MARKET_NAME;
                    worksheet.Cell(row, nextDataCol++).Value = item.COMP_NAME;
                    
                    if (!isLateReceipts)
                    {
                        worksheet.Cell(row, nextDataCol++).Value = item.RECIVE_TYPE;
                    }
                    
                    worksheet.Cell(row, nextDataCol++).Value = item.DIFF;
                    if (isLateReceipts)
                    {
                        worksheet.Cell(row, nextDataCol++).Value = item.TOTAL_PRICE;
                    }

                    row++;
                }

                // ✅ ضبط عرض الأعمدة وتثبيت الصف الأول
                worksheet.Columns().Width = 20;
                worksheet.RangeUsed().SetAutoFilter();
                worksheet.SheetView.FreezeRows(1);

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    var fileName = $"Late_Receipts_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                }
            }
        }


        private async Task<List<ReceiptModel>> GetLateReceiptsAsync(DateTime fromDate, DateTime toDate)
        {
            var receipts = new List<ReceiptModel>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    using (var command = new OracleCommand("SP_GET_LATE_RECEIPTS", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        // المعاملات
                        command.Parameters.Add("P_FROM_DATE", OracleDbType.Varchar2).Value = fromDate.ToString("dd/MM/yyyy");
                        command.Parameters.Add("P_TO_DATE", OracleDbType.Varchar2).Value = toDate.ToString("dd/MM/yyyy");

                        // هنا التعديل المهم 👇
                        var cursorParam = new OracleParameter("P_RESULT", OracleDbType.RefCursor);
                        cursorParam.Direction = ParameterDirection.Output;
                        command.Parameters.Add(cursorParam);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                receipts.Add(new ReceiptModel
                                {
                                    RECIPT_NO = GetSafeString(reader, "RECIPT_NO"),
                                    ENT_DATE = GetSafeDateTime(reader, "ENT_DATE"),
                                    PRINT_DATE = GetSafeDateTime(reader, "PRINT_DATE"),
                                    VOUCHER_DATE = GetSafeDateTime(reader, "VOUCHER_DATE"),
                                    NOTES = GetSafeString(reader, "NOTES"),
                                    MARKET_NAME = GetSafeString(reader, "MARKET_NAME"),
                                    COMP_NAME = GetSafeString(reader, "COMP_NAME"),
                                    RECIVE_TYPE = GetSafeInt(reader, "RECIVE_TYPE"),
                                    DIFF = GetSafeInt(reader, "DIFF"),

                                    // ✅ القيم الجديدة من البروسيجر
                                    MAX_HIS_VOUCHER = GetSafeString(reader, "MAX_HIS_VOUCHER"),
                                    TOTAL_PRICE = GetSafeDecimal(reader, "TOTAL_PRICE")
                                });
                            }

                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                throw;
            }

            return receipts;
        }

        private async Task<List<ReceiptModel>> GetLateReceiptsFromProcAsync(int daysLate)
        {
            var receipts = new List<ReceiptModel>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    using (var command = new OracleCommand("BRANCHES.GET_LATE_RECEIPTS", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        command.Parameters.Add("P_DAYS_LATE", OracleDbType.Int32).Value = daysLate;

                        var cursorParam = new OracleParameter("P_RESULT", OracleDbType.RefCursor);
                        cursorParam.Direction = ParameterDirection.Output;
                        command.Parameters.Add(cursorParam);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                receipts.Add(new ReceiptModel
                                {
                                    RECIPT_NO = GetSafeString(reader, "RECIPT_NO"),
                                    ENT_DATE = GetSafeDateTime(reader, "ENT_DATE"),
                                    PRINT_DATE = GetSafeDateTime(reader, "PRINT_DATE"),
                                    VOUCHER_DATE = GetSafeDateTime(reader, "VOUCHER_DATE"),
                                    NOTES = GetSafeString(reader, "NOTES"),
                                    MARKET_NAME = GetSafeString(reader, "MARKET_NAME"), // الحقل الجديد
                                    COMP_NAME = GetSafeString(reader, "COMP_NAME"),     // الحقل الجديد
                                    DIFF = reader["DAYS_LATE"] != DBNull.Value ? Convert.ToInt32(reader["DAYS_LATE"]) : 0,
                                    TOTAL_PRICE = GetSafeDecimal(reader, "TOTAL_PRICE")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetLateReceiptsFromProcAsync: {ex.Message}");
                throw;
            }

            return receipts;
        }





        private decimal GetSafeDecimal(DbDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                if (reader.IsDBNull(ordinal)) return 0;
                return Convert.ToDecimal(reader.GetValue(ordinal));
            }
            catch
            {
                return 0;
            }
        }

        // Helper methods
        private string GetSafeString(DbDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
            }
            catch
            {
                return null;
            }
        }

        private DateTime? GetSafeDateTime(DbDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
            }
            catch
            {
                return null;
            }
        }

        private int GetSafeInt(DbDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                if (reader.IsDBNull(ordinal)) return 0;
                return Convert.ToInt32(reader.GetValue(ordinal));
            }
            catch
            {
                return 0;
            }
        }

        // جلب مواد الفاتورة
        [HttpGet]
        public async Task<IActionResult> GetInvoiceItems(string voucher)
        {
            List<InvoiceReportViewModel> items = new List<InvoiceReportViewModel>();
            try
            {
                using (var conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    using (var cmd = new OracleCommand("COMMDIV.GET_VOUCHER_ITEMS", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // إضافة المعاملات
                        cmd.Parameters.Add("p_voucher", OracleDbType.Varchar2).Value = voucher;
                        cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                items.Add(new InvoiceReportViewModel
                                {
                                    ItemCode = reader["ItemCode"]?.ToString(),
                                    ItemName = reader["ItemName"]?.ToString(),
                                    Price = reader["Price"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Price"]),
                                    TotalPrice = reader["TotalPrice"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["TotalPrice"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content($"<div class='alert alert-danger'>خطأ: {ex.Message}</div>");
            }

            return PartialView("_InvoiceItemsPartial", items);
        }

       
            public IActionResult ConvertToInvoice()
            {
                return View();
            }

            [HttpPost]
            public IActionResult ConvertToInvoiceAction(/* model */)
            {
                // هنا لاحقاً سنضيف كود التحويل من وصل إلى فاتورة
                return Json(new { success = true, message = "تم التحويل بنجاح" });
            }
        }
    
}
