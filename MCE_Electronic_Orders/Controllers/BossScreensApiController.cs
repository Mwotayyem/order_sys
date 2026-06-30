using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Data;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    // Controller يوفر بيانات عامة لشاشات المدير (مشترك بين كل شاشاتهم)
    [Authorize(Roles = "boss_screens,admin")]
    public class BossScreensApiController : Controller
    {
        private readonly string _conn;

        public BossScreensApiController(IConfiguration cfg)
        {
            _conn = cfg.GetConnectionString("DefaultConnection");
        }

        /// <summary>
        /// يستدعي GET_LAST_UPDATE_DATE ويُعيد نص التحديث كـ JSON
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetLastUpdateDate()
        {
            try
            {
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();

                using var cmd = new OracleCommand("COMMDIV.GET_LAST_UPDATE_DATE", con)
                {
                    BindByName = true,
                    CommandType = CommandType.StoredProcedure
                };

                var pDate = cmd.Parameters.Add("P_REFRESH_DATE", OracleDbType.Varchar2, 200);
                pDate.Direction = ParameterDirection.Output;

                await cmd.ExecuteNonQueryAsync();

                var text = pDate.Value?.ToString() ?? "لا توجد بيانات";
                return Json(new { success = true, text });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, text = "تعذّر جلب تاريخ التحديث", error = ex.Message });
            }
        }
    }
}
