using ClosedXML.Excel;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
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

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "ITEM_OFFER_HISTORY,admin")]
    public class ItemOfferHistoryController : Controller
    {
        private readonly string _connectionString;

        public ItemOfferHistoryController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public IActionResult Index()
        {
            var model = new ItemOfferHistoryViewModel();
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Search(ItemOfferHistoryViewModel model)
        {
            if (ModelState.IsValid)
            {
                model.Results = await GetItemOfferHistoryAsync(model.Year, model.ItemNo, model.FromDate, model.ToDate);
                ViewBag.Searched = true;
            }
            return View("Index", model);
        }

        [HttpPost]
        public async Task<IActionResult> ExportToExcel(int year, string itemNo, DateTime fromDate, DateTime toDate)
        {
            var data = await GetItemOfferHistoryAsync(year, itemNo, fromDate, toDate);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("تاريخ عروض المادة"); 

                // العناوين
                string[] headers = {
                    "رقم الفرع", "اسم السوق", "رقم العرض", "وصف العرض", "رقم المادة", "اسم المادة",
                    "السعر الأصلي", "سعر العرض", "نسبة الخصم %", "رقم الشركة", "اسم الشركة",
                    "الكمية", "قيمة المردود", "حصة الشركة", "حصة المجمع",
                    "تاريخ بدء العرض", "تاريخ انتهاء العرض", "أول بيع", "آخر بيع", "الحالة", "أيام العرض"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = headers[i];
                }

                // تنسيق العناوين
                var headerRow = worksheet.Range(1, 1, 1, headers.Length);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;
                headerRow.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                headerRow.Style.Border.OutsideBorder = XLBorderStyleValues.Thick;

                // تعبئة البيانات
                int row = 2;
                foreach (var item in data)
                {
                    worksheet.Cell(row, 1).Value = item.Branchno;
                    worksheet.Cell(row, 2).Value = item.MarketName;
                    worksheet.Cell(row, 3).Value = item.OfferId;
                    worksheet.Cell(row, 4).Value = item.OfferDesc;
                    worksheet.Cell(row, 5).Value = item.ItemNo;
                    worksheet.Cell(row, 6).Value = item.ItemName;
                    worksheet.Cell(row, 7).Value = item.OriginalPrice;
                    worksheet.Cell(row, 8).Value = item.OfferPrice;
                    worksheet.Cell(row, 9).Value = item.DiscountPct;
                    worksheet.Cell(row, 10).Value = item.CompanyNo;
                    worksheet.Cell(row, 11).Value = item.CompanyName;
                    worksheet.Cell(row, 12).Value = item.Quantity;
                    worksheet.Cell(row, 13).Value = item.ReturnValue;
                    worksheet.Cell(row, 14).Value = item.CompanyShare;
                    worksheet.Cell(row, 15).Value = item.MceShare;
                    worksheet.Cell(row, 16).Value = item.OfferStartDate.ToString("dd/MM/yyyy");
                    worksheet.Cell(row, 17).Value = item.OfferEndDate.ToString("dd/MM/yyyy");
                    worksheet.Cell(row, 18).Value = item.FirstSaleDate.ToString("dd/MM/yyyy");
                    worksheet.Cell(row, 19).Value = item.LastSaleDate.ToString("dd/MM/yyyy");
                    worksheet.Cell(row, 20).Value = item.OfferStatus;
                    worksheet.Cell(row, 21).Value = item.OfferDays;
                    row++;
                }

                worksheet.Columns().AdjustToContents();
                worksheet.SheetView.FreezeRows(1);

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    var fileName = $"Item_Offer_History_{itemNo}_{DateTime.Now:yyyyMMdd}.xlsx";
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                }
            }
        }

        private async Task<List<ItemOfferHistoryResult>> GetItemOfferHistoryAsync(int year, string itemNo, DateTime fromDate, DateTime toDate)
        {
            var results = new List<ItemOfferHistoryResult>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new OracleCommand("COMMDIV.GET_ITEM_OFFER_HISTORY", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.Add("P_YEAR", OracleDbType.Int32).Value = year;
                        command.Parameters.Add("P_ITEM_NO", OracleDbType.Varchar2).Value = itemNo;
                        command.Parameters.Add("P_FROM_DATE", OracleDbType.Varchar2).Value = fromDate.ToString("dd/MM/yyyy");
                        command.Parameters.Add("P_TO_DATE", OracleDbType.Varchar2).Value = toDate.ToString("dd/MM/yyyy");

                        var cursorParam = new OracleParameter("P_CURSOR", OracleDbType.RefCursor);
                        cursorParam.Direction = ParameterDirection.Output;
                        command.Parameters.Add(cursorParam);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                results.Add(new ItemOfferHistoryResult
                                {
                                    Branchno = GetSafeInt(reader, "Branchno"),
                                    MarketName = GetSafeString(reader, "MarketName"),
                                    OfferId = GetSafeString(reader, "OfferId"),
                                    OfferDesc = GetSafeString(reader, "OfferDesc"),
                                    ItemNo = GetSafeString(reader, "ItemNo"),
                                    ItemName = GetSafeString(reader, "ItemName"),
                                    OriginalPrice = GetSafeDecimal(reader, "OriginalPrice"),
                                    OfferPrice = GetSafeDecimal(reader, "OfferPrice"),
                                    DiscountPct = GetSafeDecimal(reader, "DiscountPct"),
                                    CompanyNo = GetSafeInt(reader, "CompanyNo"),
                                    CompanyName = GetSafeString(reader, "CompanyName"),
                                    Quantity = GetSafeDecimal(reader, "Quantity"),
                                    ReturnValue = GetSafeDecimal(reader, "ReturnValue"),
                                    CompanyShare = GetSafeDecimal(reader, "CompanyShare"),
                                    MceShare = GetSafeDecimal(reader, "MceShare"),
                                    OfferStartDate = GetSafeDateTime(reader, "OfferStartDate") ?? DateTime.MinValue,
                                    OfferEndDate = GetSafeDateTime(reader, "OfferEndDate") ?? DateTime.MinValue,
                                    FirstSaleDate = GetSafeDateTime(reader, "FirstSaleDate") ?? DateTime.MinValue,
                                    LastSaleDate = GetSafeDateTime(reader, "LastSaleDate") ?? DateTime.MinValue,
                                    OfferStatus = GetSafeString(reader, "OfferStatus"),
                                    OfferDays = GetSafeInt(reader, "OfferDays")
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

            return results;
        }

        private string GetSafeString(DbDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                return reader.IsDBNull(ordinal) ? null : reader.GetValue(ordinal).ToString();
            }
            catch { return null; }
        }

        private DateTime? GetSafeDateTime(DbDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                if (reader.IsDBNull(ordinal)) return null;
                return Convert.ToDateTime(reader.GetValue(ordinal));
            }
            catch { return null; }
        }

        private int GetSafeInt(DbDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                if (reader.IsDBNull(ordinal)) return 0;
                return Convert.ToInt32(reader.GetValue(ordinal));
            }
            catch { return 0; }
        }

        private decimal GetSafeDecimal(DbDataReader reader, string columnName)
        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                if (reader.IsDBNull(ordinal)) return 0;
                return Convert.ToDecimal(reader.GetValue(ordinal));
            }
            catch { return 0; }
        }
    }
}
