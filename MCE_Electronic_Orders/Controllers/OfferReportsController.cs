using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Globalization;
using OfficeOpenXml;
using System.IO;
using Oracle.ManagedDataAccess.Types;
using MCE_Electronic_Orders.Auth;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "offers_groups_inquiry,admin")]
    public class OfferReportsController : Controller
    {
        private readonly IConfiguration _configuration;

        public OfferReportsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new OfferReportViewModel
            {
                FromDate = DateTime.Now.AddDays(-30),
                ToDate = DateTime.Now,
                Year = DateTime.Now.Year
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(OfferReportViewModel model)
        {
            if (ModelState.IsValid)
            {
                var offers = await GetOfferReportData(model.FromDate, model.ToDate, model.Year);
                ViewBag.Offers = offers;
                return View(model);
            }
            return View(model);
        }

        // دالة مساعدة لتحويل القيم بشكل آمن
        private decimal SafeGetDecimal(IDataReader reader, string columnName)
        {
            try
            {
                var value = reader[columnName];
                if (value == null || value == DBNull.Value)
                    return 0;

                // محاولة التحويل المباشر أولاً
                if (value is decimal decimalValue)
                    return decimalValue;

                // محاولة التحويل من أنواع أخرى
                if (decimal.TryParse(value.ToString(), out decimal result))
                    return result;

                return 0;
            }
            catch
            {
                return 0;
            }
        }

        private int SafeGetInt32(IDataReader reader, string columnName)
        {
            try
            {
                var value = reader[columnName];
                if (value == null || value == DBNull.Value)
                    return 0;

                if (value is int intValue)
                    return intValue;

                if (int.TryParse(value.ToString(), out int result))
                    return result;

                return 0;
            }
            catch
            {
                return 0;
            }
        }

        private string SafeGetString(IDataReader reader, string columnName)
        {
            try
            {
                var value = reader[columnName];
                return value?.ToString() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private DateTime SafeGetDateTime(IDataReader reader, string columnName)
        {
            try
            {
                var value = reader[columnName];
                if (value == null || value == DBNull.Value)
                    return DateTime.MinValue;

                if (value is DateTime dateTimeValue)
                    return dateTimeValue;

                if (DateTime.TryParse(value.ToString(), out DateTime result))
                    return result;

                return DateTime.MinValue;
            }
            catch
            {
                return DateTime.MinValue;
            }
        }

        private async Task<List<OfferDetailsModel>> GetOfferReportData(DateTime fromDate, DateTime toDate, int year)
        {
            var offers = new List<OfferDetailsModel>();
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new OracleConnection(connectionString))
            {
                var command = new OracleCommand
                {
                    Connection = connection,
                    CommandText = "COMMDIV.get_offer_report",
                    CommandType = CommandType.StoredProcedure
                };

                // إضافة المعاملات
                command.Parameters.Add(new OracleParameter("p_v_year", OracleDbType.Int32) { Value = year });
                command.Parameters.Add(new OracleParameter("p_from_date", OracleDbType.Date) { Value = fromDate });
                command.Parameters.Add(new OracleParameter("p_to_date", OracleDbType.Date) { Value = toDate });

                // إضافة معامل الإخراج
                var outCursor = new OracleParameter("p_result", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                command.Parameters.Add(outCursor);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                // قراءة البيانات من الكيرسر مع معالجة آمنة للأخطاء
                using (var reader = ((OracleRefCursor)outCursor.Value).GetDataReader())
                {
                    while (await reader.ReadAsync())
                    {
                        try
                        {
                            var offer = new OfferDetailsModel
                            {
                                BranchCode = SafeGetInt32(reader, "BRANCH_CODE"),
                                MarketName = SafeGetString(reader, "MARKET_NAME"),
                                OfferId = SafeGetInt32(reader, "OFFER_NO"),
                                OfferDesc = SafeGetString(reader, "OFFER_DESC"),
                                ItemNo = SafeGetString(reader, "ITEM_CODE"),
                                ItemShortName = SafeGetString(reader, "ITEM_NAME"),
                                ItemCurrentPrice = SafeGetDecimal(reader, "CURRENT_PRICE"),
                                ItemOfferPrice = SafeGetDecimal(reader, "OFFER_PRICE"),
                                CompanyCode = SafeGetInt32(reader, "COMPANY_CODE"),
                                CompanyName = SafeGetString(reader, "COMPANY_NAME"),
                                ItemQuantity = SafeGetInt32(reader, "TOTAL_QTY"),
                                TotalProfit = SafeGetDecimal(reader, "TOTAL_PROFIT"),
                                TotalCompanyCost = SafeGetDecimal(reader, "COMPANY_SHARE"),
                                TotalMceCost = SafeGetDecimal(reader, "MCE_SHARE"),
                                OfferStartDate = SafeGetDateTime(reader, "OFFER_START_DATE"),
                                OfferEndDate = SafeGetDateTime(reader, "OFFER_END_DATE"),
                                FirstSaleDate = SafeGetDateTime(reader, "FIRST_SALE_DATE"),
                                LastSaleDate = SafeGetDateTime(reader, "LAST_SALE_DATE")
                            };

                            offers.Add(offer);
                        }
                        catch (Exception ex)
                        {
                            // تسجيل الخطأ وتخطي هذا السجل
                            System.Diagnostics.Debug.WriteLine($"خطأ في قراءة السجل: {ex.Message}");
                            continue;
                        }
                    }
                }
            }

            return offers;
        }

        public async Task<IActionResult> ExportToExcel(DateTime fromDate, DateTime toDate, int year)
        {
            try
            {
                var offers = await GetOfferReportData(fromDate, toDate, year);

                if (!offers.Any())
                {
                    TempData["ErrorMessage"] = "لا توجد بيانات للتصدير";
                    return RedirectToAction(nameof(Index));
                }

                // Set the EPPlus license context
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                // Create Excel package
                using (var package = new ExcelPackage())
                {
                    // Add a new worksheet to the Excel package
                    var worksheet = package.Workbook.Worksheets.Add("تقرير العروض");

                    // Set right-to-left for Arabic
                    worksheet.View.RightToLeft = true;

                    // Add headers
                    worksheet.Cells[1, 1].Value = "رقم السوق";
                    worksheet.Cells[1, 2].Value = "اسم السوق";
                    worksheet.Cells[1, 3].Value = "رقم العرض";
                    worksheet.Cells[1, 4].Value = "وصف العرض";
                    worksheet.Cells[1, 5].Value = "رقم المادة";
                    worksheet.Cells[1, 6].Value = "اسم المادة";
                    worksheet.Cells[1, 7].Value = "السعر الحالي";
                    worksheet.Cells[1, 8].Value = "سعر العرض";
                    worksheet.Cells[1, 9].Value = "رمز الشركة";
                    worksheet.Cells[1, 10].Value = "اسم الشركة";
                    worksheet.Cells[1, 11].Value = "الكمية";
                    worksheet.Cells[1, 12].Value = "إجمالي الربح";
                    worksheet.Cells[1, 13].Value = "حصة الشركة";
                    worksheet.Cells[1, 14].Value = "حصة MCE";
                    worksheet.Cells[1, 15].Value = "تاريخ بداية العرض";
                    worksheet.Cells[1, 16].Value = "تاريخ نهاية العرض";

                    // Style header row
                    using (var range = worksheet.Cells[1, 1, 1, 16])
                    {
                        range.Style.Font.Bold = true;
                        range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                        range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(79, 129, 189));
                        range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                        range.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                    }

                    // Add data
                    int row = 2;
                    foreach (var item in offers)
                    {
                        worksheet.Cells[row, 1].Value = item.BranchCode;
                        worksheet.Cells[row, 2].Value = item.MarketName;
                        worksheet.Cells[row, 3].Value = item.OfferId;
                        worksheet.Cells[row, 4].Value = item.OfferDesc;
                        worksheet.Cells[row, 5].Value = item.ItemNo;
                        worksheet.Cells[row, 6].Value = item.ItemShortName;
                        worksheet.Cells[row, 7].Value = item.ItemCurrentPrice;
                        worksheet.Cells[row, 8].Value = item.ItemOfferPrice;
                        worksheet.Cells[row, 9].Value = item.CompanyCode;
                        worksheet.Cells[row, 10].Value = item.CompanyName;
                        worksheet.Cells[row, 11].Value = item.ItemQuantity;
                        worksheet.Cells[row, 12].Value = item.TotalProfit;
                        worksheet.Cells[row, 13].Value = item.TotalCompanyCost;
                        worksheet.Cells[row, 14].Value = item.TotalMceCost;
                        worksheet.Cells[row, 15].Value = item.OfferStartDate != DateTime.MinValue ? item.OfferStartDate.ToString("dd/MM/yyyy") : "";
                        worksheet.Cells[row, 16].Value = item.OfferEndDate != DateTime.MinValue ? item.OfferEndDate.ToString("dd/MM/yyyy") : "";

                        // Format numeric values
                        worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
                        worksheet.Cells[row, 8].Style.Numberformat.Format = "#,##0.00";
                        worksheet.Cells[row, 12].Style.Numberformat.Format = "#,##0.00";
                        worksheet.Cells[row, 13].Style.Numberformat.Format = "#,##0.00";
                        worksheet.Cells[row, 14].Style.Numberformat.Format = "#,##0.00";

                        row++;
                    }

                    // Add totals row
                    worksheet.Cells[row, 1].Value = "الإجمالي";
                    worksheet.Cells[row, 11].Value = offers.Sum(o => o.ItemQuantity);
                    worksheet.Cells[row, 12].Value = offers.Sum(o => o.TotalProfit);
                    worksheet.Cells[row, 13].Value = offers.Sum(o => o.TotalCompanyCost);
                    worksheet.Cells[row, 14].Value = offers.Sum(o => o.TotalMceCost);

                    // Style totals row
                    using (var range = worksheet.Cells[row, 1, row, 16])
                    {
                        range.Style.Font.Bold = true;
                        range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                        range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                    }

                    // Merge cells for total label
                    worksheet.Cells[row, 1, row, 10].Merge = true;

                    // Format totals
                    worksheet.Cells[row, 12].Style.Numberformat.Format = "#,##0.00";
                    worksheet.Cells[row, 13].Style.Numberformat.Format = "#,##0.00";
                    worksheet.Cells[row, 14].Style.Numberformat.Format = "#,##0.00";

                    // Auto fit columns
                    worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                    // Generate file name
                    string fileName = $"تقرير_العروض_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                    // Return the Excel file
                    var content = package.GetAsByteArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"حدث خطأ أثناء تصدير البيانات: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}