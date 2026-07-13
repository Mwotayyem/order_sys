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
using System.Linq;
using OfficeOpenXml;
using OfficeOpenXml.DataValidation;
using Microsoft.AspNetCore.Http;
using System.IO;

namespace MCE_Electronic_Orders.Controllers
{
    // شاشة رفع المواد بالجملة من ملف Excel — مواد فقط (بدون اتفاقية).
    // التحقق والحفظ all-or-nothing عبر COMMDIV.SP_SAVE_MATERIALS_BULK_DEV
    // (نفس قواعد الإدخال المفردة SP_SAVE_ITEM_FROM_FORM_DEV). أي خطأ => ROLLBACK كامل.
    [Authorize(Roles = "material_entry,enter_materials,upload_materials_bulk,admin")]
    public class MaterialBulkController : Controller
    {
        private readonly string _conn;
        private readonly ModelContext _context;

        public MaterialBulkController(IConfiguration cfg, ModelContext context)
        {
            _conn = cfg.GetConnectionString("DefaultConnection");
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        // قائمة الاتفاقيات للقائمة المنسدلة في الشاشة (رقم - اسم الشركة).
        // تُعيد استخدام البروسيجر الموجود COMMDIV.GET_AGREEMENTS_DDL.
        [HttpGet]
        public async Task<IActionResult> GetAgreements()
        {
            var list = new List<AgreementDdlItem>();
            try
            {
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();

                using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENTS_DDL", con)
                {
                    BindByName = true,
                    CommandType = CommandType.StoredProcedure
                };
                cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    list.Add(new AgreementDdlItem
                    {
                        AgrmntNo = Str(rdr, "AGRMNT_NO"),
                        CompName = Str(rdr, "COMP_NAME"),
                        DisplayText = Str(rdr, "DISPLAY_TEXT")
                    });
                }
                // الواجهة تتوقع a.agrmntNo و a.text
                return Json(new { success = true, items = list.Select(a => new { agrmntNo = a.AgrmntNo, text = a.DisplayText }) });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message, items = list });
            }
        }

        // الحفظ الجماعي — يستدعي البروسيجر (تحقق كامل ثم إدخال أو ROLLBACK).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveBulk([FromBody] MaterialBulkSaveRequest req)
        {
            var res = new MaterialBulkSaveResult();

            if (req?.Items == null || req.Items.Count == 0)
            {
                res.Success = false;
                res.Result = 0;
                res.Message = "لا توجد مواد للرفع";
                return Json(res);
            }

            if (!req.AgrmntNo.HasValue)
            {
                res.Success = false;
                res.Result = 0;
                res.Message = "يجب اختيار الاتفاقية قبل الحفظ";
                return Json(res);
            }

            // تسلسل المواد إلى JSON بمفاتيح camelCase (mainGroup, fullName ...) لتطابق
            // مسارات JSON_TABLE في البروسيجر ($.mainGroup ...). بدون CamelCasePropertyNamesContractResolver
            // يُنتج Newtonsoft أسماء PascalCase (MainGroup ...) فلا تتطابق وتُقرأ كلها NULL.
            var itemsJson = JsonConvert.SerializeObject(req.Items, new JsonSerializerSettings
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver()
            });

            try
            {
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();

                using var cmd = new OracleCommand("COMMDIV.SP_SAVE_MATERIALS_BULK_DEV", con)
                {
                    BindByName = true,
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.Add("p_items_json", OracleDbType.Clob).Value = itemsJson;
                cmd.Parameters.Add("p_agrmnt_no", OracleDbType.Int64).Value =
                    req.AgrmntNo.HasValue ? (object)req.AgrmntNo.Value : DBNull.Value;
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
                    res.Errors.Add(new MaterialBulkError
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

        [HttpGet]
        public IActionResult DownloadTemplate()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("مواد");
            var wsLookups = package.Workbook.Worksheets.Add("Lookups");
            wsLookups.Hidden = eWorkSheetHidden.Hidden;

            // Header columns matching the frontend COLS
            // (رقم المادة تسلسلي، والاسم الكامل/المختصر يُبنيان تلقائياً => غير موجودين في الملف)
            string[] headers = {
                "التصنيف التجاري الرئيسي", "التصنيف التجاري الفرعي", "المستوى 1", "المستوى 2",
                "المستوى 3", "الماركة", "النكهة", "بلد المنشأ", "وحدة الحجم", "السعة",
                "نوع التعبئة", "وحدة الشراء", "وحدة الصرف", "عدد القطع بالكرتونة",
                "الباركود", "نوع الباركود", "نوع السعر", "الضريبة", "نسبة الربح", "سعر البيع", "سعر الشراء", "نسبة ربح المؤسسة"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                ws.Cells[1, i + 1].Value = headers[i];
                ws.Cells[1, i + 1].Style.Font.Bold = true;
                ws.Column(i + 1).Width = Math.Max(15, headers[i].Length + 4);
            }

            // Populate Lookups Sheet
            int colMain = 1, colSub = 2, colG1 = 3, colG2 = 4, colG3 = 5;
            int colBrand = 6, colFlavor = 7, colCountry = 8, colVolume = 9, colPack = 10;
            int colMeas = 11, colBarType = 12, colPriceType = 13;

            // قوائم الـ lookup عبر بروسيجرات (كل واحدة تُرجع CODE_VAL + DESC_VAL)
            var mainGroups = GetLookupList("COMMDIV.SP_LK_MAIN_GROUPS");
            var subGroups = GetLookupList("COMMDIV.SP_LK_SUB_GROUPS");
            var g1 = GetLookupList("COMMDIV.SP_LK_GROUP1");
            var g2 = GetLookupList("COMMDIV.SP_LK_GROUP2");
            var g3 = GetLookupList("COMMDIV.SP_LK_GROUP3");

            var brands = GetLookupList("COMMDIV.SP_LK_BRANDS");
            var flavors = GetLookupList("COMMDIV.SP_LK_FLAVORS");
            var countries = GetLookupList("COMMDIV.SP_LK_COUNTRIES");
            var volumes = GetLookupList("COMMDIV.SP_LK_VOLUMES");
            var packs = GetLookupList("COMMDIV.SP_LK_PACKS");
            var measurements = GetLookupList("COMMDIV.SP_LK_MEASUREMENTS");
            var barcodeTypes = GetLookupList("COMMDIV.SP_LK_BARCODE_TYPES");
            var priceTypes = GetLookupList("COMMDIV.SP_LK_PRICE_TYPES");

            Action<int, List<string>> fillLookup = (col, list) => {
                for (int i = 0; i < list.Count; i++) wsLookups.Cells[i + 1, col].Value = list[i];
            };

            fillLookup(colMain, mainGroups);
            fillLookup(colSub, subGroups);
            fillLookup(colG1, g1);
            fillLookup(colG2, g2);
            fillLookup(colG3, g3);
            fillLookup(colBrand, brands);
            fillLookup(colFlavor, flavors);
            fillLookup(colCountry, countries);
            fillLookup(colVolume, volumes);
            fillLookup(colPack, packs);
            fillLookup(colMeas, measurements);
            fillLookup(colBarType, barcodeTypes);
            fillLookup(colPriceType, priceTypes);

            // Add Data Validations to "مواد" sheet
            Action<string, int, int> addValidation = (colLetter, lookupCol, count) => {
                if (count == 0) return;
                var val = ws.DataValidations.AddListValidation($"{colLetter}2:{colLetter}1000");
                string lookupLetter = GetExcelColumnName(lookupCol);
                val.Formula.ExcelFormula = $"Lookups!${lookupLetter}$1:${lookupLetter}${count}";
            };

            // أعمدة المادة (رقم المادة محذوف => يبدأ من A)
            addValidation("A", colMain, mainGroups.Count);
            addValidation("B", colSub, subGroups.Count);
            addValidation("C", colG1, g1.Count);
            addValidation("D", colG2, g2.Count);
            addValidation("E", colG3, g3.Count);
            addValidation("F", colBrand, brands.Count);
            addValidation("G", colFlavor, flavors.Count);
            addValidation("H", colCountry, countries.Count);
            addValidation("I", colVolume, volumes.Count);
            addValidation("K", colPack, packs.Count);
            addValidation("L", colMeas, measurements.Count); // purchaseUnit
            addValidation("M", colMeas, measurements.Count); // issueUnit
            // أعمدة الباركود/السعر (بعد حذف عمودَي الاسم أصبحت P و Q)
            addValidation("P", colBarType, barcodeTypes.Count);   // نوع الباركود
            addValidation("Q", colPriceType, priceTypes.Count);   // نوع السعر

            // عمود الباركود (O = العمود 15) نصّي حتى لا يحوّله إكسل لصيغة علمية
            ws.Column(15).Style.Numberformat.Format = "@";
            ws.Cells["O2:O1000"].Style.Numberformat.Format = "@";

            var stream = new MemoryStream();
            package.SaveAs(stream);
            stream.Position = 0;
            string excelName = $"نموذج_رفع_المواد_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", excelName);
        }

        private string GetExcelColumnName(int columnNumber)
        {
            int dividend = columnNumber;
            string columnName = String.Empty;
            int modulo;

            while (dividend > 0)
            {
                modulo = (dividend - 1) % 26;
                columnName = Convert.ToChar(65 + modulo).ToString() + columnName;
                dividend = (int)((dividend - modulo) / 26);
            }
            return columnName;
        }

        // خرائط (كود => وصف) للقوائم اللازمة لبناء اسم المادة في الواجهة
        // (نفس منطق شاشة MaterialEntry: subGroup/brand/flavor/volume/pack/country).
        [HttpGet]
        public IActionResult GetLookups()
        {
            try
            {
                return Json(new
                {
                    success = true,
                    subGroup = GetLookupMap("COMMDIV.SP_LK_SUB_GROUPS"),
                    brandCode = GetLookupMap("COMMDIV.SP_LK_BRANDS"),
                    falvorCode = GetLookupMap("COMMDIV.SP_LK_FLAVORS"),
                    countryCode = GetLookupMap("COMMDIV.SP_LK_COUNTRIES"),
                    volumeCode = GetLookupMap("COMMDIV.SP_LK_VOLUMES"),
                    packCode = GetLookupMap("COMMDIV.SP_LK_PACKS")
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // استدعاء بروسيجر lookup يُرجع (CODE_VAL, DESC_VAL) كقاموس code => desc
        private Dictionary<string, string> GetLookupMap(string procName)
        {
            var map = new Dictionary<string, string>();
            using var con = new OracleConnection(_conn);
            con.Open();
            using var cmd = new OracleCommand(procName, con)
            {
                BindByName = true,
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
            {
                string code = rdr["CODE_VAL"]?.ToString();
                string desc = rdr["DESC_VAL"]?.ToString();
                if (!string.IsNullOrEmpty(code)) map[code] = desc;
            }
            return map;
        }

        // استدعاء بروسيجر lookup يُرجع (CODE_VAL, DESC_VAL) وإرجاع List<"code - desc">
        private List<string> GetLookupList(string procName)
        {
            var list = new List<string>();
            using var con = new OracleConnection(_conn);
            con.Open();
            using var cmd = new OracleCommand(procName, con)
            {
                BindByName = true,
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
            {
                string code = rdr["CODE_VAL"]?.ToString();
                string desc = rdr["DESC_VAL"]?.ToString();
                list.Add($"{code} - {desc}");
            }
            return list;
        }

        // ===== أدوات مساعدة =====
        private int GetUserId()
        {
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
