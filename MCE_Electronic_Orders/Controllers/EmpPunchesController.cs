using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using ClosedXML.Excel;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "emp_punches_report,admin")]
    public class EmpPunchesController : Controller
    {
        private readonly string _connectionString;
        private readonly ILogger<EmpPunchesController> _logger;

        public EmpPunchesController(IConfiguration configuration, ILogger<EmpPunchesController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        public IActionResult Index()
        {
            var model = new EmpPunchesSearchModel
            {
                FromDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ToDate = DateTime.Now.ToString("dd/MM/yyyy")
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> GetReportData([FromBody] EmpPunchesSearchModel searchModel)
        {
            _logger.LogInformation("GetReportData called with FromDate: {FromDate}, ToDate: {ToDate}", searchModel?.FromDate, searchModel?.ToDate);

            if (searchModel == null) 
            {
                _logger.LogWarning("searchModel is null");
                return BadRequest("Invalid parameters.");
            }

            if (string.IsNullOrEmpty(searchModel.FromDate) || string.IsNullOrEmpty(searchModel.ToDate))
            {
                 _logger.LogWarning("Dates are empty");
                 return BadRequest("الرجاء اختيار التاريخ");
            }

            try
            {
                var punches = await FetchPunchesFromSp(searchModel);
                return PartialView("_PunchesReport", punches);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching employee punches.");
                return StatusCode(500, ex.Message);
            }
        }

        [HttpPost]
        public async Task<IActionResult> ExportToExcel([FromForm] EmpPunchesSearchModel searchModel)
        {
            _logger.LogInformation("ExportToExcel called with FromDate: {FromDate}, ToDate: {ToDate}", searchModel?.FromDate, searchModel?.ToDate);

            if (searchModel == null || string.IsNullOrEmpty(searchModel.FromDate) || string.IsNullOrEmpty(searchModel.ToDate))
            {
                _logger.LogWarning("ExportToExcel: Invalid parameters or empty dates.");
                return BadRequest("الرجاء اختيار التاريخ");
            }

            try
            {
                var punches = await FetchPunchesFromSp(searchModel);
                _logger.LogInformation("ExportToExcel: Fetched {Count} records.", punches.Count);

                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("سجلات الدوام");
                    var currentRow = 1;

                    // Header Styling
                    var headerRow = worksheet.Row(currentRow);
                    headerRow.Style.Font.Bold = true;
                    headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#17a2b8");
                    headerRow.Style.Font.FontColor = XLColor.White;
                    headerRow.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    worksheet.Cell(currentRow, 1).Value = "رقم الموظف";
                    worksheet.Cell(currentRow, 2).Value = "اسم الموظف";
                    worksheet.Cell(currentRow, 3).Value = "الرقم العام";
                    worksheet.Cell(currentRow, 4).Value = "تاريخ اليوم";
                    worksheet.Cell(currentRow, 5).Value = "وقت الحضور";
                    worksheet.Cell(currentRow, 6).Value = "وقت الانصراف";
                    worksheet.Cell(currentRow, 7).Value = "ساعات العمل";
                    worksheet.Cell(currentRow, 8).Value = "اسم الجهاز";
                    worksheet.Cell(currentRow, 9).Value = "الملاحظات";

                    foreach (var punch in punches)
                    {
                        currentRow++;
                        worksheet.Cell(currentRow, 1).Value = punch.EmpCode;
                        worksheet.Cell(currentRow, 2).Value = punch.EmpName;
                        worksheet.Cell(currentRow, 3).Value = punch.SccNo;
                        worksheet.Cell(currentRow, 4).Value = punch.WorkDay?.ToString("dd/MM/yyyy") ?? "-";
                        worksheet.Cell(currentRow, 5).Value = punch.EnterTime?.ToString("HH:mm:ss") ?? "-";
                        worksheet.Cell(currentRow, 6).Value = punch.OutTime?.ToString("HH:mm:ss") ?? "-";
                        worksheet.Cell(currentRow, 7).Value = punch.WorkHours;
                        worksheet.Cell(currentRow, 8).Value = punch.TerminalAlias;
                        worksheet.Cell(currentRow, 9).Value = punch.Note;

                        // Alternating row colors
                        if (currentRow % 2 == 0)
                            worksheet.Row(currentRow).Style.Fill.BackgroundColor = XLColor.FromHtml("#f8f9fa");
                    }

                    // Manual column widths to avoid System.Drawing.Common issues
                    worksheet.Column(1).Width = 15; // رقم الموظف
                    worksheet.Column(2).Width = 30; // اسم الموظف
                    worksheet.Column(3).Width = 15; // الرقم العام
                    worksheet.Column(4).Width = 15; // تاريخ اليوم
                    worksheet.Column(5).Width = 12; // وقت الحضور
                    worksheet.Column(6).Width = 12; // وقت الانصراف
                    worksheet.Column(7).Width = 12; // ساعات العمل
                    worksheet.Column(8).Width = 20; // اسم الجهاز
                    worksheet.Column(9).Width = 40; // الملاحظات

                    worksheet.RightToLeft = true; // RTL for Arabic

                    using (var stream = new MemoryStream())
                    {
                        _logger.LogInformation("ExportToExcel: Saving workbook to stream...");
                        workbook.SaveAs(stream);
                        _logger.LogInformation("ExportToExcel: Workbook saved. Stream size: {Size} bytes", stream.Length);
                        var content = stream.ToArray();
                        string fileName = $"Employee_Punches_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting employee punches to Excel.");
                return StatusCode(500, "حدث خطأ أثناء التصدير: " + ex.Message);
            }
        }

        private async Task<List<EmpPunchViewModel>> FetchPunchesFromSp(EmpPunchesSearchModel searchModel)
        {
            var results = new List<EmpPunchViewModel>();
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var command = new OracleCommand("GET_EMP_PUNCHES", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    
                    // Flexible date parsing
                    string[] formats = { "dd/MM/yyyy", "MM/dd/yyyy", "yyyy-MM-dd" };
                    if (!DateTime.TryParseExact(searchModel.FromDate, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fromDate))
                    {
                        throw new Exception($"تنسيق تاريخ البدء غير صحيح: {searchModel.FromDate}");
                    }
                    if (!DateTime.TryParseExact(searchModel.ToDate, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime toDate))
                    {
                        throw new Exception($"تنسيق تاريخ النهاية غير صحيح: {searchModel.ToDate}");
                    }

                    command.Parameters.Add("p_day1", OracleDbType.Date).Value = fromDate;
                    command.Parameters.Add("p_day2", OracleDbType.Date).Value = toDate;
                    command.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            results.Add(new EmpPunchViewModel
                            {
                                EmpCode = reader["EMP_CODE"]?.ToString(),
                                EmpName = reader["PPI_ANAME"]?.ToString(),
                                SccNo = reader["PPI_SCC_NO"]?.ToString(),
                                WorkDay = reader["work_day"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["work_day"]),
                                EnterTime = reader["enter_time"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["enter_time"]),
                                OutTime = reader["out_time"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["out_time"]),
                                WorkHours = reader["work_hours"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["work_hours"]),
                                TerminalAlias = reader["TERMINAL_ALIAS"]?.ToString(),
                                Note = reader["PPI_NOTE"]?.ToString()
                            });
                        }
                    }
                }
            }
            return results;
        }
    }
}
