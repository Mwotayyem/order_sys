using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;

namespace MCE_Electronic_Orders.Controllers
{
    /// <summary>
    /// كنترولر مستقل لعرض صور الفحص المخبري فقط (قراءة).
    /// [Authorize] بلا أدوار = متاح لأي مستخدم مسجّل دخول، دون فتح أي شاشة من
    /// MarketBranchHds. سبب الفصل: أكشنات الصور كانت داخل MarketBranchHdsController
    /// المقيّد بأدوار على مستوى الكلاس، فمستخدمو شاشة الاعتماد (approved_docs/store/
    /// AdminPrintSearch/print_committee_report) كانوا يُرفضون عند "استعلام عن الفحص".
    /// نقلها هنا يفصل رؤية الصورة عن صلاحيات شاشات المخزن/المعاينة.
    /// </summary>
    [Authorize]
    public class LabImagesController : Controller
    {
        private readonly IConfiguration _configuration;

        public LabImagesController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string ConnStr => _configuration.GetConnectionString("DefaultConnection");

        // صورة الفحص المفردة القديمة (LAP_DOCU) بالـ SEQ
        [HttpGet]
        public IActionResult GetLabDocument(long seq)
        {
            try
            {
                using (var conn = new OracleConnection(ConnStr))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "COMMDIV.SP_GET_LAP_DOCU";
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add(new OracleParameter("P_SEQ", OracleDbType.Decimal) { Value = seq });
                        var outBlobParam = new OracleParameter("P_LAP_DOCU", OracleDbType.Blob) { Direction = ParameterDirection.Output };
                        cmd.Parameters.Add(outBlobParam);
                        cmd.ExecuteNonQuery();

                        if (outBlobParam.Value != null && outBlobParam.Value != DBNull.Value)
                        {
                            var blob = (Oracle.ManagedDataAccess.Types.OracleBlob)outBlobParam.Value;
                            if (!blob.IsNull && blob.Length > 0)
                            {
                                Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
                                Response.Headers["Pragma"] = "no-cache";
                                Response.Headers["Expires"] = "0";
                                return File(blob.Value, "image/jpeg");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error loading image: " + ex.Message);
            }
            return NotFound("لا يوجد وثيقة فحص");
        }

        // صورة واحدة من الصور المتعددة بالمعرّف IMG_ID
        [HttpGet]
        public async Task<IActionResult> GetLabImageById(long imgId)
        {
            try
            {
                using (var conn = new OracleConnection(ConnStr))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand("COMMDIV.SP_GET_LAB_IMAGE_BY_ID", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add(new OracleParameter("P_IMG_ID", OracleDbType.Decimal) { Value = imgId });
                        var outBlob = new OracleParameter("P_LAP_DOCU", OracleDbType.Blob) { Direction = ParameterDirection.Output };
                        cmd.Parameters.Add(outBlob);
                        await cmd.ExecuteNonQueryAsync();
                        if (outBlob.Value != null && outBlob.Value != DBNull.Value)
                        {
                            var blob = (Oracle.ManagedDataAccess.Types.OracleBlob)outBlob.Value;
                            if (!blob.IsNull && blob.Length > 0)
                            {
                                Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
                                return File(blob.Value, "image/jpeg");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error loading image: " + ex.Message);
            }
            return NotFound("لا توجد صورة");
        }

        // معرض كل صور سطر معيّن (SEQ)
        [HttpGet]
        public async Task<IActionResult> LabImagesGallery(long seq)
        {
            var imgUrls = new List<string>();
            try
            {
                using (var conn = new OracleConnection(ConnStr))
                {
                    await conn.OpenAsync();

                    using (var cmdOld = conn.CreateCommand())
                    {
                        cmdOld.CommandText = "SELECT CASE WHEN LAP_DOCU IS NULL THEN 0 ELSE 1 END FROM COMMDIV.STORE_CHECK_ITEMS_DTL WHERE SEQ = :p_seq";
                        cmdOld.BindByName = true;
                        cmdOld.Parameters.Add(new OracleParameter("p_seq", OracleDbType.Decimal) { Value = seq });
                        var hasOld = await cmdOld.ExecuteScalarAsync();
                        if (hasOld != null && hasOld != DBNull.Value && Convert.ToInt32(hasOld) == 1)
                            imgUrls.Add($"/LabImages/GetLabDocument?seq={seq}&_={DateTime.Now.Ticks}");
                    }

                    using (var cmd = new OracleCommand("COMMDIV.SP_GET_LAB_IMAGES", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add(new OracleParameter("P_SEQ", OracleDbType.Decimal) { Value = seq });
                        var cur = new OracleParameter("P_CURSOR", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                        cmd.Parameters.Add(cur);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                long imgId = Convert.ToInt64(reader["IMG_ID"]);
                                imgUrls.Add($"/LabImages/GetLabImageById?imgId={imgId}&_={DateTime.Now.Ticks}");
                            }
                        }
                    }
                }
                return Content(BuildLabGalleryHtml(imgUrls, $"السطر رقم {seq}"), "text/html");
            }
            catch (Exception ex)
            {
                return Content($"<html dir='rtl'><body><h3 style='color:red'>خطأ: {ex.Message}</h3></body></html>", "text/html");
            }
        }

        // معرض كل صور مادة معيّنة (ITEMNO) — يختار أحدث SEQ يملك LAP_DOCU لنفس المادة
        [HttpGet]
        public async Task<IActionResult> LabImagesGalleryByItem(string itemNo)
        {
            var imgUrls = new List<string>();
            try
            {
                using (var conn = new OracleConnection(ConnStr))
                {
                    await conn.OpenAsync();

                    long seq = 0;
                    using (var cmdSeq = conn.CreateCommand())
                    {
                        cmdSeq.CommandText = "SELECT MAX(SEQ) FROM COMMDIV.STORE_CHECK_ITEMS_DTL WHERE ITEMNO = :p_item AND LAP_DOCU IS NOT NULL";
                        cmdSeq.BindByName = true;
                        cmdSeq.Parameters.Add(new OracleParameter("p_item", OracleDbType.Varchar2) { Value = itemNo });
                        var v = await cmdSeq.ExecuteScalarAsync();
                        if (v != null && v != DBNull.Value)
                            seq = Convert.ToInt64(v.ToString());
                    }

                    if (seq > 0)
                    {
                        imgUrls.Add($"/LabImages/GetLabDocument?seq={seq}&_={DateTime.Now.Ticks}");

                        using (var cmd = new OracleCommand("COMMDIV.SP_GET_LAB_IMAGES", conn))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.Parameters.Add(new OracleParameter("P_SEQ", OracleDbType.Decimal) { Value = seq });
                            var cur = new OracleParameter("P_CURSOR", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                            cmd.Parameters.Add(cur);
                            using (var reader = await cmd.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    long imgId = Convert.ToInt64(reader["IMG_ID"]);
                                    imgUrls.Add($"/LabImages/GetLabImageById?imgId={imgId}&_={DateTime.Now.Ticks}");
                                }
                            }
                        }
                    }
                }
                return Content(BuildLabGalleryHtml(imgUrls, $"المادة رقم {itemNo}"), "text/html");
            }
            catch (Exception ex)
            {
                return Content($"<html dir='rtl'><body><h3 style='color:red'>خطأ: {ex.Message}</h3></body></html>", "text/html");
            }
        }

        private string BuildLabGalleryHtml(List<string> imgUrls, string title)
        {
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html lang='ar' dir='rtl'><head><meta charset='utf-8'><title>صور الفحص المخبري</title>");
            sb.Append("<style>body{font-family:Arial;background:#f5f5f5;margin:0;padding:16px;} h3{text-align:center;color:#2c3e50;} ");
            sb.Append(".grid{display:flex;flex-wrap:wrap;gap:14px;justify-content:center;} ");
            sb.Append(".card{background:#fff;border:1px solid #dee2e6;border-radius:10px;padding:8px;box-shadow:0 2px 6px rgba(0,0,0,.08);} ");
            sb.Append(".card img{max-width:320px;max-height:380px;display:block;border-radius:6px;cursor:zoom-in;} ");
            sb.Append(".card .n{text-align:center;color:#6c757d;font-size:13px;margin-top:6px;} ");
            sb.Append(".empty{text-align:center;color:#888;padding:40px;font-size:16px;}</style></head><body>");
            sb.Append($"<h3>صور الفحص المخبري — {title} ({imgUrls.Count} صورة)</h3>");

            if (imgUrls.Count == 0)
            {
                sb.Append("<div class='empty'>لا توجد صور فحص مخبري</div>");
            }
            else
            {
                sb.Append("<div class='grid'>");
                int i = 1;
                foreach (var u in imgUrls)
                {
                    sb.Append($"<div class='card'><a href='{u}' target='_blank'><img src='{u}' /></a><div class='n'>صورة {i}</div></div>");
                    i++;
                }
                sb.Append("</div>");
            }
            sb.Append("</body></html>");
            return sb.ToString();
        }
    }
}
