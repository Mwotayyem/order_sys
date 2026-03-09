using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using System.Data;
using Oracle.ManagedDataAccess.Types;
using System.Linq;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "agg_offers_report,admin")]
    public class AggOfferReportsController : Controller
    {
        private readonly IConfiguration _configuration;

        public AggOfferReportsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            var viewModel = new AggOfferReportViewModel
            {
                FromDate = DateTime.Now.AddDays(-30),
                ToDate = DateTime.Now,
                ReportType = "Market"
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AggOfferReportViewModel model)
        {
            if (ModelState.IsValid)
            {
                if (model.ReportType == "Market")
                {
                    model.MarketDetails = await GetMarketDetailsReport(model.FromDate, model.ToDate);
                }
                else if (model.ReportType == "Company")
                {
                    var result = await GetCompanyAggReport(model.FromDate, model.ToDate);
                    model.CompanyAggregates = result.Item1;
                    model.MarketAggregates = result.Item2;
                }
            }
            return View(model);
        }

        private async Task<List<AggOfferMarketModel>> GetMarketDetailsReport(DateTime fromDate, DateTime toDate)
        {
            var results = new List<AggOfferMarketModel>();
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new OracleConnection(connectionString))
            {
                var command = new OracleCommand
                {
                    Connection = connection,
                    CommandText = "COMMDIV.PRO_AGG_OFFER_MARKET",
                    CommandType = CommandType.StoredProcedure
                };

                command.Parameters.Add(new OracleParameter("P_FROM_DATE", OracleDbType.Date) { Value = fromDate });
                command.Parameters.Add(new OracleParameter("P_TO_DATE", OracleDbType.Date) { Value = toDate });
                
                var outCursor = new OracleParameter("P_CURSOR", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                command.Parameters.Add(outCursor);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                using (var reader = ((OracleRefCursor)outCursor.Value).GetDataReader())
                {
                    while (await reader.ReadAsync())
                    {
                        TryParseInt(reader, 0, out int mNo);
                        string mName = SafeGetString(reader, 1);
                        TryParseInt(reader, 2, out int cNo);
                        string cName = SafeGetString(reader, 3);
                        TryParseDecimal(reader, 4, out decimal rVal);
                        TryParseDecimal(reader, 5, out decimal cPer);
                        TryParseDecimal(reader, 6, out decimal mPer);

                        results.Add(new AggOfferMarketModel
                        {
                            MARKET_NO = mNo,
                            MARKET_NAME = mName,
                            COMPANY_NO = cNo,
                            COMP_NAME01 = cName,
                            Return_value = rVal,
                            Company_perce = cPer,
                            mce_perce = mPer
                        });
                    }
                }
            }

            return results;
        }

        private async Task<Tuple<List<AggOfferCompanyAggModel>, List<AggOfferMarketAggModel>>> GetCompanyAggReport(DateTime fromDate, DateTime toDate)
        {
            var compResults = new List<AggOfferCompanyAggModel>();
            var mrktResults = new List<AggOfferMarketAggModel>();
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new OracleConnection(connectionString))
            {
                var command = new OracleCommand
                {
                    Connection = connection, 
                    CommandText = "COMMDIV.PRO_AGG_OFFER_COMPANIES",
                    CommandType = CommandType.StoredProcedure
                };

                command.Parameters.Add(new OracleParameter("P_FROM_DATE", OracleDbType.Date) { Value = fromDate });
                command.Parameters.Add(new OracleParameter("P_TO_DATE", OracleDbType.Date) { Value = toDate });
                
                var compCursor = new OracleParameter("P_COMP_CURSOR", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                command.Parameters.Add(compCursor);

                var mrktCursor = new OracleParameter("P_MARKET_CURSOR", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                command.Parameters.Add(mrktCursor);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                using (var reader1 = ((OracleRefCursor)compCursor.Value).GetDataReader())
                {
                    while (await reader1.ReadAsync())
                    {
                        TryParseInt(reader1, 0, out int cNo);
                        string cName = SafeGetString(reader1, 1);
                        TryParseDecimal(reader1, 2, out decimal rVal);
                        TryParseDecimal(reader1, 3, out decimal cPer);
                        TryParseDecimal(reader1, 4, out decimal mPer);

                        compResults.Add(new AggOfferCompanyAggModel
                        {
                            COMPANY_NO = cNo,
                            COMP_NAME01 = cName,
                            Return_value = rVal,
                            Company_perce = cPer,
                            mce_perce = mPer
                        });
                    }
                }

                using (var reader2 = ((OracleRefCursor)mrktCursor.Value).GetDataReader())
                {
                    while (await reader2.ReadAsync())
                    {
                        TryParseInt(reader2, 0, out int mNo);
                        string mName = SafeGetString(reader2, 1);
                        TryParseDecimal(reader2, 2, out decimal rVal);
                        TryParseDecimal(reader2, 3, out decimal cPer);
                        TryParseDecimal(reader2, 4, out decimal mPer);

                        mrktResults.Add(new AggOfferMarketAggModel
                        {
                            MARKET_NO = mNo,
                            MARKET_NAME = mName,
                            Return_value = rVal,
                            Company_perce = cPer,
                            mce_perce = mPer
                        });
                    }
                }
            }

            return Tuple.Create(compResults, mrktResults);
        }

        private bool TryParseInt(IDataReader reader, int colIndex, out int result)
        {
            result = 0;
            try
            {
                var value = reader[colIndex];
                if (value == null || value == DBNull.Value) return false;
                if (value is decimal d) { result = (int)d; return true; }
                if (int.TryParse(value.ToString(), out result)) return true;
                return false;
            }
            catch { return false; }
        }

        private bool TryParseDecimal(IDataReader reader, int colIndex, out decimal result)
        {
            result = 0;
            try
            {
                var value = reader[colIndex];
                if (value == null || value == DBNull.Value) return false;
                if (decimal.TryParse(value.ToString(), out result)) return true;
                return false;
            }
            catch { return false; }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportToExcel(AggOfferReportViewModel model)
        {
            try
            {
                OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
                using (var package = new OfficeOpenXml.ExcelPackage())
                {
                    if (model.ReportType == "Market")
                    {
                        var data = await GetMarketDetailsReport(model.FromDate, model.ToDate);
                        var worksheet = package.Workbook.Worksheets.Add("تفاصيل الأسواق");
                        worksheet.View.RightToLeft = true;

                        worksheet.Cells[1, 1].Value = "رقم السوق";
                        worksheet.Cells[1, 2].Value = "اسم السوق";
                        worksheet.Cells[1, 3].Value = "رقم الشركة";
                        worksheet.Cells[1, 4].Value = "اسم الشركة";
                        worksheet.Cells[1, 5].Value = "قيمة المرتجع";
                        worksheet.Cells[1, 6].Value = "نسبة الشركة";
                        worksheet.Cells[1, 7].Value = "نسبة المؤسسة";

                        using (var range = worksheet.Cells[1, 1, 1, 7])
                        {
                            range.Style.Font.Bold = true;
                            range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                            range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(79, 129, 189));
                            range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                            range.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                        }

                        int row = 2;
                        foreach (var item in data)
                        {
                            worksheet.Cells[row, 1].Value = item.MARKET_NO;
                            worksheet.Cells[row, 2].Value = item.MARKET_NAME;
                            worksheet.Cells[row, 3].Value = item.COMPANY_NO;
                            worksheet.Cells[row, 4].Value = item.COMP_NAME01;
                            worksheet.Cells[row, 5].Value = item.Return_value;
                            worksheet.Cells[row, 6].Value = item.Company_perce;
                            worksheet.Cells[row, 7].Value = item.mce_perce;

                            worksheet.Cells[row, 5].Style.Numberformat.Format = "#,##0.00";
                            worksheet.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";
                            worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
                            row++;
                        }

                        worksheet.Cells[row, 1].Value = "الإجمالي";
                        worksheet.Cells[row, 5].Value = data.Sum(x => x.Return_value);
                        worksheet.Cells[row, 6].Value = data.Sum(x => x.Company_perce);
                        worksheet.Cells[row, 7].Value = data.Sum(x => x.mce_perce);
                        worksheet.Cells[row, 5].Style.Numberformat.Format = "#,##0.00";
                        worksheet.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";
                        worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";

                        using (var range = worksheet.Cells[row, 1, row, 7])
                        {
                            range.Style.Font.Bold = true;
                            range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                            range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                        }
                        worksheet.Cells[row, 1, row, 4].Merge = true;
                        
                        worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                    }
                    else if (model.ReportType == "Company")
                    {
                        var result = await GetCompanyAggReport(model.FromDate, model.ToDate);
                        var compData = result.Item1;
                        var mrktData = result.Item2;

                        var ws1 = package.Workbook.Worksheets.Add("مبيعات الشركات");
                        ws1.View.RightToLeft = true;

                        ws1.Cells[1, 1].Value = "رقم الشركة";
                        ws1.Cells[1, 2].Value = "اسم الشركة";
                        ws1.Cells[1, 3].Value = "قيمة المرتجع";
                        ws1.Cells[1, 4].Value = "نسبة الشركة";
                        ws1.Cells[1, 5].Value = "نسبة المؤسسة";

                        using (var range = ws1.Cells[1, 1, 1, 5])
                        {
                            range.Style.Font.Bold = true;
                            range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                            range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(79, 129, 189));
                            range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                            range.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                        }

                        int row1 = 2;
                        foreach (var item in compData)
                        {
                            ws1.Cells[row1, 1].Value = item.COMPANY_NO;
                            ws1.Cells[row1, 2].Value = item.COMP_NAME01;
                            ws1.Cells[row1, 3].Value = item.Return_value;
                            ws1.Cells[row1, 4].Value = item.Company_perce;
                            ws1.Cells[row1, 5].Value = item.mce_perce;

                            ws1.Cells[row1, 3].Style.Numberformat.Format = "#,##0.00";
                            ws1.Cells[row1, 4].Style.Numberformat.Format = "#,##0.00";
                            ws1.Cells[row1, 5].Style.Numberformat.Format = "#,##0.00";
                            row1++;
                        }

                        ws1.Cells[row1, 1].Value = "الإجمالي";
                        ws1.Cells[row1, 3].Value = compData.Sum(x => x.Return_value);
                        ws1.Cells[row1, 4].Value = compData.Sum(x => x.Company_perce);
                        ws1.Cells[row1, 5].Value = compData.Sum(x => x.mce_perce);
                        ws1.Cells[row1, 3].Style.Numberformat.Format = "#,##0.00";
                        ws1.Cells[row1, 4].Style.Numberformat.Format = "#,##0.00";
                        ws1.Cells[row1, 5].Style.Numberformat.Format = "#,##0.00";

                        using (var range = ws1.Cells[row1, 1, row1, 5])
                        {
                            range.Style.Font.Bold = true;
                            range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                            range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                        }
                        ws1.Cells[row1, 1, row1, 2].Merge = true;
                        ws1.Cells[ws1.Dimension.Address].AutoFitColumns();

                        var ws2 = package.Workbook.Worksheets.Add("مبيعات الأسواق");
                        ws2.View.RightToLeft = true;

                        ws2.Cells[1, 1].Value = "رقم السوق";
                        ws2.Cells[1, 2].Value = "اسم السوق";
                        ws2.Cells[1, 3].Value = "قيمة المرتجع";
                        ws2.Cells[1, 4].Value = "نسبة الشركة";
                        ws2.Cells[1, 5].Value = "نسبة المؤسسة";

                        using (var range = ws2.Cells[1, 1, 1, 5])
                        {
                            range.Style.Font.Bold = true;
                            range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                            range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(79, 129, 189));
                            range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                            range.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                        }

                        int row2 = 2;
                        foreach (var item in mrktData)
                        {
                            ws2.Cells[row2, 1].Value = item.MARKET_NO;
                            ws2.Cells[row2, 2].Value = item.MARKET_NAME;
                            ws2.Cells[row2, 3].Value = item.Return_value;
                            ws2.Cells[row2, 4].Value = item.Company_perce;
                            ws2.Cells[row2, 5].Value = item.mce_perce;

                            ws2.Cells[row2, 3].Style.Numberformat.Format = "#,##0.00";
                            ws2.Cells[row2, 4].Style.Numberformat.Format = "#,##0.00";
                            ws2.Cells[row2, 5].Style.Numberformat.Format = "#,##0.00";
                            row2++;
                        }

                        ws2.Cells[row2, 1].Value = "الإجمالي";
                        ws2.Cells[row2, 3].Value = mrktData.Sum(x => x.Return_value);
                        ws2.Cells[row2, 4].Value = mrktData.Sum(x => x.Company_perce);
                        ws2.Cells[row2, 5].Value = mrktData.Sum(x => x.mce_perce);
                        ws2.Cells[row2, 3].Style.Numberformat.Format = "#,##0.00";
                        ws2.Cells[row2, 4].Style.Numberformat.Format = "#,##0.00";
                        ws2.Cells[row2, 5].Style.Numberformat.Format = "#,##0.00";

                        using (var range = ws2.Cells[row2, 1, row2, 5])
                        {
                            range.Style.Font.Bold = true;
                            range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                            range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                        }
                        ws2.Cells[row2, 1, row2, 2].Merge = true;
                        ws2.Cells[ws2.Dimension.Address].AutoFitColumns();
                    }

                    string fileName = $"تقرير_العروض_المجمع_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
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

        private string SafeGetString(IDataReader reader, int colIndex)
        {
            try
            {
                var value = reader[colIndex];
                return value?.ToString() ?? string.Empty;
            }
            catch { return string.Empty; }
        }
    }
}
