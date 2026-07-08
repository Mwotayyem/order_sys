using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MCE_Electronic_Orders.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    // شاشة رفع مواد الاقساط — نسخة dev (بروسيجرات فقط، لا SELECT/LINQ داخل الكود).
    [Authorize(Roles = "admin,upload_installment_items")]
    public class ContractUploadController : Controller
    {
        private readonly string _conn;

        public ContractUploadController(IConfiguration cfg)
        {
            _conn = cfg.GetConnectionString("DefaultConnection");
        }

        public IActionResult Index()
        {
            return View();
        }

        // قائمة الاتفاقيات للقائمة المنسدلة — البروسيجر الجاهزة في المشروع COMMDIV.SP_GET_AGREEMENTS_LOOKUP
        // (نفس البروسيجر المستخدمة في شاشات التحليل: AgreementAnalysis / AgrMarkets ... إلخ)
        // ترجع عمودين: [0] رقم الاتفاقية ، [1] اسم الشركة. والعرض = "رقم - اسم الشركة".
        [HttpGet]
        public async Task<IActionResult> GetAgreements()
        {
            var list = new List<AgreementDdlItem>();
            try
            {
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();

                using var cmd = new OracleCommand("COMMDIV.SP_GET_AGREEMENTS_LOOKUP", con)
                {
                    CommandType = CommandType.StoredProcedure
                };
                cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    var no = rdr.IsDBNull(0) ? null : rdr.GetValue(0)?.ToString();
                    var name = rdr.FieldCount > 1 && !rdr.IsDBNull(1) ? rdr.GetValue(1)?.ToString() : null;
                    if (string.IsNullOrWhiteSpace(no)) continue;
                    list.Add(new AgreementDdlItem
                    {
                        AgrmntNo = no.Trim(),
                        CompName = name,
                        DisplayText = string.IsNullOrWhiteSpace(name) ? no.Trim() : $"{no.Trim()} - {name}"
                    });
                }
                rdr.Close();

                return Json(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message, data = list });
            }
        }

        // الحفظ الجماعي — COMMDIV.SP_SAVE_ITEMS_BULK_DEV (تحقق + إدخال all-or-nothing)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveBulk([FromBody] ContractUploadSaveRequest req)
        {
            var res = new ContractUploadSaveResult();

            if (req == null || string.IsNullOrWhiteSpace(req.AgrmntNo))
            {
                res.Success = false;
                res.Result = 0;
                res.Message = "يجب اختيار الاتفاقية أولاً";
                return Json(res);
            }

            if (req.Items == null || req.Items.Count == 0)
            {
                res.Success = false;
                res.Result = 0;
                res.Message = "لا توجد مواد للرفع";
                return Json(res);
            }

            // تسلسل المواد إلى JSON بمفاتيح camelCase (mainGroup, fullName ...) لتطابق
            // مسارات JSON_TABLE في البروسيجر. بدون الـ resolver يُنتج Newtonsoft أسماء PascalCase فلا تتطابق.
            var itemsJson = JsonConvert.SerializeObject(req.Items, new JsonSerializerSettings
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver()
            });

            try
            {
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();

                using var cmd = new OracleCommand("COMMDIV.SP_SAVE_ITEMS_BULK_DEV", con)
                {
                    BindByName = true,
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.Add("p_items_json", OracleDbType.Clob).Value = itemsJson;
                cmd.Parameters.Add("p_agrmnt_no", OracleDbType.Varchar2, 40).Value = req.AgrmntNo.Trim();
                cmd.Parameters.Add("p_tran_user", OracleDbType.Int32).Value = GetUserId();
                cmd.Parameters.Add("p_err_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                var pSaved = cmd.Parameters.Add("p_saved_cnt", OracleDbType.Int32);
                pSaved.Direction = ParameterDirection.Output;
                var pResult = cmd.Parameters.Add("p_result", OracleDbType.Int32);
                pResult.Direction = ParameterDirection.Output;
                var pMsg = cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000);
                pMsg.Direction = ParameterDirection.Output;

                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    res.Errors.Add(new ContractUploadError
                    {
                        RowNo = ToNullableInt(rdr, "ROW_NO"),
                        ItemCode = Str(rdr, "ITEM_CODE"),
                        FullName = Str(rdr, "FULL_NAME"),
                        ErrMsg = Str(rdr, "ERR_MSG")
                    });
                }
                rdr.Close();

                res.Result = ToInt(pResult.Value);
                res.SavedCount = ToInt(pSaved.Value);
                res.Message = OraStr(pMsg.Value);
                res.Success = res.Result == 1;

                return Json(res);
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Result = -1;
                res.Message = ex.Message;
                return Json(res);
            }
        }

        // ===== أدوات مساعدة =====
        private int GetUserId()
        {
            // استدعاء صريح لامتداد الجلسة لتفادي تعارض الاسم مع System.Data.DataReaderExtensions.GetInt32
            var sessionUserId = Microsoft.AspNetCore.Http.SessionExtensions.GetInt32(HttpContext.Session, "UserId");
            if (sessionUserId.HasValue)
                return sessionUserId.Value;

            var userId = User.FindFirst("UserId")?.Value;
            return int.TryParse(userId, out var parsed) ? parsed : 1;
        }

        private static string Str(IDataRecord rdr, string col)
        {
            var i = rdr.GetOrdinal(col);
            return rdr.IsDBNull(i) ? null : rdr.GetValue(i)?.ToString();
        }

        private static int? ToNullableInt(IDataRecord rdr, string col)
        {
            var i = rdr.GetOrdinal(col);
            if (rdr.IsDBNull(i)) return null;
            return int.TryParse(rdr.GetValue(i).ToString(), out var v) ? v : (int?)null;
        }

        private static int ToInt(object value)
        {
            if (value == null || value == DBNull.Value) return 0;
            if (value is OracleDecimal od) return od.IsNull ? 0 : od.ToInt32();
            return int.TryParse(value.ToString(), out var v) ? v : 0;
        }

        private static string OraStr(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            if (value is OracleString os) return os.IsNull ? null : os.Value;
            return value.ToString();
        }
    }
}
