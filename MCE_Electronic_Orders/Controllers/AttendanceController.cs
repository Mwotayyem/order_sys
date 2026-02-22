using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class AttendanceController : Controller
    {
        private readonly IConfiguration _configuration;

        public AttendanceController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection");
        }

        public async Task<IActionResult> Index()
        {
            var model = await GetAttendanceData(null, null, DateTime.Today);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Search(int? empCode, string militaryNo, DateTime? searchDate)
        {
            var model = await GetAttendanceData(empCode, militaryNo, searchDate);
            return PartialView("_AttendanceTable", model);
        }

        [HttpPost]
        public async Task<JsonResult> UpdatePunchTime(int id, string punchTime)
        {
            try
            {
                if (!DateTime.TryParse(punchTime, out DateTime parsedTime))
                {
                    return Json(new { success = false, message = "تنسيق التاريخ غير صحيح" });
                }

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();
                    var query = "UPDATE ATT.ICLOCK_TRANSACTION SET PUNCH_TIME = :punchTime WHERE ID = :id";
                    using (var cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("punchTime", OracleDbType.Date)).Value = parsedTime;
                        cmd.Parameters.Add(new OracleParameter("id", OracleDbType.Int32)).Value = id;
                        
                        int rows = await cmd.ExecuteNonQueryAsync();
                        if (rows > 0)
                            return Json(new { success = true, message = "تم التعديل بنجاح" });
                        else
                            return Json(new { success = false, message = "لم يتم العثور على السجل" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
            }
        }

        private async Task<List<AttendanceViewModel>> GetAttendanceData(int? empCode, string militaryNo, DateTime? searchDate)
        {
            var list = new List<AttendanceViewModel>();
            using (var conn = new OracleConnection(GetConnectionString()))
            {
                await conn.OpenAsync();
                
                string query = @"
                    SELECT 
                        T.ID, 
                        T.EMP_CODE, 
                        P.PPI_NEW_EMP_NO, 
                        T.PUNCH_TIME, 
                        T.TERMINAL_ALIAS
                    FROM 
                        ATT.ICLOCK_TRANSACTION T
                    LEFT JOIN 
                        EISPAY.PAY_PERSONNEL_INFO P ON T.EMP_CODE = P.PPI_EMP_NO
                    WHERE 1=1";

                if (empCode.HasValue)
                    query += " AND T.EMP_CODE = :empCode";
                
                if (!string.IsNullOrEmpty(militaryNo))
                    query += " AND P.PPI_NEW_EMP_NO = :militaryNo";

                if (searchDate.HasValue)
                    query += " AND TRUNC(T.PUNCH_TIME) = TRUNC(:searchDate)";
                else if (!empCode.HasValue && string.IsNullOrEmpty(militaryNo))
                    query += " AND TRUNC(T.PUNCH_TIME) = TRUNC(SYSDATE)";

                query += " ORDER BY T.PUNCH_TIME DESC";

                using (var cmd = new OracleCommand(query, conn))
                {
                    if (empCode.HasValue)
                        cmd.Parameters.Add(new OracleParameter("empCode", OracleDbType.Int32)).Value = empCode.Value;
                    
                    if (!string.IsNullOrEmpty(militaryNo))
                        cmd.Parameters.Add(new OracleParameter("militaryNo", OracleDbType.Varchar2)).Value = militaryNo;

                    if (searchDate.HasValue)
                        cmd.Parameters.Add(new OracleParameter("searchDate", OracleDbType.Date)).Value = searchDate.Value;

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            list.Add(new AttendanceViewModel
                            {
                                Id = Convert.ToInt32(reader["ID"]),
                                EmpCode = Convert.ToInt32(reader["EMP_CODE"]),
                                MilitaryNo = reader["PPI_NEW_EMP_NO"]?.ToString(),
                                PunchTime = Convert.ToDateTime(reader["PUNCH_TIME"]),
                                TerminalAlias = reader["TERMINAL_ALIAS"]?.ToString()
                            });
                        }
                    }
                }
            }
            return list;
        }
    }
}
