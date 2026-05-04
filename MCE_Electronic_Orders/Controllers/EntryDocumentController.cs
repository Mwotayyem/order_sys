using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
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

        public EntryDocumentController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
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

        /// <summary>
        /// عرض صفحة معاينة مادة واحدة بناء على رقم المادة ورقم المستند
        /// </summary>
        [HttpGet("InspectItem")]
        public async Task<IActionResult> InspectItem(string itemNum, int docNum)
        {
            var result = new List<dynamic>();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                using var cmd = new OracleCommand("ARMYINV.GET_INSPECT_ITEM_DTLS", conn);
                cmd.CommandType = System.Data.CommandType.StoredProcedure;
                cmd.Parameters.Add(new OracleParameter("p_doc_num", OracleDbType.Decimal) { Value = docNum });
                cmd.Parameters.Add(new OracleParameter("p_item_num", OracleDbType.Varchar2) { Value = itemNum });
                cmd.Parameters.Add(new OracleParameter("p_result", OracleDbType.RefCursor) { Direction = System.Data.ParameterDirection.Output });

                var items = new List<dynamic>();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    dynamic obj = new System.Dynamic.ExpandoObject();
                    obj.itemNum  = !reader.IsDBNull(0) ? reader.GetValue(0).ToString() : "";
                    obj.qunt     = !reader.IsDBNull(1) ? reader.GetValue(1).ToString() : "";
                    obj.cuntNum  = !reader.IsDBNull(2) ? reader.GetValue(2).ToString() : "";
                    obj.itemName = !reader.IsDBNull(3) ? reader.GetValue(3).ToString() : "";
                    obj.fullName = !reader.IsDBNull(4) ? reader.GetValue(4).ToString() : "";
                    obj.country  = !reader.IsDBNull(5) ? reader.GetValue(5).ToString() : "";
                    obj.docDate  = !reader.IsDBNull(6) ? Convert.ToDateTime(reader.GetValue(6)).ToString("yyyy-MM-dd") : "";
                    obj.billNum  = !reader.IsDBNull(7) ? reader.GetValue(7).ToString() : "";
                    obj.compName = !reader.IsDBNull(8) ? reader.GetValue(8).ToString() : "";
                    obj.batchNo  = !reader.IsDBNull(9) ? reader.GetValue(9).ToString() : "";
                    obj.startDate = !reader.IsDBNull(10) ? Convert.ToDateTime(reader.GetValue(10)).ToString("yyyy-MM-dd") : "";
                    obj.endDate   = !reader.IsDBNull(11) ? Convert.ToDateTime(reader.GetValue(11)).ToString("yyyy-MM-dd") : "";
                    obj.resultDate= !reader.IsDBNull(12) ? Convert.ToDateTime(reader.GetValue(12)).ToString("yyyy-MM-dd") : "";
                    obj.provCountry= !reader.IsDBNull(13) ? reader.GetValue(13).ToString() : "";
                    obj.checkNotes = !reader.IsDBNull(14) ? reader.GetValue(14).ToString() : "";
                    obj.checkQty   = !reader.IsDBNull(15) ? reader.GetValue(15).ToString() : "";
                    
                    items.Add(obj);
                }

                ViewBag.Items   = items;
                ViewBag.DocNum  = docNum;
                ViewBag.ItemNum = itemNum;
                ViewBag.PrintDate = DateTime.Now.ToString("yyyy-MM-dd");

                return View();
            }
            catch (Exception ex)
            {
                ViewBag.Error = "حدث خطأ: " + ex.Message;
                ViewBag.Items = new List<object>();
                return View();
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
        public async Task<IActionResult> QueryHistTran(string dateFrom, string dateTo, int store, int company)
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

                cmd.Parameters.Add("p_date_from", OracleDbType.Date).Value = dtFrom;
                cmd.Parameters.Add("p_date_to", OracleDbType.Date).Value = dtTo.AddDays(1);
                cmd.Parameters.Add("p_store", OracleDbType.Decimal).Value = store;
                cmd.Parameters.Add("p_company", OracleDbType.Decimal).Value = company;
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
                return BadRequest(new { success = false, error = "البيانات المرسلة فارغة" });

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
                return Json(new { success = false, error = $"خطأ أثناء الحفظ: {ex.Message}" });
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

        #endregion

        /// <summary>
        /// جلب قائمة الفواتير/المستندات
        /// </summary>
        [HttpGet("GetDocumentListAPI")]
        public async Task<IActionResult> GetDocumentListAPI()
        {
            var result = new List<object>();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new OracleCommand("ARMYINV.GET_ENTRY_DOCUMENT_LIST", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("p_flag", OracleDbType.Decimal).Value = 1;
                cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new
                    {
                        docNum = !reader.IsDBNull(0) ? reader.GetValue(0).ToString() : "",
                        billNum = !reader.IsDBNull(1) ? reader.GetValue(1).ToString() : "",
                        compName = !reader.IsDBNull(2) ? reader.GetValue(2).ToString() : "",
                        docDate = !reader.IsDBNull(3) ? Convert.ToDateTime(reader.GetValue(3)).ToString("yyyy-MM-dd") : ""
                    });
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
                        docDate = !reader.IsDBNull(3) ? Convert.ToDateTime(reader.GetValue(3)).ToString("yyyy-MM-dd") : ""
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
                cmd.Parameters.Add("p_doc_num", OracleDbType.Decimal).Value  = docNum;
                cmd.Parameters.Add("p_flag",    OracleDbType.Decimal).Value  = flag;
                cmd.Parameters.Add("p_note",    OracleDbType.Varchar2).Value = note ?? "";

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
                cmd.Parameters.Add("p_doc_num",  OracleDbType.Decimal).Value  = docNum;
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

        [HttpGet("PrintCommitteeReport")]
        public IActionResult PrintCommitteeReport(int docNum)
        {
            ViewBag.DocNum = docNum;
            return View();
        }

        /// <summary>
        /// جلب قائمة المستندات المعتمدة FLAG=3
        /// </summary>
        [HttpGet("GetApprovedDocumentListAPI")]
        public async Task<IActionResult> GetApprovedDocumentListAPI()
        {
            var result = new List<object>();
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
                    result.Add(new
                    {
                        docNum   = !reader.IsDBNull(0) ? reader.GetValue(0).ToString() : "",
                        gurNum   = !reader.IsDBNull(1) ? reader.GetValue(1).ToString() : "",
                        billNum  = !reader.IsDBNull(2) ? reader.GetValue(2).ToString() : "",
                        compName = !reader.IsDBNull(3) ? reader.GetValue(3).ToString() : "",
                        docDate  = !reader.IsDBNull(4) ? Convert.ToDateTime(reader.GetValue(4)).ToString("yyyy-MM-dd") : "",
                        sarfDate = !reader.IsDBNull(5) ? Convert.ToDateTime(reader.GetValue(5)).ToString("yyyy-MM-dd") : "",
                        note     = !reader.IsDBNull(6) ? reader.GetValue(6).ToString() : "",
                        recUser  = !reader.IsDBNull(7) ? reader.GetValue(7).ToString() : ""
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
        /// جلب بيانات ضبط لجنة الاستلام الكاملة لمستند واحد
        /// </summary>
        [HttpGet("GetCommitteeReport")]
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
                cmd.Parameters.Add("p_result",  OracleDbType.RefCursor).Direction = ParameterDirection.Output;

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
                            agrmntEndDate = reader["AGRMNT_END_DATE"] is DBNull ? ""
                                            : Convert.ToDateTime(reader["AGRMNT_END_DATE"]).ToString("yyyy-MM-dd")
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
                        testResultStatus = reader["RESULT"]?.ToString() ?? ""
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
