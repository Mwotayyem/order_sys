using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MCE_Electronic_Orders.Models;
using Oracle.ManagedDataAccess.Client;


namespace MCE_Electronic_Orders.Controllers
{
    [Route("EntryDocument")]
    public class EntryDocumentController : Controller
    {
        private readonly string _connectionString;
        private readonly ModelContext _context;

        public EntryDocumentController(IConfiguration configuration, ModelContext context)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet("DocumentList")]
        public IActionResult DocumentList()
        {
            return View();
        }

        [HttpGet("Inquiry")]
        [Authorize(Roles = "entry_document_inquiry,admin")]
        public IActionResult Inquiry()
        {
            return View();
        }

        /// <summary>
        /// عرض نموذج معاينة البضاعة — نفس Goods_Inspection_Form — بناءً على رقم المادة ورقم المستند
        /// </summary>
        [HttpGet("InspectItem")]
        public async Task<IActionResult> InspectItem(string itemNum, int docNum, string returnUrl = null)
        {
            try
            {
                var header = new List<VStoreCheckItem>();

                using (var conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    // استدعاء البروسيجر الجديد المخصص الذي يربط المستند بالمعاينة ويجلب جميع البيانات
                    using (var cmd = new OracleCommand("COMMDIV.SP_GET_REPORT_ITEMS_DOC", conn))
                    {
                        cmd.CommandType = System.Data.CommandType.StoredProcedure;
                        cmd.BindByName = true;
                        cmd.Parameters.Add(new OracleParameter("P_ITEM_NUM", OracleDbType.Varchar2) { Value = itemNum });
                        cmd.Parameters.Add(new OracleParameter("P_CURSOR", OracleDbType.RefCursor) { Direction = System.Data.ParameterDirection.Output });
                        cmd.Parameters.Add(new OracleParameter("P_DOC_NUM", OracleDbType.Decimal) { Value = docNum });

                        using var reader = await cmd.ExecuteReaderAsync();
                        while (await reader.ReadAsync())
                        {
                            var item = new VStoreCheckItem();
                            item.CapturenoH = reader["CAPTURENO_H"] != DBNull.Value ? Convert.ToDecimal(reader["CAPTURENO_H"]) : 0;
                            item.Itemno = reader["ITEMNO"] != DBNull.Value ? reader["ITEMNO"].ToString().Trim() : null;
                            item.BatchNoH = reader["BATCH_NO_H"] != DBNull.Value ? reader["BATCH_NO_H"].ToString().Trim() : null;
                            item.SeqD = reader["SEQ_D"] != DBNull.Value ? Convert.ToDecimal(reader["SEQ_D"]) : null;
                            item.Barcode = reader["BARCODE"] != DBNull.Value ? reader["BARCODE"].ToString().Trim() : null;
                            item.Aggno = reader["AGGNO"] != DBNull.Value ? Convert.ToDecimal(reader["AGGNO"]) : null;
                            item.Compname = reader["COMPNAME"] != DBNull.Value ? reader["COMPNAME"].ToString().Trim() : null;
                            item.StoreId = reader["STORE_ID"] != DBNull.Value ? Convert.ToDecimal(reader["STORE_ID"]) : null;
                            item.CaretedDateCd = reader["CARETED_DATE_CD"] != DBNull.Value ? Convert.ToDateTime(reader["CARETED_DATE_CD"]) : null;
                            item.FullName = reader["FULL_NAME"] != DBNull.Value ? reader["FULL_NAME"].ToString().Trim() : null;
                            item.Country = reader["COUNTRY"] != DBNull.Value ? reader["COUNTRY"].ToString().Trim() : null;
                            item.CheckQty = reader["CHECK_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["CHECK_QTY"]) : null;
                            item.StartDateCd = reader["START_DATE_CD"] != DBNull.Value ? Convert.ToDateTime(reader["START_DATE_CD"]) : null;
                            item.EndDateCd = reader["END_DATE_CD"] != DBNull.Value ? Convert.ToDateTime(reader["END_DATE_CD"]) : null;
                            item.VolumeCapicity = reader["VOLUME_CAPICITY"] != DBNull.Value ? Convert.ToDecimal(reader["VOLUME_CAPICITY"]) : 0;
                            item.VolumeUnit = reader["VOLUME_UNIT"] != DBNull.Value ? reader["VOLUME_UNIT"].ToString().Trim() : null;
                            item.BrandName = reader["BRAND_NAME"] != DBNull.Value ? reader["BRAND_NAME"].ToString().Trim() : null;
                            item.CheckNotes = reader["CHECK_NOTES"] != DBNull.Value ? reader["CHECK_NOTES"].ToString().Trim() : null;
                            item.CreatedUserCd = reader["CREATED_USER_CD"] != DBNull.Value ? reader["CREATED_USER_CD"].ToString().Trim() : null;
                            item.CostPrice = reader["COST_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["COST_PRICE"]) : null;
                            item.Itemqty = reader["ITEMQTY"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMQTY"]) : null;
                            item.ProvenanceCountry = reader["PROVENANCE_COUNTRY"] != DBNull.Value ? reader["PROVENANCE_COUNTRY"].ToString().Trim() : null;
                            item.AgrmntNo = reader["AGRMNT_NO"] != DBNull.Value ? reader["AGRMNT_NO"].ToString().Trim() : null;

                            string compName1 = reader["COMP_NAME"] != DBNull.Value ? reader["COMP_NAME"].ToString().Trim() : null;
                            DateTime? agrmntEndDate = reader["AGRMNT_END_DATE"] != DBNull.Value ? Convert.ToDateTime(reader["AGRMNT_END_DATE"]) : null;

                            item.CommdivData = new CommdivView
                            {
                                ItemCode = item.Itemno,
                                Barcode = item.Barcode,
                                CompName = compName1 ?? item.Compname,
                                AgrmntEndDate = agrmntEndDate
                            };

                            header.Add(item);
                        }
                    }
                }

                // إزالة التكرار من النتائج بنفس طريقة شاشة التقارير
                header = header.GroupBy(x => new { x.Itemno, x.BatchNoH, x.CapturenoH }).Select(g => g.First()).ToList();

                // ملاحظة: كل بيانات الاتفاقية (AGRMNT_END_DATE, COMP_NAME) وتفاصيل الفحص
                // (START_DATE_CD, END_DATE_CD, CHECK_QTY, CHECK_NOTES) يملؤها البروسيجر
                // COMMDIV.SP_GET_REPORT_ITEMS_DOC مباشرة أعلاه — فلا حاجة لأي LINQ إضافي.
                // (كان LINQ على CommdivViews يختار أحدث اتفاقية من الفيو فيعطي رقم اتفاقية
                //  قد يخالف اتفاقية المعاينة الحقيقية H.AGGNO؛ البروسيجر يعطيها صحيحة.)

                // تمرير مسار الرجوع لكي يرجع إلى نفس الشاشة
                ViewBag.ReturnUrl = !string.IsNullOrEmpty(returnUrl) ? returnUrl : Url.Action("DocumentList", "EntryDocument");

                return View("~/Views/Reports/Goods_Inspection_Form.cshtml",
                    new VStoreCheckItem { View_Collection = header });
            }
            catch (Exception ex)
            {
                ViewBag.DiagLog = ex.Message;
                return View("~/Views/Reports/Goods_Inspection_Form.cshtml",
                    new VStoreCheckItem { View_Collection = Enumerable.Empty<VStoreCheckItem>() });
            }
        }

        /// <summary>
        /// التحقق من وجود بيانات معاينة قبل الانتقال للشاشة
        /// </summary>
        [HttpGet("CheckInspectionExists")]
        public async Task<IActionResult> CheckInspectionExists(string itemNum, int docNum = 0)
        {
            try
            {
                using (var conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand("COMMDIV.SP_GET_REPORT_ITEMS_DOC", conn))
                    {
                        cmd.CommandType = System.Data.CommandType.StoredProcedure;
                        cmd.BindByName = true;
                        cmd.Parameters.Add(new OracleParameter("P_ITEM_NUM", OracleDbType.Varchar2) { Value = itemNum });
                        cmd.Parameters.Add(new OracleParameter("P_CURSOR", OracleDbType.RefCursor) { Direction = System.Data.ParameterDirection.Output });
                        cmd.Parameters.Add(new OracleParameter("P_DOC_NUM", OracleDbType.Decimal) { Value = docNum > 0 ? (object)docNum : DBNull.Value });

                        using var reader = await cmd.ExecuteReaderAsync();
                        while (await reader.ReadAsync())
                        {
                            // ✅ لا يكفي أن يوجد سجل — يجب أن يحتوي على تواريخ فعلية
                            var startDate = reader["START_DATE_CD"] != DBNull.Value ? reader["START_DATE_CD"] : null;
                            var endDate   = reader["END_DATE_CD"]   != DBNull.Value ? reader["END_DATE_CD"]   : null;
                            if (startDate != null && endDate != null)
                            {
                                return Json(new { exists = true });
                            }
                        }
                    }
                }
                return Json(new { exists = false });
            }
            catch (Exception ex)
            {
                return Json(new { exists = false, error = ex.Message });
            }
        }



        /// <summary>
        /// جلب قائمة الشركات الموردة من COMMDIV.SP_GET_COMPANIES_LOOKUP
        /// </summary>
        [HttpGet("GetCompanies")]
        public async Task<IActionResult> GetCompanies()
        {
            var result = new List<object>();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("COMMDIV.SP_GET_COMPANIES_LOOKUP", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new
                    {
                        compName = !reader.IsDBNull(0) ? reader.GetValue(0).ToString() : "",
                        compCode = !reader.IsDBNull(1) ? reader.GetValue(1).ToString() : ""
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }

            return Json(result);
        }

        /// <summary>
        /// جلب قائمة المستودعات من COMMDIV.SP_GET_MCE_STORES_ALL
        /// </summary>
        [HttpGet("GetStores")]
        public async Task<IActionResult> GetStores()
        {
            var result = new List<object>();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("COMMDIV.SP_GET_MCE_STORES_ALL", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new
                    {
                        storeNo = !reader.IsDBNull(0) ? reader.GetValue(0).ToString() : "",
                        storeDesc = !reader.IsDBNull(1) ? reader.GetValue(1).ToString() : ""
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }

            return Json(result);
        }

        /// <summary>
        /// تنفيذ بروسيجر ARMYINV.GET_HIST_TRAN_SUMMARY1 لجلب حركات المستودع
        /// </summary>
        [HttpGet("QueryHistTran")]
        public async Task<IActionResult> QueryHistTran(string dateFrom, string dateTo, int store, int company, int unit = 0)
        {
            var result = new List<HistTranQueryRow>();
            try
            {
                if (!DateTime.TryParse(dateFrom, out var dtFrom) || !DateTime.TryParse(dateTo, out var dtTo))
                {
                    return Json(new { error = "تنسيق التاريخ غير صحيح." });
                }

                if (dtFrom.Month != dtTo.Month || dtFrom.Year != dtTo.Year)
                {
                    return Json(new { error = "يجب أن يكون تاريخ 'من' و 'إلى' في نفس الشهر والسنة." });
                }

                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.GET_HIST_TRAN_SUMMARY1", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.BindByName = true; // ربط بالاسم لضمان تمرير كل بارامتر لموضعه الصحيح

                cmd.Parameters.Add("p_date_from", OracleDbType.Date).Value = dtFrom;
                cmd.Parameters.Add("p_date_to", OracleDbType.Date).Value = dtTo.AddDays(1);
                cmd.Parameters.Add("p_store", OracleDbType.Decimal).Value = store;
                cmd.Parameters.Add("p_company", OracleDbType.Decimal).Value = company;
                cmd.Parameters.Add("p_unit", OracleDbType.Decimal).Value = (unit == 1 ? 1 : 0); // خاص للعقبة (وحدة 507)
                cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new HistTranQueryRow
                    {
                        HisUnit = SafeStr(reader, 0),
                        HisVoucher = SafeStr(reader, 1),
                        HisStno = SafeStr(reader, 2),
                        ItemDesc = SafeStr(reader, 3),
                        HisPrice = SafeDec(reader, 4),
                        HisQty = SafeDec(reader, 5),
                        HisLabqt = SafeDec(reader, 6),
                        HisEnterDate = SafeDate(reader, 7),
                        DocType = SafeStr(reader, 8),
                        AgrmntNo = SafeStr(reader, 9),
                        CountryDesc = SafeStr(reader, 10),
                        ItemSaleTax = SafeDec(reader, 11),
                        NetValue = SafeDec(reader, 12),
                        NetValueAfterTax = SafeDec(reader, 13),
                        TaxAmount = SafeDec(reader, 14)
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message + " | " + ex.StackTrace });
            }

            return Json(result);
        }

        /// <summary>
        /// حفظ البيانات عبر بروسيجرات ARMYINV.SP_GET_NEXT_DOC_NUM, SP_INSERT_ENTRY_DOCUMENT, SP_INSERT_DOC_ITEM
        /// </summary>
        [HttpPost("SaveDocument")]
        public async Task<IActionResult> SaveDocument([FromBody] SaveEntryDocumentRequest request)
        {
            if (request == null)
            {
                // فشل تحويل JSON إلى الكائن (قيمة رقمية غير صالحة/null في حقل غير nullable، أو جسم فارغ).
                // نعرض أخطاء ModelState الفعلية لتحديد الحقل المسبِّب بدل رسالة غامضة.
                var bindErrors = ModelState
                    .Where(kv => kv.Value.Errors.Count > 0)
                    .Select(kv => $"{kv.Key}: {string.Join(" ; ", kv.Value.Errors.Select(e => e.ErrorMessage))}")
                    .ToList();

                var detail = bindErrors.Count > 0
                    ? "تعذّر قراءة البيانات المرسلة. الحقول المرفوضة: " + string.Join(" | ", bindErrors)
                    : "البيانات المرسلة فارغة";

                return BadRequest(new { success = false, error = detail });
            }

            if (request.BillNum <= 0)
                return BadRequest(new { success = false, error = "الرجاء إدخال رقم الفاتورة" });

            if (request.Rows == null || request.Rows.Count == 0)
                return BadRequest(new { success = false, error = "لا توجد بيانات لحفظها. الرجاء تنفيذ الاستعلام أولاً" });

            try
            {
                string userName = HttpContext.User.Identity.Name ?? "Unknown";

                if (!DateTime.TryParse(request.DocDate, out var docDate))
                    docDate = DateTime.Now;

                // SER = MM/YYYY string (e.g. '04/2026') from the selected query month
                string serValue = request.SarfDate ?? DateTime.Now.ToString("MM/yyyy");
                // If it comes as YYYY-MM format, convert it to MM/YYYY
                if (!string.IsNullOrEmpty(serValue) && serValue.Contains("-") && serValue.Length == 7)
                {
                    var parts = serValue.Split('-');
                    serValue = parts[1] + "/" + parts[0]; // MM/YYYY
                }

                byte[] billImageBytes = null;
                if (!string.IsNullOrWhiteSpace(request.BillImageBase64))
                {
                    var base64Image = request.BillImageBase64.Trim();
                    var commaIndex = base64Image.IndexOf(',');
                    if (commaIndex >= 0)
                        base64Image = base64Image.Substring(commaIndex + 1);

                    try
                    {
                        billImageBytes = Convert.FromBase64String(base64Image);
                    }
                    catch
                    {
                        return BadRequest(new { success = false, error = "صورة الفاتورة غير صالحة" });
                    }

                    if (billImageBytes.Length > 10 * 1024 * 1024)
                        return BadRequest(new { success = false, error = "حجم صورة الفاتورة يجب أن لا يتجاوز 10MB" });
                }

                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                using var transaction = conn.BeginTransaction();

                try
                {
                    // 1) الحصول على رقم المستند التالي عبر بروسيجر SP_GET_NEXT_DOC_NUM
                    int docNum;
                    using (var cmdNext = new OracleCommand("ARMYINV.SP_GET_NEXT_DOC_NUM", conn))
                    {
                        cmdNext.CommandType = CommandType.StoredProcedure;
                        var pNextNum = cmdNext.Parameters.Add("P_NEXT_NUM", OracleDbType.Decimal);
                        pNextNum.Direction = ParameterDirection.Output;
                        await cmdNext.ExecuteNonQueryAsync();
                        docNum = Convert.ToInt32(((Oracle.ManagedDataAccess.Types.OracleDecimal)pNextNum.Value).Value);
                    }

                    // استخراج رقم الاتفاقية من البيانات المجلوبة (نعتمد على أول مادة)
                    var firstRow = request.Rows.FirstOrDefault();
                    decimal gurNumToSave = 0;

                    if (firstRow != null)
                    {
                        if (decimal.TryParse(firstRow.AgrmntNo, out var parsedGurNum))
                            gurNumToSave = parsedGurNum;
                    }

                    // 2) إدخال سجل في ENTRY_DOCUMENT عبر بروسيجر SP_INSERT_ENTRY_DOCUMENT
                    using (var cmdDoc = new OracleCommand("ARMYINV.SP_INSERT_ENTRY_DOCUMENT", conn))
                    {
                        cmdDoc.CommandType = CommandType.StoredProcedure;
                        cmdDoc.Transaction = transaction;
                        cmdDoc.BindByName = true;
                        cmdDoc.Parameters.Add("P_DOC_NUM", OracleDbType.Decimal).Value = docNum;
                        cmdDoc.Parameters.Add("P_GUR_NUM", OracleDbType.Decimal).Value = gurNumToSave;
                        cmdDoc.Parameters.Add("P_BILL_NUM", OracleDbType.Decimal).Value = request.BillNum;
                        cmdDoc.Parameters.Add("P_DOC_DATE", OracleDbType.Date).Value = docDate;
                        cmdDoc.Parameters.Add("P_SER", OracleDbType.Varchar2).Value = serValue; // MM/YYYY string
                        cmdDoc.Parameters.Add("P_SUPPLIER_NUM", OracleDbType.Decimal).Value = request.DocSupplierNum;

                        if (request.StoreNum.HasValue)
                            cmdDoc.Parameters.Add("P_STORE_NUM", OracleDbType.Decimal).Value = request.StoreNum.Value;
                        else
                            cmdDoc.Parameters.Add("P_STORE_NUM", OracleDbType.Decimal).Value = DBNull.Value;

                        cmdDoc.Parameters.Add("P_USER_NAME", OracleDbType.Varchar2).Value = userName;
                        cmdDoc.Parameters.Add("P_BILL_IMAGE", OracleDbType.Blob).Value =
                            billImageBytes != null && billImageBytes.Length > 0
                                ? (object)billImageBytes
                                : DBNull.Value;

                        // علم العقبة (1) أو عمّان (0) — يميّز المستند حتى لا يُخفي أحدهما مواد الآخر
                        cmdDoc.Parameters.Add("P_IS_AQABA", OracleDbType.Decimal).Value = request.IsAqaba == 1 ? 1 : 0;

                        await cmdDoc.ExecuteNonQueryAsync();
                    }

                    // 3) إدخال جميع السجلات في DOC_ITEMS عبر بروسيجر SP_INSERT_DOC_ITEM
                    foreach (var row in request.Rows)
                    {
                        using var cmdItem = new OracleCommand("ARMYINV.SP_INSERT_DOC_ITEM", conn);
                        cmdItem.CommandType = CommandType.StoredProcedure;
                        cmdItem.Transaction = transaction;

                        cmdItem.Parameters.Add("P_DOC_NUM1", OracleDbType.Decimal).Value = docNum;

                        // ITEM_NUM = HIS_STNO (رقم المادة)
                        decimal itemNum = decimal.TryParse(row.HisStno, out var parsedItem) ? parsedItem : 0;
                        cmdItem.Parameters.Add("P_ITEM_NUM", OracleDbType.Decimal).Value = itemNum;

                        // CUNT_NUM = COUNTRY_DESC (بلد المنشأ)
                        cmdItem.Parameters.Add("P_CUNT_NUM", OracleDbType.Varchar2).Value =
                            string.IsNullOrEmpty(row.CountryDesc) ? " " : row.CountryDesc;

                        // QUNT = HIS_QTY (الكمية)
                        cmdItem.Parameters.Add("P_QUNT", OracleDbType.Decimal).Value = row.HisQty;

                        // PRICE = HIS_PRICE (السعر)
                        cmdItem.Parameters.Add("P_PRICE", OracleDbType.BinaryFloat).Value = (float)row.HisPrice;

                        // GR_NUM = AGRMNT_NO (رقم الاتفاقية)
                        if (decimal.TryParse(row.AgrmntNo, out var grNum))
                            cmdItem.Parameters.Add("P_GR_NUM", OracleDbType.Decimal).Value = grNum;
                        else
                            cmdItem.Parameters.Add("P_GR_NUM", OracleDbType.Decimal).Value = 0;

                        // TOT_PRICE_PER_ITEM0 = NET_VALUE (قيمة الصافي لكل مادة)
                        cmdItem.Parameters.Add("P_TOT_PRICE_PER_ITEM0", OracleDbType.Decimal).Value = row.NetValue;

                        await cmdItem.ExecuteNonQueryAsync();
                    }

                    transaction.Commit();

                    return Json(new { success = true, docNum = docNum, message = $"تم الحفظ بنجاح. رقم المستند: {docNum}" });
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                // تفاصيل كاملة لتحديد السبب: النوع + الرسالة + الرسالة الداخلية + أول سطر من المكدس
                var inner = ex.InnerException != null ? $" | داخلي: {ex.InnerException.Message}" : "";
                var firstFrame = (ex.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim();
                var detail = $"خطأ أثناء الحفظ: [{ex.GetType().Name}] {ex.Message}{inner} | عند: {firstFrame}";
                return Json(new { success = false, error = detail });
            }
        }

        #region Helper Methods

        private static string SafeStr(System.Data.Common.DbDataReader reader, int index)
        {
            if (reader.IsDBNull(index))
                return string.Empty;

            if (reader is OracleDataReader oracleReader)
                return oracleReader.GetOracleValue(index).ToString().Trim();

            return reader.GetValue(index).ToString()?.Trim() ?? string.Empty;
        }

        private static decimal SafeDec(System.Data.Common.DbDataReader reader, int index)
        {
            if (reader.IsDBNull(index))
                return 0m;

            string raw;
            if (reader is OracleDataReader oracleReader)
                raw = oracleReader.GetOracleValue(index).ToString();
            else
                raw = Convert.ToString(reader.GetValue(index), CultureInfo.InvariantCulture) ?? "0";

            return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : 0m;
        }

        private static string SafeDate(System.Data.Common.DbDataReader reader, int index)
        {
            if (reader.IsDBNull(index))
                return string.Empty;

            string raw;
            if (reader is OracleDataReader oracleReader)
                raw = oracleReader.GetOracleValue(index).ToString();
            else
                raw = Convert.ToDateTime(reader.GetValue(index), CultureInfo.InvariantCulture).ToString("yyyy-MM-dd");

            return DateTime.TryParse(raw, out var dateValue) ? dateValue.ToString("yyyy-MM-dd") : raw;
        }

        private static string DetectImageContentType(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 4)
                return "application/octet-stream";

            if (bytes.Length >= 8 &&
                bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
                return "image/png";

            if (bytes[0] == 0xFF && bytes[1] == 0xD8)
                return "image/jpeg";

            if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46)
                return "image/gif";

            if (bytes[0] == 0x42 && bytes[1] == 0x4D)
                return "image/bmp";

            if (bytes.Length >= 12 &&
                bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
                bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
                return "image/webp";

            return "application/octet-stream";
        }

        #endregion

        /// <summary>
        /// جلب قائمة الفواتير/المستندات
        /// </summary>
        [HttpGet("GetDocumentListAPI")]
        public async Task<IActionResult> GetDocumentListAPI()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.GET_ENTRY_DOCUMENT_LIST", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("p_flag", OracleDbType.Decimal).Value = 1;
                cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new Dictionary<string, object>
                        {
                            ["docNum"] = !reader.IsDBNull(0) ? reader.GetValue(0).ToString() : "",
                            ["billNum"] = !reader.IsDBNull(1) ? reader.GetValue(1).ToString() : "",
                            ["compName"] = !reader.IsDBNull(2) ? reader.GetValue(2).ToString() : "",
                            ["docDate"] = !reader.IsDBNull(3) ? Convert.ToDateTime(reader.GetValue(3)).ToString("yyyy-MM-dd") : ""
                        });
                    }
                }

                foreach (var doc in result)
                {
                    if (!decimal.TryParse(doc["docNum"]?.ToString(), out var docNum))
                    {
                        doc["hasBillImage"] = false;
                        continue;
                    }

                    using var imageCmd = new OracleCommand(@"
                        SELECT CASE WHEN BILL_IMAGE IS NULL THEN 0 ELSE 1 END
                        FROM ARMYINV.ENTRY_DOCUMENT
                        WHERE DOC_NUM = :p_doc_num", conn);
                    imageCmd.BindByName = true;
                    imageCmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;
                    var hasImage = await imageCmd.ExecuteScalarAsync();
                    doc["hasBillImage"] = hasImage != null && hasImage != DBNull.Value && Convert.ToInt32(hasImage) == 1;
                }

                return Json(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء جلب المستندات: " + ex.Message });
            }
        }

        /// <summary>
        /// جلب تفاصيل الفاتورة بناء على رقم المستند
        /// </summary>
        [HttpGet("GetDocumentItems")]
        public async Task<IActionResult> GetDocumentItems(int docNum)
        {
            var result = new List<object>();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.GET_DOC_ITEMS_BY_DOC_NO", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;
                cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new
                    {
                        itemNum = !reader.IsDBNull(0) ? reader.GetValue(0).ToString() : "",
                        qunt = !reader.IsDBNull(1) ? reader.GetValue(1).ToString() : "",
                        cuntNum = !reader.IsDBNull(2) ? reader.GetValue(2).ToString() : "",
                        itemName = !reader.IsDBNull(3) ? reader.GetValue(3).ToString() : ""
                    });
                }

                return Json(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء جلب التفاصيل: " + ex.Message });
            }
        }

        [HttpGet("GetEntryDocumentInquiryAPI")]
        [Authorize(Roles = "entry_document_inquiry,admin")]
        public async Task<IActionResult> GetEntryDocumentInquiryAPI(int? billNum)
        {
            var result = new List<object>();
            if (!billNum.HasValue || billNum.Value <= 0)
                return Json(new { success = false, message = "الرجاء إدخال رقم الفاتورة" });

            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.GET_ENTRY_DOCUMENT_INQUIRY", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.BindByName = true;
                cmd.Parameters.Add("p_bill_num", OracleDbType.Decimal).Value = billNum.Value;
                cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new
                    {
                        docNum = reader["DOC_NUM"]?.ToString() ?? "",
                        gurNum = reader["GUR_NUM"]?.ToString() ?? "",
                        billNum = reader["BILL_NUM"]?.ToString() ?? "",
                        docDate = reader["DOC_DATE"] is DBNull ? "" : Convert.ToDateTime(reader["DOC_DATE"]).ToString("yyyy-MM-dd"),
                        ser = reader["SER"]?.ToString() ?? "",
                        sarfDate = reader["SARF_DATE"] is DBNull ? "" : Convert.ToDateTime(reader["SARF_DATE"]).ToString("yyyy-MM-dd"),
                        supplierNum = reader["DOC_SUPPLIER_NUM"]?.ToString() ?? "",
                        compName = reader["COMP_NAME"]?.ToString() ?? "",
                        storeNum = reader["STORE_NUM"]?.ToString() ?? "",
                        storeDesc = reader["STORE_DESC"]?.ToString() ?? "",
                        flag = reader["FLAG"]?.ToString() ?? "",
                        flagDesc = reader["FLAG_DESC"]?.ToString() ?? "",
                        userName = reader["USER_NAME"]?.ToString() ?? "",
                        note = reader["NOTE"]?.ToString() ?? "",
                        itemCount = reader["ITEM_COUNT"] is DBNull ? 0 : Convert.ToInt32(reader["ITEM_COUNT"]),
                        totalQty = reader["TOTAL_QTY"] is DBNull ? 0m : Convert.ToDecimal(reader["TOTAL_QTY"]),
                        totalValue = reader["TOTAL_VALUE"] is DBNull ? 0m : Convert.ToDecimal(reader["TOTAL_VALUE"]),
                        hasBillImage = !(reader["HAS_BILL_IMAGE"] is DBNull) && Convert.ToInt32(reader["HAS_BILL_IMAGE"]) == 1
                    });
                }

                return Json(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء الاستعلام عن مستندات الإدخال: " + ex.Message });
            }
        }

        [HttpGet("GetEntryDocumentInquiryItems")]
        [Authorize(Roles = "entry_document_inquiry,admin")]
        public async Task<IActionResult> GetEntryDocumentInquiryItems(int docNum)
        {
            var result = new List<object>();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand(@"
                    SELECT
                        DI.DOC_NUM1,
                        DI.ITEM_NUM,
                        NVL(I.SHORT_NAME, I.FULL_NAME) AS ITEM_NAME,
                        DI.CUNT_NUM,
                        DI.QUNT,
                        DI.PRICE,
                        DI.GR_NUM,
                        NVL(DI.QUNT, 0) * NVL(DI.PRICE, 0) AS TOTAL_VALUE
                    FROM ARMYINV.DOC_ITEMS DI
                    LEFT JOIN COMMDIV.ITEMS I
                        ON TO_CHAR(I.ITEM_CODE) = TO_CHAR(DI.ITEM_NUM)
                    WHERE DI.DOC_NUM1 = :p_doc_num
                    ORDER BY DI.ITEM_NUM", conn);
                cmd.BindByName = true;
                cmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new
                    {
                        docNum = reader["DOC_NUM1"]?.ToString() ?? "",
                        itemNum = reader["ITEM_NUM"]?.ToString() ?? "",
                        itemName = reader["ITEM_NAME"]?.ToString() ?? "",
                        cuntNum = reader["CUNT_NUM"]?.ToString() ?? "",
                        qunt = reader["QUNT"] is DBNull ? 0m : Convert.ToDecimal(reader["QUNT"]),
                        price = reader["PRICE"] is DBNull ? 0m : Convert.ToDecimal(reader["PRICE"]),
                        grNum = reader["GR_NUM"]?.ToString() ?? "",
                        totalValue = reader["TOTAL_VALUE"] is DBNull ? 0m : Convert.ToDecimal(reader["TOTAL_VALUE"])
                    });
                }

                return Json(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء جلب مواد المستند: " + ex.Message });
            }
        }

        [HttpGet("GetBillImage")]
        [Authorize(Roles = "view_entry_document_bill_image,admin")]
        public async Task<IActionResult> GetBillImage(int docNum)
        {
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand(@"
                    SELECT BILL_IMAGE
                    FROM ARMYINV.ENTRY_DOCUMENT
                    WHERE DOC_NUM = :p_doc_num
                      AND BILL_IMAGE IS NOT NULL", conn);
                cmd.BindByName = true;
                cmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;

                using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SequentialAccess);
                if (!await reader.ReadAsync() || reader.IsDBNull(0))
                    return NotFound("لا توجد صورة مرفقة لهذه الفاتورة");

                var oracleReader = (OracleDataReader)reader;
                using var blob = oracleReader.GetOracleBlob(0);
                if (blob == null || blob.Length == 0)
                    return NotFound("لا توجد صورة مرفقة لهذه الفاتورة");

                if (blob.Length > int.MaxValue)
                    return BadRequest("حجم الصورة كبير جداً");

                var bytes = new byte[(int)blob.Length];
                blob.Read(bytes, 0, bytes.Length);

                return File(bytes, DetectImageContentType(bytes));
            }
            catch (Exception ex)
            {
                return BadRequest("حدث خطأ أثناء جلب صورة الفاتورة: " + ex.Message);
            }
        }

        [HttpGet("ReturnedDocuments")]
        public IActionResult ReturnedDocuments()
        {
            return View();
        }

        /// <summary>
        /// جلب قائمة الفواتير/المستندات المرتجعة
        /// </summary>
        [HttpGet("GetReturnedDocumentListAPI")]
        public async Task<IActionResult> GetReturnedDocumentListAPI()
        {
            var result = new List<object>();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.GET_ENTRY_DOCUMENT_LIST", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("p_flag", OracleDbType.Decimal).Value = 0;
                cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new
                    {
                        docNum = !reader.IsDBNull(0) ? reader.GetValue(0).ToString() : "",
                        billNum = !reader.IsDBNull(1) ? reader.GetValue(1).ToString() : "",
                        compName = !reader.IsDBNull(2) ? reader.GetValue(2).ToString() : "",
                        docDate = !reader.IsDBNull(3) ? Convert.ToDateTime(reader.GetValue(3)).ToString("yyyy-MM-dd") : "",
                        note = !reader.IsDBNull(4) ? reader.GetValue(4).ToString() : "",                                   // ✅ سبب الإرجاع
                        hasBillImage = !reader.IsDBNull(5) && Convert.ToInt32(reader.GetValue(5)) == 1                       // ✅ هل توجد صورة فاتورة
                    });
                }

                return Json(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء جلب المستندات المرتجعة: " + ex.Message });
            }
        }

        /// <summary>
        /// رفع/استبدال صورة الفاتورة لمستند مرتجع
        /// </summary>
        [HttpPost("UploadBillImage")]
        public async Task<IActionResult> UploadBillImage([FromForm] int docNum, IFormFile billImageFile, [FromForm] string billImageBase64)
        {
            try
            {
                byte[] imageBytes = null;

                var file = billImageFile ?? Request.Form.Files["billImageFile"];
                if (file != null && file.Length > 0)
                {
                    const long maxSize = 10 * 1024 * 1024; // 10MB
                    if (file.Length > maxSize)
                    {
                        return Json(new { success = false, message = "حجم الصورة يجب أن لا يتجاوز 10MB" });
                    }
                    using var ms = new System.IO.MemoryStream();
                    await file.CopyToAsync(ms);
                    imageBytes = ms.ToArray();
                }
                else if (!string.IsNullOrWhiteSpace(billImageBase64))
                {
                    var base64 = billImageBase64.Trim();
                    if (base64.Contains(","))
                        base64 = base64.Substring(base64.IndexOf(',') + 1);
                    try { imageBytes = Convert.FromBase64String(base64); }
                    catch (FormatException) { return Json(new { success = false, message = "صيغة الصورة غير صحيحة" }); }
                }

                if (imageBytes == null || imageBytes.Length == 0)
                {
                    return Json(new { success = false, message = "يجب اختيار صورة الفاتورة أولاً" });
                }

                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.UPDATE_BILL_IMAGE", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("P_DOC_NUM", OracleDbType.Decimal).Value = docNum;
                cmd.Parameters.Add("P_BILL_IMAGE", OracleDbType.Blob).Value = imageBytes;
                var pRows = cmd.Parameters.Add("P_ROWS", OracleDbType.Decimal);
                pRows.Direction = ParameterDirection.Output;

                await cmd.ExecuteNonQueryAsync();

                int rows = pRows.Value != DBNull.Value ? Convert.ToInt32(pRows.Value.ToString()) : 0;
                if (rows > 0)
                    return Json(new { success = true, message = "تم إرفاق صورة الفاتورة بنجاح" });

                return Json(new { success = false, message = "المستند غير موجود" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء رفع صورة الفاتورة: " + ex.Message });
            }
        }

        /// <summary>
        /// تحديث حالة المستند مع ملاحظة (إرجاع = 0)
        /// </summary>
        [HttpPost("UpdateDocStatus")]
        public async Task<IActionResult> UpdateDocStatus([FromForm] int docNum, [FromForm] int flag, [FromForm] string note)
        {
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.UPDATE_DOC_STATUS", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;
                cmd.Parameters.Add("p_flag", OracleDbType.Decimal).Value = flag;
                cmd.Parameters.Add("p_note", OracleDbType.Varchar2).Value = note ?? "";

                await cmd.ExecuteNonQueryAsync();
                return Json(new { success = true, message = "تم الحفظ بنجاح!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
            }
        }

        /// <summary>
        /// حفظ المستخدم الثاني: FLAG = 3 + اسم المستخدم
        /// </summary>
        [HttpPost("SaveDocUser2")]
        public async Task<IActionResult> SaveDocUser2([FromForm] int docNum)
        {
            try
            {
                string userName = HttpContext.User.Identity.Name ?? "";

                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.SAVE_DOC_USER2", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;
                cmd.Parameters.Add("p_username", OracleDbType.Varchar2).Value = userName;

                await cmd.ExecuteNonQueryAsync();
                return Json(new { success = true, message = "تم الحفظ بنجاح!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
            }
        }

        // =====================================================
        // شاشة المستندات المعتمدة (FLAG = 3) — المستخدم الثالث
        // =====================================================
        [HttpGet("ApprovedDocuments")]
        public IActionResult ApprovedDocuments()
        {
            return View();
        }

        // =====================================================
        // طباعة جميع الوثائق لمستند واحد (نموذج المعاينة + الفحص المخبري + صورة الفاتورة)
        // =====================================================

        /// <summary>
        /// التحقق من توفّر الوثائق قبل الطباعة، وإرجاع قائمة بالوثائق الناقصة لعرض رسالة تجميعية.
        /// </summary>
        [HttpGet("CheckDocumentsAvailability")]
        public async Task<IActionResult> CheckDocumentsAvailability(int docNum)
        {
            try
            {
                var items = await GetDocumentItemList(docNum);
                if (items.Count == 0)
                    return Json(new { success = false, message = "لا توجد مواد في هذا المستند" });

                var missing = new List<string>();
                int inspectionCount = 0;
                int labCount = 0;

                using (var conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    foreach (var item in items)
                    {
                        bool hasInspection = await HasInspection(conn, docNum, item.ItemNum);
                        bool hasLab = await HasLabDocument(conn, item.ItemNum);

                        if (hasInspection) inspectionCount++;
                        else missing.Add($"ليس لها معاينة: المادة {item.ItemNum} ({item.ItemName})");

                        if (hasLab) labCount++;
                        else missing.Add($"الفحص المخبري للمادة {item.ItemNum} ({item.ItemName})");
                    }

                    bool hasBill = await HasBillImage(conn, docNum);
                    if (!hasBill)
                        missing.Add("صورة الفاتورة المخزنة");

                    return Json(new
                    {
                        success = true,
                        itemCount = items.Count,
                        inspectionCount,
                        labCount,
                        hasBillImage = hasBill,
                        missing
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء التحقق من الوثائق: " + ex.Message });
            }
        }

        /// <summary>
        /// صفحة الطباعة المدمجة: نموذج المعاينة لجميع المواد + صور الفحص المخبري + صورة الفاتورة.
        /// </summary>
        [HttpGet("PrintAllDocuments")]
        public async Task<IActionResult> PrintAllDocuments(int docNum)
        {
            var model = new PrintAllDocumentsViewModel { DocNum = docNum };

            try
            {
                var docItems = await GetDocumentItemList(docNum);

                using (var conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    // 1) نموذج المعاينة لكل المواد (نفس بيانات InspectItem)
                    foreach (var di in docItems)
                    {
                        var inspectionRows = await GetInspectionRows(conn, docNum, di.ItemNum);

                        // ✅ نضيف فقط المواد التي لها تواريخ إنتاج وانتهاء فعلية
                        //    المواد التي ليس لها معاينة مكتملة لا تُدرج في نموذج الطباعة
                        var rowsWithDates = inspectionRows
                            .Where(r => r.StartDateCd.HasValue && r.EndDateCd.HasValue)
                            .ToList();
                        model.InspectionItems.AddRange(rowsWithDates);

                        // 2) تحديد المواد التي لها فحص مخبري (لعرض كل صورها)
                        var labUrls = await GetLabImageUrlsForItem(conn, di.ItemNum);
                        if (labUrls.Count > 0)
                        {
                            model.LabItemNumbers.Add(di.ItemNum);
                            model.LabImageUrlsByItem[di.ItemNum] = labUrls;
                        }
                    }

                    // إزالة التكرار من المعاينة بنفس طريقة شاشة التقارير
                    model.InspectionItems = model.InspectionItems
                        .GroupBy(x => new { x.Itemno, x.BatchNoH, x.CapturenoH })
                        .Select(g => g.First())
                        .ToList();

                    if (model.InspectionItems.Any())
                    {
                        var uniqueItemCodes = model.InspectionItems.Select(h => h.Itemno).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();
                        var uniqueBarcodes = model.InspectionItems.Select(h => h.Barcode).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();

                        var commdivData = _context.CommdivViews
                            .Where(c => uniqueItemCodes.Contains(c.ItemCode) || uniqueBarcodes.Contains(c.Barcode))
                            .Select(c => new CommdivView
                            {
                                ItemCode = c.ItemCode,
                                Barcode = c.Barcode,
                                AgrmntEndDate = c.AgrmntEndDate,
                                CompName = c.CompName
                            })
                            .ToList();

                        var latestAgreementsMap = commdivData
                            .GroupBy(c => c.ItemCode ?? c.Barcode)
                            .ToDictionary(
                                g => g.Key,
                                g => g.OrderByDescending(c => c.AgrmntEndDate).FirstOrDefault()
                            );

                        var seqs = model.InspectionItems.Select(h => h.SeqD).ToList();
                        var captureNos = model.InspectionItems.Select(h => (long?)h.CapturenoH).Distinct().ToList();

                        var checkDetails = _context.StoreCheckItemsCheckDtls
                            .Where(d => captureNos.Contains(d.CaptureNo) && seqs.Contains(d.SeqDtl))
                            .ToList();

                        var detailsMap = checkDetails
                            .GroupBy(d => new { d.CaptureNo, d.SeqDtl })
                            .ToDictionary(g => g.Key, g => g.ToList());

                        foreach (var item in model.InspectionItems)
                        {
                            string lookupKey = item.Itemno ?? item.Barcode;
                            if (lookupKey != null && latestAgreementsMap.TryGetValue(lookupKey, out var latestAgrmnt))
                            {
                                item.CommdivData = new CommdivView
                                {
                                    ItemCode = latestAgrmnt.ItemCode,
                                    Barcode = latestAgrmnt.Barcode,
                                    AgrmntEndDate = latestAgrmnt.AgrmntEndDate,
                                    CompName = !string.IsNullOrEmpty(latestAgrmnt.CompName) ? latestAgrmnt.CompName : item.CommdivData?.CompName
                                };
                            }

                            if (item.SeqD.HasValue)
                            {
                                var key = new { CaptureNo = (long?)item.CapturenoH, SeqDtl = (long?)item.SeqD.Value };
                                if (detailsMap.TryGetValue(key, out var itemDetails))
                                {
                                    item.CheckNotes = string.Join(", ", itemDetails.Select(d => d.CheckNotes).Where(n => !string.IsNullOrEmpty(n)));
                                    var firstDetail = itemDetails.FirstOrDefault();
                                    if (firstDetail != null)
                                    {
                                        item.StartDateCd = firstDetail.StartDate;
                                        item.EndDateCd = firstDetail.EndDate;
                                        item.CaretedDateCd = firstDetail.CaretedDate;
                                        item.CheckQty = firstDetail.CheckQty;
                                    }
                                }
                            }
                        }
                    }

                    // 3) صورة الفاتورة
                    model.HasBillImage = await HasBillImage(conn, docNum);
                }
            }
            catch (Exception ex)
            {
                model.ErrorMessage = ex.Message;
            }

            return View("~/Views/EntryDocument/PrintAllDocuments.cshtml", model);
        }

        /// <summary>
        /// صورة الفاتورة لأغراض الطباعة فقط — بدون قيد صلاحية (الزر في شاشة الاعتماد متاح للجميع).
        /// </summary>
        [HttpGet("GetBillImageForPrint")]
        public async Task<IActionResult> GetBillImageForPrint(int docNum)
        {
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand(@"
                    SELECT BILL_IMAGE
                    FROM ARMYINV.ENTRY_DOCUMENT
                    WHERE DOC_NUM = :p_doc_num
                      AND BILL_IMAGE IS NOT NULL", conn);
                cmd.BindByName = true;
                cmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;

                using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SequentialAccess);
                if (!await reader.ReadAsync() || reader.IsDBNull(0))
                    return NotFound("لا توجد صورة مرفقة لهذه الفاتورة");

                var oracleReader = (OracleDataReader)reader;
                using var blob = oracleReader.GetOracleBlob(0);
                if (blob == null || blob.Length == 0)
                    return NotFound("لا توجد صورة مرفقة لهذه الفاتورة");

                var bytes = new byte[(int)blob.Length];
                blob.Read(bytes, 0, bytes.Length);

                return File(bytes, DetectImageContentType(bytes));
            }
            catch (Exception ex)
            { 
                return BadRequest("حدث خطأ أثناء جلب صورة الفاتورة: " + ex.Message);
            }
        }

        /// <summary>
        /// صورة الفحص المخبري لأغراض الطباعة فقط — بدون قيد صلاحية (متاحة للجميع في شاشة الاعتماد).
        /// </summary>
        [HttpGet("GetLabDocumentForPrint")]
        public async Task<IActionResult> GetLabDocumentForPrint(string itemNo)
        {
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("COMMDIV.SP_GET_LATEST_LAP_DOCU", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add(new OracleParameter("P_ITEMNO", OracleDbType.Varchar2) { Value = itemNo });
                
                var outBlobParam = new OracleParameter("P_LAP_DOCU", OracleDbType.Blob) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outBlobParam);

                await cmd.ExecuteNonQueryAsync();

                if (outBlobParam.Value != null && outBlobParam.Value != DBNull.Value)
                {
                    var blob = (Oracle.ManagedDataAccess.Types.OracleBlob)outBlobParam.Value;
                    if (!blob.IsNull && blob.Length > 0)
                    {
                        byte[] imageBytes = blob.Value;
                        return File(imageBytes, "image/jpeg");
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest("حدث خطأ أثناء جلب صورة الفحص المخبري: " + ex.Message);
            }
            return NotFound("لا يوجد وثيقة فحص");
        }

        #region Print-All Helper Methods

        private class DocItemInfo
        {
            public string ItemNum { get; set; }
            public string ItemName { get; set; }
        }

        /// <summary>جلب مواد المستند عبر البروسيجر GET_DOC_ITEMS_BY_DOC_NO</summary>
        private async Task<List<DocItemInfo>> GetDocumentItemList(int docNum)
        {
            var list = new List<DocItemInfo>();
            using var conn = new OracleConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new OracleCommand("ARMYINV.GET_DOC_ITEMS_BY_DOC_NO", conn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;
            cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var itemNum = !reader.IsDBNull(0) ? reader.GetValue(0).ToString().Trim() : "";
                if (string.IsNullOrEmpty(itemNum)) continue;
                list.Add(new DocItemInfo
                {
                    ItemNum = itemNum,
                    ItemName = !reader.IsDBNull(3) ? reader.GetValue(3).ToString().Trim() : ""
                });
            }
            return list;
        }

        /// <summary>هل يوجد نموذج معاينة للمادة (SP_GET_REPORT_ITEMS_DOC)</summary>
        private async Task<bool> HasInspection(OracleConnection conn, int docNum, string itemNum)
        {
            var rows = await GetInspectionRows(conn, docNum, itemNum);
            // ✅ لا يكفي وجود سجل — يجب أن يحتوي على تواريخ إنتاج وانتهاء فعلية
            return rows.Any(r => r.StartDateCd.HasValue && r.EndDateCd.HasValue);
        }

        /// <summary>جلب صفوف المعاينة للمادة (نفس منطق InspectItem)</summary>
        private async Task<List<VStoreCheckItem>> GetInspectionRows(OracleConnection conn, int docNum, string itemNum)
        {
            try
            {
                return await GetInspectionRowsCore(conn, docNum, itemNum);
            }
            catch (OracleException ex) when (ex.Number == 6550 || ex.Number == 6553 || ex.Number == 6555)
            {
                return await GetInspectionRowsCore(conn, null, itemNum);
            }
        }

        private async Task<List<VStoreCheckItem>> GetInspectionRowsCore(OracleConnection conn, int? docNum, string itemNum)
        {
            var rows = new List<VStoreCheckItem>();
            using var cmd = new OracleCommand("COMMDIV.SP_GET_REPORT_ITEMS_DOC", conn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.BindByName = true;
            cmd.Parameters.Add(new OracleParameter("P_ITEM_NUM", OracleDbType.Varchar2) { Value = itemNum });
            cmd.Parameters.Add(new OracleParameter("P_CURSOR", OracleDbType.RefCursor) { Direction = ParameterDirection.Output });
            if (docNum.HasValue)
                cmd.Parameters.Add(new OracleParameter("P_DOC_NUM", OracleDbType.Decimal) { Value = docNum.Value });

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var item = new VStoreCheckItem();
                item.CapturenoH = reader["CAPTURENO_H"] != DBNull.Value ? Convert.ToDecimal(reader["CAPTURENO_H"]) : 0;
                item.Itemno = reader["ITEMNO"] != DBNull.Value ? reader["ITEMNO"].ToString().Trim() : null;
                item.BatchNoH = reader["BATCH_NO_H"] != DBNull.Value ? reader["BATCH_NO_H"].ToString().Trim() : null;
                item.SeqD = reader["SEQ_D"] != DBNull.Value ? Convert.ToDecimal(reader["SEQ_D"]) : null;
                item.Barcode = reader["BARCODE"] != DBNull.Value ? reader["BARCODE"].ToString().Trim() : null;
                item.Aggno = reader["AGGNO"] != DBNull.Value ? Convert.ToDecimal(reader["AGGNO"]) : null;
                item.Compname = reader["COMPNAME"] != DBNull.Value ? reader["COMPNAME"].ToString().Trim() : null;
                item.StoreId = reader["STORE_ID"] != DBNull.Value ? Convert.ToDecimal(reader["STORE_ID"]) : null;
                item.CaretedDateCd = reader["CARETED_DATE_CD"] != DBNull.Value ? Convert.ToDateTime(reader["CARETED_DATE_CD"]) : null;
                item.FullName = reader["FULL_NAME"] != DBNull.Value ? reader["FULL_NAME"].ToString().Trim() : null;
                item.Country = reader["COUNTRY"] != DBNull.Value ? reader["COUNTRY"].ToString().Trim() : null;
                item.CheckQty = reader["CHECK_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["CHECK_QTY"]) : null;
                item.StartDateCd = reader["START_DATE_CD"] != DBNull.Value ? Convert.ToDateTime(reader["START_DATE_CD"]) : null;
                item.EndDateCd = reader["END_DATE_CD"] != DBNull.Value ? Convert.ToDateTime(reader["END_DATE_CD"]) : null;
                item.VolumeCapicity = reader["VOLUME_CAPICITY"] != DBNull.Value ? Convert.ToDecimal(reader["VOLUME_CAPICITY"]) : 0;
                item.VolumeUnit = reader["VOLUME_UNIT"] != DBNull.Value ? reader["VOLUME_UNIT"].ToString().Trim() : null;
                item.BrandName = reader["BRAND_NAME"] != DBNull.Value ? reader["BRAND_NAME"].ToString().Trim() : null;
                item.CheckNotes = reader["CHECK_NOTES"] != DBNull.Value ? reader["CHECK_NOTES"].ToString().Trim() : null;
                item.CreatedUserCd = reader["CREATED_USER_CD"] != DBNull.Value ? reader["CREATED_USER_CD"].ToString().Trim() : null;
                item.CostPrice = reader["COST_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["COST_PRICE"]) : null;
                item.Itemqty = reader["ITEMQTY"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMQTY"]) : null;
                item.ProvenanceCountry = reader["PROVENANCE_COUNTRY"] != DBNull.Value ? reader["PROVENANCE_COUNTRY"].ToString().Trim() : null;
                item.AgrmntNo = reader["AGRMNT_NO"] != DBNull.Value ? reader["AGRMNT_NO"].ToString().Trim() : null;

                string compName1 = reader["COMP_NAME"] != DBNull.Value ? reader["COMP_NAME"].ToString().Trim() : null;
                DateTime? agrmntEndDate = reader["AGRMNT_END_DATE"] != DBNull.Value ? Convert.ToDateTime(reader["AGRMNT_END_DATE"]) : null;

                item.CommdivData = new CommdivView
                {
                    ItemCode = item.Itemno,
                    Barcode = item.Barcode,
                    CompName = compName1 ?? item.Compname,
                    AgrmntEndDate = agrmntEndDate
                };

                rows.Add(item);
            }
            return rows;
        }

        /// <summary>هل يوجد وثيقة فحص مخبري للمادة (SP_GET_LATEST_LAP_DOCU)</summary>
        private async Task<bool> HasLabDocument(OracleConnection conn, string itemNum)
        {
            using var cmd = new OracleCommand("COMMDIV.SP_GET_LATEST_LAP_DOCU", conn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add(new OracleParameter("P_ITEMNO", OracleDbType.Varchar2) { Value = itemNum });
            var outBlob = new OracleParameter("P_LAP_DOCU", OracleDbType.Blob) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(outBlob);
            await cmd.ExecuteNonQueryAsync();

            if (outBlob.Value != null && outBlob.Value != DBNull.Value)
            {
                var blob = (Oracle.ManagedDataAccess.Types.OracleBlob)outBlob.Value;
                return !blob.IsNull && blob.Length > 0;
            }
            return false;
        }

        /// <summary>
        /// روابط كل صور الفحص المخبري لمادة معيّنة:
        /// الصورة القديمة LAP_DOCU + الصور المتعددة الجديدة، لأحدث SEQ يملك صورة لهذه المادة.
        /// </summary>
        private async Task<List<string>> GetLabImageUrlsForItem(OracleConnection conn, string itemNum)
        {
            var urls = new List<string>();

            // أحدث SEQ يملك صورة فحص لهذه المادة (نفس منطق SP_GET_LATEST_LAP_DOCU)
            long seq = 0;
            using (var cmdSeq = conn.CreateCommand())
            {
                cmdSeq.CommandText = "SELECT MAX(SEQ) FROM COMMDIV.STORE_CHECK_ITEMS_DTL WHERE ITEMNO = :p_item AND LAP_DOCU IS NOT NULL";
                cmdSeq.BindByName = true;
                cmdSeq.Parameters.Add(new OracleParameter("p_item", OracleDbType.Varchar2) { Value = itemNum });
                var v = await cmdSeq.ExecuteScalarAsync();
                if (v != null && v != DBNull.Value)
                    seq = Convert.ToInt64(v.ToString());
            }

            if (seq <= 0)
                return urls;

            // 1) الصور المتعددة الجديدة لنفس السطر (STORE_CHECK_LAB_IMAGES)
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
                        urls.Add($"/LabImages/GetLabImageById?imgId={imgId}&_={DateTime.Now.Ticks}");
                    }
                }
            }

            // 2) الصورة القديمة المفردة LAP_DOCU — فقط إن لم توجد صور متعددة (تجنّب التكرار:
            //    الصورة الأولى تُحفظ في الجدولين). عبر LabImages (متاح لأي مسجّل دخول).
            if (urls.Count == 0)
                urls.Add($"/LabImages/GetLabDocument?seq={seq}&_={DateTime.Now.Ticks}");

            return urls;
        }

        /// <summary>هل يوجد صورة فاتورة للمستند</summary>
        private async Task<bool> HasBillImage(OracleConnection conn, int docNum)
        {
            using var cmd = new OracleCommand(@"
                SELECT CASE WHEN BILL_IMAGE IS NULL THEN 0 ELSE 1 END
                FROM ARMYINV.ENTRY_DOCUMENT
                WHERE DOC_NUM = :p_doc_num", conn);
            cmd.BindByName = true;
            cmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;
            var res = await cmd.ExecuteScalarAsync();
            return res != null && res != DBNull.Value && Convert.ToInt32(res) == 1;
        }

        #endregion

        [HttpGet("PrintCommitteeReport")]
        [Authorize(Roles = "print_committee_report")]
        public IActionResult PrintCommitteeReport(int docNum)
        {
            ViewBag.DocNum = docNum;
            return View();
        }

        [HttpGet("PrintEntryDocument")]
        public IActionResult PrintEntryDocument(int docNum)
        {
            ViewBag.DocNum = docNum;
            return View();
        }

        /// <summary>
        /// شاشة عرض كل المستندات مع اسم الشركة والمجاميع لكل مستند (بدون فلترة FLAG)
        /// </summary>
        [HttpGet("DocumentsTotals")]
        public IActionResult DocumentsTotals()
        {
            return View();
        }

        /// <summary>
        /// جلب كل المستندات مع اسم الشركة والمجاميع (اجمالي الشراء/الضريبة/الاجمالي/الصافي) لكل مستند.
        /// يعتمد البروسيجر ARMYINV.GET_ALL_DOCUMENTS_TOTALS (نفس منطق حساب GET_COMMITTEE_REPORT).
        /// </summary>
        [HttpGet("GetAllDocumentsTotalsAPI")]
        public async Task<IActionResult> GetAllDocumentsTotalsAPI()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.GET_ALL_DOCUMENTS_TOTALS", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        ["docNum"] = reader["DOC_NUM"]?.ToString() ?? "",
                        ["billNum"] = reader["BILL_NUM"]?.ToString() ?? "",
                        ["docDate"] = reader["DOC_DATE"] is DBNull ? ""
                                        : Convert.ToDateTime(reader["DOC_DATE"]).ToString("yyyy-MM-dd"),
                        ["flag"] = reader["FLAG"]?.ToString() ?? "",
                        ["compCode"] = reader["COMP_CODE"]?.ToString() ?? "",
                        ["compName"] = reader["COMP_NAME"]?.ToString() ?? "",
                        ["isAqaba"] = reader["IS_AQABA"]?.ToString() ?? "0",
                        ["totalPurchase"] = reader["TOTAL_PURCHASE"]?.ToString() ?? "0",
                        ["totalTax"] = reader["TOTAL_TAX"]?.ToString() ?? "0",
                        ["totalNet"] = reader["TOTAL_NET"]?.ToString() ?? "0",
                        ["totalNetAfterTax"] = reader["TOTAL_NET_AFTER_TAX"]?.ToString() ?? "0",
                        ["totalItemPrice0"] = reader["TOTAL_ITEM_PRICE0"]?.ToString() ?? "0"
                    });
                }

                return Json(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
            }
        }

        /// <summary>
        /// جلب قائمة المستندات المعتمدة FLAG=3
        /// </summary>
        [HttpGet("GetApprovedDocumentListAPI")]
        public async Task<IActionResult> GetApprovedDocumentListAPI()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.GET_APPROVED_DOCUMENT_LIST", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        ["docNum"] = !reader.IsDBNull(0) ? reader.GetValue(0).ToString() : "",
                        ["gurNum"] = !reader.IsDBNull(1) ? reader.GetValue(1).ToString() : "",
                        ["billNum"] = !reader.IsDBNull(2) ? reader.GetValue(2).ToString() : "",
                        ["compName"] = !reader.IsDBNull(3) ? reader.GetValue(3).ToString() : "",
                        ["docDate"] = !reader.IsDBNull(4) ? Convert.ToDateTime(reader.GetValue(4)).ToString("yyyy-MM-dd") : "",
                        ["sarfDate"] = !reader.IsDBNull(5) ? Convert.ToDateTime(reader.GetValue(5)).ToString("yyyy-MM-dd") : "",
                        ["note"] = !reader.IsDBNull(6) ? reader.GetValue(6).ToString() : "",
                        ["recUser"] = !reader.IsDBNull(7) ? reader.GetValue(7).ToString() : ""
                    });
                }

                foreach (var doc in result)
                {
                    if (!decimal.TryParse(doc["docNum"]?.ToString(), out var docNum))
                    {
                        doc["hasBillImage"] = false;
                        continue;
                    }

                    using var imageCmd = new OracleCommand(@"
                        SELECT CASE WHEN BILL_IMAGE IS NULL THEN 0 ELSE 1 END
                        FROM ARMYINV.ENTRY_DOCUMENT
                        WHERE DOC_NUM = :p_doc_num", conn);
                    imageCmd.BindByName = true;
                    imageCmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;
                    var hasImage = await imageCmd.ExecuteScalarAsync();
                    doc["hasBillImage"] = hasImage != null && hasImage != DBNull.Value && Convert.ToInt32(hasImage) == 1;
                }

                return Json(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
            }
        }

        /// <summary>
        /// جلب بيانات ضبط لجنة الاستلام الكاملة لمستند واحد
        /// </summary>
        [HttpGet("GetCommitteeReport")]
        [Authorize(Roles = "print_committee_report")]
        public async Task<IActionResult> GetCommitteeReport(int docNum)
        {
            var items = new List<object>();
            object header = null;
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.GET_COMMITTEE_REPORT", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value = docNum;
                cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                bool isFirst = true;
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    if (isFirst)
                    {
                        header = new
                        {
                            docNum = reader["DOC_NUM"]?.ToString() ?? "",
                            gurNum = reader["GUR_NUM"]?.ToString() ?? "",
                            billNum = reader["BILL_NUM"]?.ToString() ?? "",
                            storeNum = reader["STORE_NUM"]?.ToString() ?? "",
                            docDate = reader["DOC_DATE"] is DBNull ? ""
                                            : Convert.ToDateTime(reader["DOC_DATE"]).ToString("yyyy-MM-dd"),
                            serDate = reader["تاريخ الصرف للتوريد المباشر"]?.ToString() ?? "",
                            note = reader["NOTE"]?.ToString() ?? "",
                            compName = reader["COMP_NAME"]?.ToString() ?? "", 
                            compCode = reader["COMP_CODE"]?.ToString() ?? "",
                            agrmntEndDate = reader["AGRMNT_END_DATE"] is DBNull ? ""
                                            : Convert.ToDateTime(reader["AGRMNT_END_DATE"]).ToString("yyyy-MM-dd"),
                            isAqaba = reader["IS_AQABA"]?.ToString() ?? "0"
                        };
                        isFirst = false;
                    }

                    items.Add(new
                    {
                        itemNum = reader["ITEM_NUM"]?.ToString() ?? "",
                        itemName = reader["ITEM_NAME"]?.ToString() ?? "",
                        countryName = reader["COUNTRY_NAME"]?.ToString() ?? "",
                        qunt = reader["QUNT"]?.ToString() ?? "",
                        price = reader["PRICE"]?.ToString() ?? "",
                        batchNo = reader["BATCH_NO"]?.ToString() ?? "",
                        startDate = reader["START_DATE"] is DBNull ? ""
                                       : Convert.ToDateTime(reader["START_DATE"]).ToString("yyyy-MM-dd"),
                        endDate = reader["END_DATE"] is DBNull ? ""
                                       : Convert.ToDateTime(reader["END_DATE"]).ToString("yyyy-MM-dd"),
                        itemAge = reader["ITEM_AGE"]?.ToString() ?? "",
                        reportDate = reader["تاريخ الضبط"] is DBNull ? ""
                                        : Convert.ToDateTime(reader["تاريخ الضبط"]).ToString("yyyy-MM-dd"),
                        directSupplyDate = reader["تاريخ الصرف للتوريد المباشر"]?.ToString() ?? "",
                        inspectDate = reader["INSPECT_DATE"] is DBNull ? ""
                                       : Convert.ToDateTime(reader["INSPECT_DATE"]).ToString("yyyy-MM-dd"),
                        resultBookNo = reader["RESULT_BOOKNO"]?.ToString() ?? "",
                        resultNote = reader["RESULT_NOTE"]?.ToString() ?? "",
                        provenanceCountry = reader["PROVENANCE_COUNTRY"]?.ToString() ?? "",
                        checkNotes = reader["CHECK_NOTES"]?.ToString() ?? "",
                        testResult = reader["TEST_RESULT"]?.ToString() ?? "",
                        testResultStatus = reader["RESULT"]?.ToString() ?? "",
                        itemSaleTax = reader["ITEM_SALE_TAX"]?.ToString() ?? "0",
                        taxAmount = reader["TAX_AMOUNT"]?.ToString() ?? "0",
                        netAfterTax = reader["NET_AFTER_TAX"]?.ToString() ?? "0",
                        purchasePrice = reader["PURCHASE_PRICE"]?.ToString() ?? "0",
                        totalPurchase = reader["TOTAL_PURCHASE"]?.ToString() ?? "0"
                    });
                }
                return Json(new { success = true, header, items });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
            }
        }
    }
}
