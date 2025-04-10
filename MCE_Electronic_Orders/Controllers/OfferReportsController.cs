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

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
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

            // الحصول على قيم التاريخ من قاعدة البيانات
            ViewBag.MaxOfMinDate = await GetMaxOfMinDate();
            ViewBag.MinOfMaxDate = await GetMinOfMaxDate();

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(OfferReportViewModel model)
        {
            // الحصول على قيم التاريخ من قاعدة البيانات
            DateTime? maxOfMinDate = await GetMaxOfMinDate();
            DateTime? minOfMaxDate = await GetMinOfMaxDate();

            // التحقق من صحة التواريخ المدخلة
            if (maxOfMinDate.HasValue && model.FromDate < maxOfMinDate.Value.Date)
            {
                ModelState.AddModelError("FromDate", $"تاريخ البداية يجب أن يكون أكبر من أو يساوي {maxOfMinDate.Value.ToString("dd/MM/yyyy")}");
            }

            if (minOfMaxDate.HasValue && model.ToDate > minOfMaxDate.Value.Date)
            {
                ModelState.AddModelError("ToDate", $"تاريخ النهاية يجب أن يكون أقل من أو يساوي {minOfMaxDate.Value.ToString("dd/MM/yyyy")}");
            }

            // نقوم بتمرير قيم التاريخ للعرض لاستخدامها في التحقق من جانب العميل
            ViewBag.MaxOfMinDate = maxOfMinDate;
            ViewBag.MinOfMaxDate = minOfMaxDate;

            if (ModelState.IsValid)
            {
                var offers = await GetOfferReportData(model.FromDate, model.ToDate, model.Year);
                ViewBag.Offers = offers;
                return View(model);
            }
            return View(model);
        }

        private async Task<List<OfferDetailsModel>> GetOfferReportData(DateTime fromDate, DateTime toDate, int year)
        {
            var offers = new List<OfferDetailsModel>();
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new OracleConnection(connectionString))
            {
                // Format dates
                string fromDateStr = fromDate.ToString("dd/MM/yyyy 00:00:00", CultureInfo.InvariantCulture);
                string toDateStr = toDate.ToString("dd/MM/yyyy 23:59:59", CultureInfo.InvariantCulture);

                // Setup the command to call the stored procedure
                var command = new OracleCommand
                {
                    Connection = connection,
                    CommandText = "COMMDIV.GET_OFFER_REPORT_DATA",
                    CommandType = CommandType.StoredProcedure
                };

                // Add parameters
                command.Parameters.Add(new OracleParameter("p_year", OracleDbType.Int32) { Value = year });
                command.Parameters.Add(new OracleParameter("p_from_date", OracleDbType.Varchar2) { Value = fromDateStr });
                command.Parameters.Add(new OracleParameter("p_to_date", OracleDbType.Varchar2) { Value = toDateStr });

                // Add output cursor parameter
                var outCursor = new OracleParameter("p_cursor", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                command.Parameters.Add(outCursor);

                await connection.OpenAsync();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        offers.Add(new OfferDetailsModel
                        {
                            OfferId = Convert.ToInt32(reader["OFFRESID"]),
                            ItemNo = reader["ITEMNO"].ToString(),
                            ItemShortName = reader["ITEMSHORTNAME"].ToString(),
                            ItemCurrentPrice = Convert.ToDecimal(reader["ITEM_CURR_PRICE"]),
                            ItemOfferPrice = Convert.ToDecimal(reader["ITEM_OFFER_PRICE"]),
                            ItemMceCost = Convert.ToDecimal(reader["ITEM_MCE_COST"]),
                            ItemCompanyCost = Convert.ToDecimal(reader["ITEM_COMPANY_COST"]),
                            ItemQuantity = Convert.ToInt32(reader["ITEMQTY"]),
                            TotalCompanyCost = Convert.ToDecimal(reader["COMPANY_COST"]),
                            TotalMceCost = Convert.ToDecimal(reader["MCE_COST"])
                        });
                    }
                }
            }

            return offers;
        }

        private async Task<DateTime?> GetMaxOfMinDate()
        {
            DateTime? maxOfMinDate = null;
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new OracleConnection(connectionString))
            {
                var command = new OracleCommand
                {
                    Connection = connection,
                    CommandText = "SELECT GET_MAX_OF_MIN_DATE() FROM DUAL",
                    CommandType = CommandType.Text
                };

                await connection.OpenAsync();
                var result = await command.ExecuteScalarAsync();

                if (result != null && result != DBNull.Value)
                {
                    maxOfMinDate = Convert.ToDateTime(result);
                }
            }

            return maxOfMinDate;
        }

        private async Task<DateTime?> GetMinOfMaxDate()
        {
            DateTime? minOfMaxDate = null;
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new OracleConnection(connectionString))
            {
                var command = new OracleCommand
                {
                    Connection = connection,
                    CommandText = "SELECT GET_MIN_OF_MAX_DATE() FROM DUAL",
                    CommandType = CommandType.Text
                };

                await connection.OpenAsync();
                var result = await command.ExecuteScalarAsync();

                if (result != null && result != DBNull.Value)
                {
                    minOfMaxDate = Convert.ToDateTime(result);
                }
            }

            return minOfMaxDate;
        }
        public async Task<IActionResult> ExportToExcel(DateTime fromDate, DateTime toDate, int year)
        {
            var offers = await GetOfferReportData(fromDate, toDate, year);

            if (!offers.Any())
            {
                return RedirectToAction(nameof(Index));
            }

            // Create Excel package
            using (var package = new ExcelPackage())
            {
                // Add a new worksheet to the Excel package
                var worksheet = package.Workbook.Worksheets.Add("تقرير العروض");

                // Set right-to-left for Arabic
                worksheet.View.RightToLeft = true;

                // Add headers
                worksheet.Cells[1, 1].Value = "رقم العرض";
                worksheet.Cells[1, 2].Value = "رقم الصنف";
                worksheet.Cells[1, 3].Value = "اسم الصنف";
                worksheet.Cells[1, 4].Value = "السعر الحالي";
                worksheet.Cells[1, 5].Value = "سعر العرض";
                worksheet.Cells[1, 6].Value = "تكلفة MCE";
                worksheet.Cells[1, 7].Value = "تكلفة الشركة";
                worksheet.Cells[1, 8].Value = "الكمية";
                worksheet.Cells[1, 9].Value = "إجمالي تكلفة الشركة";
                worksheet.Cells[1, 10].Value = "إجمالي تكلفة MCE";

                // Style header row
                using (var range = worksheet.Cells[1, 1, 1, 10])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(79, 129, 189));
                    range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                }

                // Add data
                int row = 2;
                foreach (var item in offers)
                {
                    worksheet.Cells[row, 1].Value = item.OfferId;
                    worksheet.Cells[row, 2].Value = item.ItemNo;
                    worksheet.Cells[row, 3].Value = item.ItemShortName;
                    worksheet.Cells[row, 4].Value = item.ItemCurrentPrice;
                    worksheet.Cells[row, 5].Value = item.ItemOfferPrice;
                    worksheet.Cells[row, 6].Value = item.ItemMceCost;
                    worksheet.Cells[row, 7].Value = item.ItemCompanyCost;
                    worksheet.Cells[row, 8].Value = item.ItemQuantity;
                    worksheet.Cells[row, 9].Value = item.TotalCompanyCost;
                    worksheet.Cells[row, 10].Value = item.TotalMceCost;

                    // Format numeric values
                    worksheet.Cells[row, 4].Style.Numberformat.Format = "#,##0.00";
                    worksheet.Cells[row, 5].Style.Numberformat.Format = "#,##0.00";
                    worksheet.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";
                    worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
                    worksheet.Cells[row, 9].Style.Numberformat.Format = "#,##0.00";
                    worksheet.Cells[row, 10].Style.Numberformat.Format = "#,##0.00";

                    row++;
                }

                // Add totals row
                worksheet.Cells[row, 1].Value = "الإجمالي";
                worksheet.Cells[row, 8].Value = offers.Sum(o => o.ItemQuantity);
                worksheet.Cells[row, 9].Value = offers.Sum(o => o.TotalCompanyCost);
                worksheet.Cells[row, 10].Value = offers.Sum(o => o.TotalMceCost);

                // Style totals row
                using (var range = worksheet.Cells[row, 1, row, 10])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                // Merge cells for total label
                worksheet.Cells[row, 1, row, 7].Merge = true;

                // Format totals
                worksheet.Cells[row, 9].Style.Numberformat.Format = "#,##0.00";
                worksheet.Cells[row, 10].Style.Numberformat.Format = "#,##0.00";

                // Add Offer Summary sheet
                var summarySheet = package.Workbook.Worksheets.Add("ملخص العروض");
                summarySheet.View.RightToLeft = true;

                // Add headers for summary
                summarySheet.Cells[1, 1].Value = "رقم العرض";
                summarySheet.Cells[1, 2].Value = "عدد الأصناف";
                summarySheet.Cells[1, 3].Value = "إجمالي الكمية";
                summarySheet.Cells[1, 4].Value = "إجمالي تكلفة الشركة";
                summarySheet.Cells[1, 5].Value = "إجمالي تكلفة MCE";

                // Style header row for summary
                using (var range = summarySheet.Cells[1, 1, 1, 5])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(79, 129, 189));
                    range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                }

                // Add summary data
                int summaryRow = 2;
                foreach (var offerGroup in offers.GroupBy(o => o.OfferId))
                {
                    summarySheet.Cells[summaryRow, 1].Value = offerGroup.Key;
                    summarySheet.Cells[summaryRow, 2].Value = offerGroup.Count();
                    summarySheet.Cells[summaryRow, 3].Value = offerGroup.Sum(o => o.ItemQuantity);
                    summarySheet.Cells[summaryRow, 4].Value = offerGroup.Sum(o => o.TotalCompanyCost);
                    summarySheet.Cells[summaryRow, 5].Value = offerGroup.Sum(o => o.TotalMceCost);

                    // Format numeric values
                    summarySheet.Cells[summaryRow, 4].Style.Numberformat.Format = "#,##0.00";
                    summarySheet.Cells[summaryRow, 5].Style.Numberformat.Format = "#,##0.00";

                    summaryRow++;
                }

                // Auto fit columns
                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                summarySheet.Cells[summarySheet.Dimension.Address].AutoFitColumns();

                // Generate file name
                string fileName = $"تقرير_العروض_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                // Return the Excel file
                var content = package.GetAsByteArray();
                return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }
    }
}