using MCE_Electronic_Orders.Models;
using MCE_Electronic_Orders.Models; // AppUser
using MCE_Electronic_Orders.Models.VoucherReceipt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "view_voucher_receipts,admin,Marketsales")]
    public class VoucherReceiptController : Controller
    {
        private readonly string _connCommdiv;
        private readonly UserManager<AppUser> _userManager;
        private string _tmpErrorMsg = "";

        // متغير للاتصال الديناميكي بناءً على IP السوق
        private string _dynamicConnOrion;

        public VoucherReceiptController(
            IConfiguration configuration,
            UserManager<AppUser> userManager)
        {
            // القيمة الافتراضية للاتصال (سيتم تحديثها ديناميكياً في Index)
            _dynamicConnOrion = configuration.GetConnectionString("DefaultConnection1");
            _connCommdiv = configuration.GetConnectionString("DefaultConnection");
            _userManager = userManager;
        }

        // GET: VoucherReceipt/Index
        public async Task<IActionResult> Index()

        {
            // ✅ جلب المستخدم الحالي
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);

            if (currentUser == null)
                return RedirectToAction("Login", "Account");

            string branchId = currentUser.BRANCHID;
            int userType = currentUser.USERTYPE;

            bool isMarketUser = userType == 1;
            bool isAdmin = !isMarketUser;

            // ✅ جلب IP السوق وبناء الاتصال الديناميكي
            string marketIp = GetMarketIpAddress(branchId);
            if (!string.IsNullOrEmpty(marketIp))
            {
                _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
            }

            // إذا بدك تستخدمهم لاحقًا
            ViewBag.BranchId = branchId;
            ViewBag.IsMarketUser = isMarketUser;
            ViewBag.MarketIP = marketIp; // لعرض الـ IP في الصفحة إن أردت

            return await LoadVoucherData();
        }

        // 📌 جلب IP السوق من جدول COMMDIV.MARKETS
        private string GetMarketIpAddress(string storeCode)
        {
            var sessionIp = HttpContext.Session.GetString("SelectedMarketIp");
            if (!string.IsNullOrEmpty(sessionIp)) return sessionIp;

            try
            {
                if (string.IsNullOrEmpty(storeCode))
                    return null;

                var map = new Dictionary<string, string>
                {
                    { "2", "216" },
                    { "3", "202" },
                    { "4", "100" },
                    { "7", "225" },
                    { "8", "132" }
                };
                string mappedStoreCode = map.ContainsKey(storeCode) ? map[storeCode] : storeCode;

                string sql = @"
                    SELECT IP_ADDRESS 
                    FROM COMMDIV.MARKETS 
                    WHERE STORE_CODE = :storeCode 
                    AND ACTIVE_FLAG = 1
                    AND ROWNUM = 1";

                using var conn = new OracleConnection(_connCommdiv);
                conn.Open();
                using var cmd = new OracleCommand(sql, conn);
                cmd.Parameters.Add("storeCode", OracleDbType.Varchar2).Value = mappedStoreCode;

                object result = cmd.ExecuteScalar();
                return result?.ToString();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطأ في جلب IP السوق: {ex.Message}");
                return null;
            }
        }

        private string GetMarketName(string storeCode)
        {
            try
            {
                if (string.IsNullOrEmpty(storeCode))
                    return "";

                string sql = @"
                    SELECT MARKET_NAME 
                    FROM COMMDIV.MARKETS 
                    WHERE STORE_CODE = :storeCode 
                    AND ROWNUM = 1";

                using var conn = new OracleConnection(_connCommdiv);
                conn.Open();
                using var cmd = new OracleCommand(sql, conn);
                cmd.Parameters.Add("storeCode", OracleDbType.Varchar2).Value = storeCode;

                object result = cmd.ExecuteScalar();
                return result != null ? result.ToString() : "";
            }
            catch
            {
                return "";
            }
        }

        // 📌 بناء Connection String ديناميكي بناءً على IP
        private string BuildDynamicConnectionString(string ipAddress)
        {
            return $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={ipAddress})(PORT=1521)))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;";
        }


        // POST: VoucherReceipt/LoadStoreInvoice
        [HttpPost]
        public async Task<IActionResult> LoadStoreInvoice(int dayNo)
        {
            // ✅ جلب المستخدم
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            if (currentUser == null) return RedirectToAction("Login", "Account");

            string branchId = currentUser.BRANCHID;

            // ✅ جلب IP وبناء الاتصال
            string marketIp = GetMarketIpAddress(branchId);
            if (string.IsNullOrEmpty(marketIp))
            {
                TempData["Message"] = $"❌ خطأ: لم يتم العثور على IP للفرع {branchId}.";
                return RedirectToAction("Index");
            }

            _dynamicConnOrion = BuildDynamicConnectionString(marketIp);

            // ✅ حساب التواريخ
            string dat1Str = DateTime.Now.AddMonths(-1).ToString("dd/MM/yyyy");
            string dat2Str = DateTime.Now.AddHours(-10).ToString("dd/MM/yyyy HH:mm:ss");

            // ✅ دالة مساعدة لتحويل OracleDecimal بأمان
            static int SafeOracleInt(object val)
            {
                if (val == null || val is DBNull) return 0;
                if (val is Oracle.ManagedDataAccess.Types.OracleDecimal od)
                    return od.IsNull ? 0 : (int)od.Value;
                // fallback للحالات غير المتوقعة
                return Convert.ToInt32(val);
            }

            // ✅ دالة مساعدة لقراءة OracleString بأمان
            static string SafeOracleString(object val, string defaultVal = "UNKNOWN")
            {
                if (val == null || val is DBNull) return defaultVal;
                if (val is Oracle.ManagedDataAccess.Types.OracleString os)
                    return os.IsNull ? defaultVal : os.Value;
                return val.ToString() ?? defaultVal;
            }

            try
            {
                using var conn = new OracleConnection(_dynamicConnOrion);
                await conn.OpenAsync();

                using var cmd = new OracleCommand("ORION.LOAD_STORE_INVOICE", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                // ✅ IN Parameter
                cmd.Parameters.Add("p_branch_id", OracleDbType.Varchar2).Value = branchId;

                // ✅ OUT Parameters
                var pRowsInserted = new OracleParameter("p_rows_inserted", OracleDbType.Int32)
                { Direction = ParameterDirection.Output };
                var pDiffBefore = new OracleParameter("p_diff_before", OracleDbType.Int32)
                { Direction = ParameterDirection.Output };
                var pDiffAfter = new OracleParameter("p_diff_after", OracleDbType.Int32)
                { Direction = ParameterDirection.Output };
                var pGroupCount = new OracleParameter("p_group_count", OracleDbType.Int32)
                { Direction = ParameterDirection.Output };
                var pMessage = new OracleParameter("p_message", OracleDbType.Varchar2, 500)
                { Direction = ParameterDirection.Output };

                cmd.Parameters.Add(pRowsInserted);
                cmd.Parameters.Add(pDiffBefore);
                cmd.Parameters.Add(pDiffAfter);
                cmd.Parameters.Add(pGroupCount);
                cmd.Parameters.Add(pMessage);

                await cmd.ExecuteNonQueryAsync();

                // ✅ قراءة النتائج بأمان مع تسجيل القيم الخام للتشخيص
                string rawMessage = pMessage.Value?.GetType().Name ?? "null";
                string rawRowsInserted = pRowsInserted.Value?.GetType().Name ?? "null";

                string message = SafeOracleString(pMessage.Value, "UNKNOWN");
                int rowsInserted = SafeOracleInt(pRowsInserted.Value);
                int diffBefore = SafeOracleInt(pDiffBefore.Value);
                int diffAfter = SafeOracleInt(pDiffAfter.Value);
                int groupCount = SafeOracleInt(pGroupCount.Value);

                // ✅ رسالة تشخيص تظهر أنواع القيم الفعلية القادمة من Oracle
                //TempData["DebugInfo"] =
                //    $"🔍 [DEBUG] أنواع القيم من Oracle:\n" +
                //    $"  p_message      → Type: {rawMessage}      | Value: '{message}'\n" +
                //    $"  p_rows_inserted→ Type: {rawRowsInserted} | Value: {rowsInserted}\n" +
                //    $"  p_diff_before  → Type: {pDiffBefore.Value?.GetType().Name ?? "null"} | Value: {diffBefore}\n" +
                //    $"  p_diff_after   → Type: {pDiffAfter.Value?.GetType().Name ?? "null"} | Value: {diffAfter}\n" +
                //    $"  p_group_count  → Type: {pGroupCount.Value?.GetType().Name ?? "null"} | Value: {groupCount}";

                // ✅ استدعاء RunNotEquale_Voucher حسب الحالة
                if (message == "NO_NEW_WITH_DIFF")
                {
                    RunNotEquale_Voucher(branchId, dat1Str, dat2Str);
                }
                if (message == "SUCCESS" && diffAfter > 0)
                {
                    RunNotEquale_Voucher(branchId, dat1Str, dat2Str);
                }

                // ✅ بناء رسالة العرض
                TempData["Message"] = message switch
                {
                    "SUCCESS" =>
                        $"✅ تمت العملية بنجاح\n" +
                        $"📊 عدد مجموعات الفواتير : {groupCount}\n" +
                        $"➕ تم إدراج : {rowsInserted} سجل\n" +
                        $"⚠️ فروقات قبل الإدراج : {diffBefore}\n" +
                        $"⚠️ فروقات بعد الإدراج : {diffAfter}",

                    "NO_NEW_WITH_DIFF" =>
                        $"⚠️ لا توجد فواتير جديدة، لكن توجد فروقات: {diffBefore} فاتورة. الفرع: {branchId}",

                    "NO_NEW_NO_DIFF" =>
                        $"ℹ️ لا توجد فواتير جديدة أو فروقات. الفرع: {branchId}",

                    "DUPLICATE_KEY" =>
                        "⚠️ تم منع تكرار بيانات (Duplicate Key).",

                    "DB_LINK_ERROR" =>
                        "❌ خطأ: Database Link غير موجود أو غير صحيح.",

                    var err when err.StartsWith("ERROR:") =>
                        $"❌ {err}",

                    _ =>
                        $"⚠️ استجابة غير معروفة: {message}"
                };
            }
            catch (OracleException oex)
            {
                // ✅ رسالة Oracle مفصّلة مع رقم الخطأ والمكان
                TempData["Message"] = oex.Number switch
                {
                    2019 => "❌ خطأ: Database Link غير موجود أو غير صحيح.",
                    1 => "⚠️ تم منع تكرار بيانات (Duplicate Key).",
                    _ => $"❌ خطأ Oracle [{oex.Number}]: {oex.Message}"
                };

                TempData["DebugInfo"] =
                    $"🔴 [OracleException]\n" +
                    $"  Number  : {oex.Number}\n" +
                    $"  Message : {oex.Message}\n" +
                    $"  Source  : {oex.Source}\n" +
                    $"  Proc    : ORION.LOAD_STORE_INVOICE\n" +
                    $"  Branch  : {branchId}";
            }
            catch (FormatException fex)
            {
                // ✅ هذا هو الخطأ الأصلي - تحويل قيمة Oracle فشل
                TempData["Message"] =
                    $"❌ خطأ في تحويل البيانات القادمة من Oracle.\n" +
                    $"السبب: {fex.Message}";

                TempData["DebugInfo"] =
                    $"🔴 [FormatException] - الخطأ الأصلي الذي كنت تواجهه!\n" +
                    $"  المشكلة : فشل Convert.ToInt32() على قيمة OracleDecimal\n" +
                    $"  Message : {fex.Message}\n" +
                    $"  Source  : {fex.Source}\n" +
                    $"  Stack   :\n{fex.StackTrace}";
            }
            catch (InvalidCastException icex)
            {
                // ✅ خطأ casting على أنواع Oracle
                TempData["Message"] =
                    $"❌ خطأ في نوع البيانات القادمة من Oracle.\n" +
                    $"السبب: {icex.Message}";

                TempData["DebugInfo"] =
                    $"🔴 [InvalidCastException]\n" +
                    $"  المشكلة : نوع القيمة غير متوقع من Oracle Parameter\n" +
                    $"  Message : {icex.Message}\n" +
                    $"  Source  : {icex.Source}\n" +
                    $"  Stack   :\n{icex.StackTrace}";
            }
            catch (Exception ex)
            {
                // ✅ أي خطأ آخر مع تفاصيل كاملة
                TempData["Message"] =
                    $"❌ خطأ غير متوقع: {ex.Message}";

                TempData["DebugInfo"] =
                    $"🔴 [Exception] النوع: {ex.GetType().Name}\n" +
                    $"  Message        : {ex.Message}\n" +
                    $"  InnerException : {ex.InnerException?.Message ?? "لا يوجد"}\n" +
                    $"  Source         : {ex.Source}\n" +
                    $"  Stack          :\n{ex.StackTrace}";
            }

            return RedirectToAction("Index");
        }        // 📌 دالة حفظ بيانات الفاتورة
        // POST: VoucherReceipt/ProcessInvoiceReceipt - معدل حسب كود VB
        [HttpPost]
        public async Task<IActionResult> ProcessInvoiceReceipt([FromForm] List<string> selectedVouchers)
        {
            // ✅ تهيئة الاتصال الديناميكي
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            if (currentUser == null) return RedirectToAction("Login", "Account");

            string branchId = currentUser.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);

            if (!string.IsNullOrEmpty(marketIp))
            {
                _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
            }
            else
            {
                TempData["Message"] = $"❌ خطأ: لم يتم العثور على عنوان IP للفرع {branchId}.";
                return RedirectToAction("Index");
            }

            int processedCount = 0;
            int skippedCount = 0;
            string currentVoucher = "";
            var errorMessages = new List<string>();

            try
            {
                if (selectedVouchers == null || !selectedVouchers.Any())
                {
                    TempData["Message"] = "⚠️ الرجاء اختيار فاتورة واحدة على الأقل";
                    return RedirectToAction("Index");
                }

                foreach (var voucher in selectedVouchers)
                {
                    currentVoucher = voucher;
                    try
                    {
                        // 1. جلب بيانات الفاتورة أولاً للحصول على UNIT والسنة
                        string sqlGetUnitAndYear = $@"
                    SELECT HIS_UNIT, TO_CHAR(HIS_ENTER_DATE, 'YYYY') AS INVOICE_YEAR
                    FROM ORION.IN_HIST_TRAN 
                    WHERE HIS_VOUCHER = '{voucher}' 
                    AND ROWNUM = 1";

                        DataTable unitYearData = GetDataTable(sqlGetUnitAndYear, _dynamicConnOrion);

                        if (unitYearData.Rows.Count == 0)
                        {
                            errorMessages.Add($"لا توجد بيانات للفاتورة رقم {voucher}");
                            skippedCount++;
                            continue;
                        }

                        string unit = unitYearData.Rows[0]["HIS_UNIT"].ToString();
                        string currentYear = unitYearData.Rows[0]["INVOICE_YEAR"].ToString();

                        if (string.IsNullOrEmpty(unit))
                        {
                            errorMessages.Add($"لا توجد بيانات صحيحة للفاتورة رقم {voucher}");
                            skippedCount++;
                            continue;
                        }

                        // 2. فحص وجود الفاتورة مسبقاً في جدول الترحيل (مع السنة)
                        string checkDuplicateSql = $@"
                    SELECT COUNT(*) 
                    FROM ORION.IN_VCHHDR_TRANS 
                    WHERE VCHT_BRANCH_INVOICE_NO = '{voucher}'
                    AND VCHT_YEAR = '{currentYear}'";

                        int duplicateCount = GetScalarValueSafe<int>(checkDuplicateSql, _dynamicConnOrion);

                        if (duplicateCount > 0)
                        {
                            errorMessages.Add($"الفاتورة رقم {voucher} للسنة {currentYear} تم ترحيلها مسبقاً");
                            skippedCount++;
                            continue;
                        }

                        // 3. فحص تطابق المبالغ
                        string checkSumSql = $@"
SELECT COUNT(*)
FROM (
    SELECT
        NVL(o.HIS_STNO, a.HIS_STNO) AS ITEM_NO,
        NVL(o.TOTAL_PRICE, 0) AS ORION_TOTAL,
        NVL(a.TOTAL_PRICE, 0) AS ARMYINV_TOTAL
    FROM
    (
        SELECT
            HIS_STNO,
            ROUND(SUM(HIS_TOT_PRICE), 2) TOTAL_PRICE
        FROM ORION.IN_HIST_TRAN
        WHERE HIS_VOUCHER = '{voucher}'
        GROUP BY HIS_STNO
    ) o
    FULL OUTER JOIN
    (
        SELECT
            HIS_STNO,
            ROUND(SUM(HIS_TOT_PRICE), 2) TOTAL_PRICE
        FROM ARMYINV.HIST_TRAN@Commdiv
        WHERE HIS_VOUCHER = '{voucher}'
          AND (HIS_UNIT = {unit} OR HIS_STORE = {unit})
        GROUP BY HIS_STNO
    ) a
        ON o.HIS_STNO = a.HIS_STNO
    WHERE ABS(
            NVL(o.TOTAL_PRICE,0)
          - NVL(a.TOTAL_PRICE,0)
          ) > 0.01
)";

                        int notEqual = GetScalarValueSafe<int>(checkSumSql, _dynamicConnOrion);

                        if (notEqual > 0)
                        {
                            errorMessages.Add($"الفاتورة رقم {voucher} غير متطابقة، اضغط على 'تحديث' ثم المحاولة مرة أخرى");
                            skippedCount++;
                            continue;
                        }

                        // 4. فحص حالة الفلاج
                        string checkFlagSql = $@"
                    SELECT COUNT(*) 
                    FROM ORION.IN_HIST_TRAN 
                    WHERE HIS_VOUCHER = '{voucher}' 
                    AND HIS_FLAG = 1";

                        int flaggedCount = GetScalarValueSafe<int>(checkFlagSql, _dynamicConnOrion);

                        if (flaggedCount > 0)
                        {
                            errorMessages.Add($"الفاتورة رقم {voucher} تم معالجتها مسبقاً (FLAG = 1)");
                            skippedCount++;
                            continue;
                        }

                        // 5. جلب بيانات الفاتورة الكاملة
                        string sqlHeader = $@"
                    SELECT HIS_DOCID, HIS_VOUCHER, HIS_PHONE, HIS_UNIT, HIS_STORE, 
                           HIS_ENTER_DATE, SUM(HIS_TOT_PRICE) AS HIS_TOT_PRICE, 
                           SUM(HIS_QTY) AS Qty_Tot
                    FROM ORION.IN_HIST_TRAN
                    WHERE HIS_VOUCHER = '{voucher}'
                    GROUP BY HIS_DOCID, HIS_VOUCHER, HIS_PHONE, HIS_UNIT, HIS_STORE, HIS_ENTER_DATE";

                        DataTable headerData = GetDataTable(sqlHeader, _dynamicConnOrion);

                        string sqlItems = $@"
SELECT
    HIS_DOCID,
    HIS_STNO,
    HIS_VOUCHER,
    HIS_PHONE,
    HIS_QTY,
    HIS_CAP,
    HIS_PRICE,
    HIS_TOT_PRICE,
    DECODE(
        HIS_STORE,
        '100', 4,
        '216', 2,
        '203', 3,
        '225', 7,
        '132', 8,
        HIS_STORE
    ) AS HIS_STORE,
    DECODE(
        HIS_UNIT,
        100, 4,
        216, 2,
        203, 3,
        225, 7,
        132, 8,
        HIS_UNIT
    ) AS HIS_UNIT,
    HIS_ENTER_DATE,
    HIS_FLAG
FROM ORION.IN_HIST_TRAN
WHERE HIS_VOUCHER = '{voucher}'
";

                        DataTable itemsData = GetDataTable(sqlItems, _dynamicConnOrion);

                        // 6. حفظ البيانات
                        if (SaveInvoiceDataImproved(headerData, itemsData, voucher))
                        {
                            processedCount++;

                            // 7. تحديث الفلاج بعد الحفظ الناجح
                            string updateFlagSql = $@"
                        UPDATE ORION.IN_HIST_TRAN 
                        SET HIS_FLAG = 1 
                        WHERE HIS_VOUCHER = '{voucher}'";

                            int updateResult = ExecuteNonQuery(updateFlagSql, _dynamicConnOrion);

                            if (updateResult == 0)
                            {
                                errorMessages.Add($"تحذير: لم يتم تحديث حالة الفاتورة {voucher} بشكل صحيح");
                            }
                        }
                        else
                        {
                            errorMessages.Add($"فشل حفظ الفاتورة رقم {voucher}: {_tmpErrorMsg}");
                            skippedCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        errorMessages.Add($"خطأ في معالجة الفاتورة {voucher}: {ex.Message}");
                        skippedCount++;
                    }
                }

                // 8. عرض النتائج
                string resultMessage = $@"
✅ تم الانتهاء من المعالجة:
📊 الفواتير المرحلة: {processedCount}
⚠️ الفواتير المتجاهلة: {skippedCount}";

                if (errorMessages.Any())
                {
                    resultMessage += "\n\n🔴 التفاصيل:\n" + string.Join("\n", errorMessages);
                }

                TempData["Message"] = resultMessage;
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"❌ خطأ عام في معالجة الفاتورة رقم: {currentVoucher}\n{ex.Message}";
            }

            return RedirectToAction("Index");
        }
        // دالة حفظ محسنة تطابق منطق VB
        private bool SaveInvoiceDataImproved(DataTable headerData, DataTable itemsData, string invoiceNumber)
        {
            OracleTransaction transaction = null;
            OracleConnection conn = null;

            try
            {
                if (headerData == null || headerData.Rows.Count == 0)
                {
                    _tmpErrorMsg = "لا توجد بيانات رأس للفاتورة " + invoiceNumber;
                    return false;
                }

                conn = new OracleConnection(_dynamicConnOrion);
                conn.Open();
                transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted);

                int branchNo = GetBranchNo1();
                int currentYear = DateTime.Now.Year;
                int stationNo = GetStationNo();
                int userId = GetUserId();

                var headerRow = headerData.Rows[0];
                string docId = headerRow["HIS_DOCID"].ToString();
                string hisUnit = ApplyBranchDecode(headerRow["HIS_UNIT"].ToString());
                string hisStore = ApplyBranchDecode(headerRow["HIS_STORE"].ToString());

                string voucherType = DetermineVoucherType(docId, hisUnit, hisStore, branchNo);
                int serial = GetNewSerial(voucherType, currentYear, branchNo);

                var stores = GetStoreInfo(voucherType);

                string storeFrom = stores.Item1;
                string storeTo = stores.Item2;
                if (string.IsNullOrEmpty(storeFrom) || string.IsNullOrEmpty(storeTo))
                {
                    _tmpErrorMsg = $"تعذر تحديد المخزن: storeFrom='{storeFrom}', storeTo='{storeTo}', VoucherType='{voucherType}', BranchNo={branchNo}";
                    return false;
                }
                decimal totalQty = 0;
                decimal totalInvoiceSum = 0;
                if (itemsData != null && itemsData.Rows.Count > 0)
                {
                    foreach (DataRow item in itemsData.Rows)
                    {
                        decimal qty = Convert.ToDecimal(item["HIS_QTY"]);
                        decimal price = Convert.ToDecimal(item["HIS_PRICE"]);
                        totalQty += qty;
                        totalInvoiceSum += (qty * price); // حساب إجمالي كل صنف
                    }
                }

                // ============================================================
                // 1) INSERT HEADER
                // ============================================================

                string sqlInsertHeader = @"
INSERT INTO ORION.IN_VCHHDR_TRANS (
    VCHT_TYPE, VCHT_YEAR, VCHT_SERIAL, VCHT_BRANCHNO, VCHT_BRANCHNO_TO,
    VCHT_CURRENTDATE, VCHT_INVOICE_DATE, VCHT_STATUS, VCHT_STATION_NO, MODIFIED_DATE,
    VCHT_INVOICE_SUM, VCHT_STORE, VCHT_STORE_TO, VCHT_PRINT_COUNT,
    VCHT_PRINTED, VCHT_TOTAL_QTY, VCHT_ISTRANS, CREATED_DATE,
    CREATED_USER, VCHT_BRANCH_INVOICE_NO, VCHT_BY,  VCHT_BYTYPE
) VALUES (
    :vchtType, :vchtYear, :vchtSerial, :vchtBranchNo, :vchtBranchNoTo,
    :vchtCurrentDate, :vchtInvoiceDate, :vchtStatus, :vchtStationNo, :modifiedDate,
    :vchtInvoiceSum, :vchtStore, :vchtStoreTo, :vchtPrintCount,
    :vchtPrinted, :vchtTotalQty, :vchtIsTrans, :createdDate,
    :createdUser, :vchtBranchInvoiceNo, :vchtBy,  :vchtByType
)";

                using (var cmd = new OracleCommand(sqlInsertHeader, conn))
                {
                    cmd.Transaction = transaction;

                    cmd.Parameters.Add("vchtType", OracleDbType.Varchar2).Value = voucherType;
                    cmd.Parameters.Add("vchtYear", OracleDbType.Int32).Value = currentYear;
                    cmd.Parameters.Add("vchtSerial", OracleDbType.Int32).Value = serial;
                    cmd.Parameters.Add("vchtBranchNo", OracleDbType.Int32).Value = branchNo;
                    cmd.Parameters.Add("vchtBranchNoTo", OracleDbType.Int32).Value = branchNo;
                    cmd.Parameters.Add("vchtCurrentDate", OracleDbType.Date).Value = DateTime.Now;
                    cmd.Parameters.Add("vchtInvoiceDate", OracleDbType.Date).Value = Convert.ToDateTime(headerRow["HIS_ENTER_DATE"]);
                    cmd.Parameters.Add("vchtStatus", OracleDbType.Int32).Value = 0;
                    cmd.Parameters.Add("vchtStationNo", OracleDbType.Int32).Value = stationNo;
                    cmd.Parameters.Add("modifiedDate", OracleDbType.Date).Value = DateTime.Now;
                    cmd.Parameters.Add("vchtInvoiceSum", OracleDbType.Decimal).Value = totalInvoiceSum;
                    cmd.Parameters.Add("vchtStore", OracleDbType.Varchar2).Value = storeFrom;
                    cmd.Parameters.Add("vchtStoreTo", OracleDbType.Varchar2).Value = storeTo;
                    cmd.Parameters.Add("vchtPrintCount", OracleDbType.Int32).Value = 0;
                    cmd.Parameters.Add("vchtPrinted", OracleDbType.Int32).Value = 0;
                    cmd.Parameters.Add("vchtTotalQty", OracleDbType.Decimal).Value = totalQty;
                    cmd.Parameters.Add("vchtIsTrans", OracleDbType.Int32).Value = 0;
                    cmd.Parameters.Add("createdDate", OracleDbType.Date).Value = DateTime.Now;
                    cmd.Parameters.Add("createdUser", OracleDbType.Int32).Value = userId;
                    cmd.Parameters.Add("vchtBranchInvoiceNo", OracleDbType.Varchar2).Value = invoiceNumber;
                    cmd.Parameters.Add("vchtBy", OracleDbType.Varchar2).Value = headerRow["HIS_PHONE"].ToString();

                    cmd.Parameters.Add("vchtByType", OracleDbType.Int32).Value = 0;

                    cmd.ExecuteNonQuery();
                }


                // ============================================================
                // 2) INSERT DETAILS
                // ============================================================

                string sqlInsertDetail = @"
            INSERT INTO ORION.IN_VCHDTL_TRANS (
                VDTT_TYPE, VDTT_YEAR, VDTT_NUMBER, VDTT_BRANCHNO, VDTT_SERIAL,
                VDTT_ITMCODE, VDTT_STORE, VDTT_STORE_TO, VDTT_UNIT, VDTT_QTY,
                VDTT_PRICE, VDTT_TOTALROW, CREATED_DATE, CREATED_USER, VDTT_CARTON
            ) VALUES (
                :vdttType, :vdttYear, :vdttNumber, :vdttBranchNo, :vdttSerial,
                :vdttItmCode, :vdttStore, :vdttStoreTo, :vdttUnit, :vdttQty,
                :vdttPrice, :vdttTotalRow, :createdDate, :createdUser, :vdttCarton
            )";

                int detailSerial = 1;
                foreach (DataRow item in itemsData.Rows)
                {
                    using (var cmd = new OracleCommand(sqlInsertDetail, conn))
                    {
                        cmd.Transaction = transaction;
                        cmd.Parameters.Add("vdttType", OracleDbType.Varchar2).Value = voucherType;
                        cmd.Parameters.Add("vdttYear", OracleDbType.Int32).Value = currentYear;
                        cmd.Parameters.Add("vdttNumber", OracleDbType.Int32).Value = serial;
                        cmd.Parameters.Add("vdttBranchNo", OracleDbType.Int32).Value = branchNo;
                        cmd.Parameters.Add("vdttSerial", OracleDbType.Int32).Value = detailSerial++;
                        cmd.Parameters.Add("vdttItmCode", OracleDbType.Varchar2).Value = item["HIS_STNO"].ToString();
                        cmd.Parameters.Add("vdttStore", OracleDbType.Varchar2).Value = storeFrom;
                        cmd.Parameters.Add("vdttStoreTo", OracleDbType.Varchar2).Value = storeTo;
                        cmd.Parameters.Add("vdttUnit", OracleDbType.Varchar2).Value = "1";
                        cmd.Parameters.Add("vdttQty", OracleDbType.Decimal).Value = Convert.ToDecimal(item["HIS_QTY"]);
                        cmd.Parameters.Add("vdttPrice", OracleDbType.Decimal).Value = Convert.ToDecimal(item["HIS_PRICE"]);
                        cmd.Parameters.Add("vdttTotalRow", OracleDbType.Decimal).Value = Convert.ToDecimal(item["HIS_TOT_PRICE"]);
                        cmd.Parameters.Add("createdDate", OracleDbType.Date).Value = Convert.ToDateTime(item["HIS_ENTER_DATE"]);
                        cmd.Parameters.Add("createdUser", OracleDbType.Int32).Value = userId;
                        cmd.Parameters.Add("vdttCarton", OracleDbType.Int32).Value = Convert.ToInt32(item["HIS_CAP"]);
                        cmd.ExecuteNonQuery();
                    }

                    // UPDATE STOCK (كما هو)
                    decimal qty = Convert.ToDecimal(item["HIS_QTY"]);
                    string itmCode = item["HIS_STNO"].ToString();

                    UpdateOrInsertItemQty(conn, transaction, storeTo, itmCode, "1", qty);
                }

                // ============================================================
                // 3) نفس منطق VB → إضافة VCHT_TELEGRAM
                // ============================================================

                int tranSerial = GetScalarValue<int?>($@"
    SELECT NVL(MAX(
        CASE 
            WHEN VCHT_TELEGRAM NOT LIKE '%,%' 
                THEN TO_NUMBER(VCHT_TELEGRAM)
            ELSE (
                SELECT MAX(TO_NUMBER(REGEXP_SUBSTR(VCHT_TELEGRAM, '[0-9]+', 1, LEVEL)))
                FROM dual
                CONNECT BY REGEXP_SUBSTR(VCHT_TELEGRAM, '[0-9]+', 1, LEVEL) IS NOT NULL
            )
        END
    ), 0) + 1
    FROM ORION.IN_VCHHDR_TRANS
    WHERE VCHT_TYPE IN ('007')
      AND VCHT_YEAR = {currentYear}
", _dynamicConnOrion) ?? 1;


                string sqlUpdateTelegram = @"
            UPDATE ORION.IN_VCHHDR_TRANS
               SET VCHT_TELEGRAM = :tranSerial
             WHERE VCHT_TYPE = :vchtType
               AND VCHT_YEAR = :vchtYear
               AND VCHT_SERIAL = :vchtSerial
               AND VCHT_BRANCHNO = :vchtBranchNo";

                using (var cmd = new OracleCommand(sqlUpdateTelegram, conn))
                {
                    cmd.Transaction = transaction;
                    cmd.Parameters.Add("tranSerial", OracleDbType.Int32).Value = tranSerial;
                    cmd.Parameters.Add("vchtType", OracleDbType.Varchar2).Value = voucherType;
                    cmd.Parameters.Add("vchtYear", OracleDbType.Int32).Value = currentYear;
                    cmd.Parameters.Add("vchtSerial", OracleDbType.Int32).Value = serial;
                    cmd.Parameters.Add("vchtBranchNo", OracleDbType.Int32).Value = branchNo;
                    cmd.ExecuteNonQuery();
                }

                // ============================================================
                // 4) UPDATE SERIAL COUNTER
                // ============================================================

                SetNewSerial(voucherType, currentYear, branchNo);

                transaction.Commit();
                return true;
            }
            catch (Exception ex)
            {
                transaction?.Rollback();
                _tmpErrorMsg = ex.Message;
                return false;
            }
            finally
            {
                transaction?.Dispose();
                conn?.Close();
                conn?.Dispose();
            }
        }
        private void UpdateOrInsertItemQty(OracleConnection conn, OracleTransaction transaction, string storeNo, string itemNo, string unit, decimal qty)
        {
            // تحقق من وجود الصنف في الجدول
            string checkSql = $@"
        SELECT COUNT(*) FROM In_Stores_Items_Units 
        WHERE IU_ITEM = :item AND IU_STORE = :store AND IU_UNIT = :unit";

            using (var checkCmd = new OracleCommand(checkSql, conn))
            {
                checkCmd.Transaction = transaction;
                checkCmd.Parameters.Add("item", OracleDbType.Varchar2).Value = itemNo;
                checkCmd.Parameters.Add("store", OracleDbType.Varchar2).Value = storeNo;
                checkCmd.Parameters.Add("unit", OracleDbType.Varchar2).Value = unit;

                int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                if (count == 0)
                {
                    // إذا غير موجود → إدخال سجل جديد
                    string insertSql = @"
                INSERT INTO In_Stores_Items_Units (IU_ITEM, IU_STORE, IU_UNIT, IU_ITEMQTY)
                VALUES (:item, :store, :unit, 0)";
                    using (var insertCmd = new OracleCommand(insertSql, conn))
                    {
                        insertCmd.Transaction = transaction;
                        insertCmd.Parameters.Add("item", OracleDbType.Varchar2).Value = itemNo;
                        insertCmd.Parameters.Add("store", OracleDbType.Varchar2).Value = storeNo;
                        insertCmd.Parameters.Add("unit", OracleDbType.Varchar2).Value = unit;
                        insertCmd.ExecuteNonQuery();
                    }
                }

                // في جميع الحالات نعمل UPDATE
                string updateSql = @"
            UPDATE In_Stores_Items_Units
            SET IU_ITEMQTY = NVL(IU_ITEMQTY,0) + :qty
            WHERE IU_ITEM = :item AND IU_STORE = :store AND IU_UNIT = :unit";

                using (var updateCmd = new OracleCommand(updateSql, conn))
                {
                    updateCmd.Transaction = transaction;
                    updateCmd.Parameters.Add("qty", OracleDbType.Decimal).Value = qty;
                    updateCmd.Parameters.Add("item", OracleDbType.Varchar2).Value = itemNo;
                    updateCmd.Parameters.Add("store", OracleDbType.Varchar2).Value = storeNo;
                    updateCmd.Parameters.Add("unit", OracleDbType.Varchar2).Value = unit;
                    updateCmd.ExecuteNonQuery();
                }
            }
        }

        // 📌 تحديد نوع الفاتورة
        private string DetermineVoucherType(string docId, string hisUnit, string hisStore, int branchId)
        {
            switch (docId)
            {
                case "G1A":
                case "G1G":
                    return "007";
                case "H1":
                    if (hisUnit == branchId.ToString())
                        return "007";
                    else if (hisStore == branchId.ToString())
                        return "012";
                    break;
                case "F1":
                    return "012";
            }
            return "007"; // القيمة الافتراضية
        }
        private string ApplyBranchDecode(string value)
        {
            return value switch
            {
                "100" => "4",
                "216" => "2",
                "203" => "3",
                "225" => "7",
                "132" => "8",
                _ => value
            };
        }
        // 📌 الحصول على معلومات المخزن
        private (string, string) GetStoreInfo(string voucherType)
        {
            string storeFrom = "";
            string storeTo = "";

            if (voucherType == "007")
            {
                storeFrom = GetScalarValue<string>(
                    "SELECT BRA_CODE FROM ORION.SYS_BRANCH WHERE BRA_TYPE = 1 AND BRA_MAIN = 1",
                    _dynamicConnOrion) ?? "";
                storeTo = GetScalarValue<string>(
                    "SELECT MIN(BRA_CODE) FROM ORION.SYS_BRANCH WHERE BRA_TYPE = 2 AND BRA_MAIN = 0",
                    _dynamicConnOrion) ?? "";
            }
            else if (voucherType == "012")
            {
                storeFrom = GetScalarValue<string>(
                    "SELECT BRA_CODE FROM ORION.SYS_BRANCH WHERE BRA_TYPE = 1 AND BRA_MAIN = 0",
                    _dynamicConnOrion) ?? "";
                storeTo = GetScalarValue<string>(
                    "SELECT MIN(BRA_CODE) FROM ORION.SYS_BRANCH WHERE BRA_TYPE = 2 AND BRA_MAIN = 0",
                    _dynamicConnOrion) ?? "";
            }

            return (storeFrom, storeTo);
        }



        // 📌 الحصول على رقم المحطة
        private int GetStationNo()
        {
            try
            {
                if (HttpContext.Session.GetInt32("StationNo").HasValue)
                    return HttpContext.Session.GetInt32("StationNo").Value;

                return 1; // القيمة الافتراضية
            }
            catch
            {
                return 1;
            }
        }


        private int GetBranchNo1()
        {
            try
            {
                if (HttpContext.Session.GetInt32("BranchNo").HasValue)
                    return HttpContext.Session.GetInt32("BranchNo").Value;

                int currentYear = DateTime.Now.Year;

                string sql = $@"SELECT DISTINCT VTS_Location
FROM ORION.IN_VchTypeSerialsBranch
WHERE ROWNUM = 1 
  AND VTS_YEAR = {currentYear}
ORDER BY VTS_Location";

                var result = GetScalarValue<int?>(sql, _dynamicConnOrion);
                return result ?? 1;
            }
            catch (Exception ex)
            { Console.WriteLine($"خطأ في جلب رقم الفرع: {ex.Message}"); return 1; }
        }

        // 📌 الحصول على معرف المستخدم
        private int GetUserId()
        {
            try
            {
                if (HttpContext.Session.GetInt32("UserId").HasValue)
                    return HttpContext.Session.GetInt32("UserId").Value;

                return 1; // القيمة الافتراضية
            }
            catch
            {
                return 1;
            }
        }

        // 📌 التحقق من وجود Database Link
        private bool CheckDatabaseLink()
        {
            try
            {
                string sql = "SELECT COUNT(*) FROM ALL_DB_LINKS WHERE UPPER(DB_LINK) LIKE '%COMMDIV%'";
                int linkCount = GetScalarValue<int>(sql, _dynamicConnOrion);

                if (linkCount == 0)
                {
                    Console.WriteLine("⚠️ Database Link COMMDIV غير موجود");
                    return false;
                }

                string testSql = "SELECT 1 FROM DUAL@Commdiv";
                GetScalarValue<int>(testSql, _dynamicConnOrion);

                Console.WriteLine("✅ Database Link يعمل بشكل صحيح");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ فشل في التحقق من Database Link: {ex.Message}");
                return false;
            }
        }

        // 📌 دالة آمنة للحصول على قيمة واحدة
        private T? GetScalarValueSafe<T>(string sql, string connectionString)
        {
            try
            {
                return GetScalarValue<T>(sql, connectionString);
            }
            catch (OracleException ex) when (ex.Number == 2019)
            {
                Console.WriteLine($"❌ Database Link غير متوفر: {ex.Message}");
                throw new InvalidOperationException("Database Link غير متوفر. يرجى التواصل مع مدير النظام.", ex);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطأ في تنفيذ الاستعلام: {ex.Message}");
                throw;
            }
        }

        // 📌 دالة للحصول على قيمة واحدة
        private T? GetScalarValue<T>(string sql, string connectionString, OracleParameter[]? parameters = null)
        {
            using var conn = new OracleConnection(connectionString);
            conn.Open();
            using var cmd = new OracleCommand(sql, conn);
            cmd.CommandTimeout = 120;
            if (parameters != null)
                cmd.Parameters.AddRange(parameters);
            object result = cmd.ExecuteScalar();
            if (result == null || result == DBNull.Value)
                return default;
            return (T)Convert.ChangeType(result, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
        }

        // 📌 استعلام يرجع DataTable
        private DataTable GetDataTable(string sql, string connectionString = null)
        {
            connectionString ??= _dynamicConnOrion;

            using var conn = new OracleConnection(connectionString);
            using var cmd = new OracleCommand(sql, conn);
            cmd.CommandTimeout = 120;
            using var da = new OracleDataAdapter(cmd);
            var dt = new DataTable();
            da.Fill(dt);
            return dt;
        }

        // 📌 تنفيذ أمر بدون نتيجة
        private int ExecuteNonQuery(string sql, string connectionString = null)
        {
            connectionString ??= _dynamicConnOrion;

            using var conn = new OracleConnection(connectionString);
            conn.Open();
            using var cmd = new OracleCommand(sql, conn);
            cmd.CommandTimeout = 120;
            return cmd.ExecuteNonQuery();
        }

        // 📌 عرض الفواتير مع checkbox
        private async Task<IActionResult> LoadVoucherData()
        {
            var dt = new DataTable();
            try
            {
                // 1. التأكد من الاتصال الديناميكي
                if (string.IsNullOrEmpty(_dynamicConnOrion))
                {
                    var user = await _userManager.GetUserAsync(HttpContext.User);
                    if (user != null)
                    {
                        string ip = GetMarketIpAddress(user.BRANCHID);
                        if (!string.IsNullOrEmpty(ip))
                        {
                            _dynamicConnOrion = BuildDynamicConnectionString(ip);
                        }
                    }
                }

                string sql = @"
                    SELECT 0 AS CHK,
                           HIS_DOCID, 
                           DECODE(SUBSTR(HIS_DOCID,1,2),'G1','صرف','F1','مرتجع','H1','تدوير','غير معرف') AS HIS_DOCDesc,
                           TO_CHAR(HIS_ENTER_DATE,'dd/MM/yyyy') AS HIS_ENTER_DATE,
                           HIS_VOUCHER, 
                           HIS_PHONE, 
                           SUM(HIS_TOT_PRICE) AS HIS_TOT_PRICE, 
                           SUM(HIS_QTY) AS Qty_Tot,
                           HIS_STORE, 
                           HIS_UNIT
                    FROM ORION.IN_HIST_TRAN
                    WHERE HIS_FLAG = 0
                    GROUP BY HIS_DOCID, TO_CHAR(HIS_ENTER_DATE,'dd/MM/yyyy'), HIS_VOUCHER, HIS_PHONE, HIS_STORE, HIS_UNIT
                    ORDER BY HIS_VOUCHER DESC";

                dt = GetDataTable(sql);
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"خطأ في جلب البيانات: {ex.Message}";
            }

            return View("Index", dt);
        }

        // 📌 جلب رقم الفرع
        private int GetBranchNo()
        {
            try
            {
                int branchNo;

                // 1) أولاً من السيشن إذا موجود
                if (HttpContext.Session.GetInt32("BranchNo").HasValue)
                    branchNo = HttpContext.Session.GetInt32("BranchNo").Value;
                else
                {
                    // 2) إذا مش موجود بالسيشن → جلبه من قاعدة البيانات
                    string sql = @"
                SELECT DISTINCT VTS_Location 
                FROM ORION.IN_VchTypeSerialsBranch 
                WHERE ROWNUM = 1 
                ORDER BY VTS_Location";

                    branchNo = GetScalarValue<int?>(sql, _dynamicConnOrion) ?? 1;
                }

                // 3) تحويل الرقم حسب الخريطة
                switch (branchNo)
                {
                    case 2: return 216;
                    case 3: return 202;
                    case 4: return 100;
                    case 7: return 225;
                    case 8: return 132;
                    default: return branchNo;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في جلب رقم الفرع: {ex.Message}");
                return 1;
            }
        }


        // 📌 الحصول على الرقم التسلسلي الجديد
        private int GetNewSerial(string vtsCode, int vtsYear, int branchNo)
        {
            try
            {
                string sql = $@"
                    SELECT NVL(VTS_Counter, 0) + 1 
                    FROM ORION.IN_VchTypeSerialsBranch 
                    WHERE VTS_Code = '{vtsCode}' 
                      AND VTS_YEAR = {vtsYear} 
                      AND VTS_Location = {branchNo}";

                var result = GetScalarValue<int?>(sql, _dynamicConnOrion);
                return result ?? 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في جلب الرقم التسلسلي: {ex.Message}");
                return 1;
            }
        }

        // 📌 دالة لتحديث العداد
        private void SetNewSerial(string vtsCode, int vtsYear, int branchNo)
        {
            try
            {
                string sql = @"
                    UPDATE ORION.IN_VchTypeSerialsBranch 
                    SET VTS_Counter = VTS_Counter + 1 
                    WHERE VTS_Code = :vtsCode 
                      AND VTS_YEAR = :vtsYear 
                      AND VTS_Location = :branchNo";

                using var conn = new OracleConnection(_dynamicConnOrion);
                conn.Open();
                using var cmd = new OracleCommand(sql, conn);

                cmd.Parameters.Add("vtsCode", OracleDbType.Varchar2).Value = vtsCode;
                cmd.Parameters.Add("vtsYear", OracleDbType.Int32).Value = vtsYear;
                cmd.Parameters.Add("branchNo", OracleDbType.Int32).Value = branchNo;

                int rowsAffected = cmd.ExecuteNonQuery();
                Console.WriteLine($"تم تحديث العداد: {rowsAffected} سجل");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في تحديث العداد: {ex.Message}");
                throw;
            }
        }

        // 📌 معالجة الفروقات
        private void RunNotEquale_Voucher(string branchId, string dat1, string dat2)
        {
            try
            {
                string logMessage = $"🚨 اختلاف مجاميع في الفرع {branchId} بين {dat1} و {dat2}";

                string checkTableSql = "SELECT COUNT(*) FROM USER_TABLES WHERE TABLE_NAME = 'SYSTEM_LOGS'";
                int tableExists = GetScalarValue<int>(checkTableSql, _dynamicConnOrion);

                if (tableExists > 0)
                {
                    string sqlLog = @"
                        INSERT INTO SYSTEM_LOGS (LOG_DATE, LOG_TYPE, LOG_MESSAGE, BRANCH_ID)
                        VALUES (SYSDATE, 'VOUCHER_DIFF', :message, :branchId)";

                    using var conn = new OracleConnection(_dynamicConnOrion);
                    conn.Open();
                    using var cmd = new OracleCommand(sqlLog, conn);
                    cmd.Parameters.Add("message", OracleDbType.Varchar2).Value = logMessage;
                    cmd.Parameters.Add("branchId", OracleDbType.Varchar2).Value = branchId;
                    cmd.ExecuteNonQuery();
                }

                Console.WriteLine(logMessage);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في تسجيل الفروقات: {ex.Message}");
            }
        }

        // صفحة العرض الرئيسية
        public async Task<IActionResult> ReceiptVoucher(string vchtType = "014", string? search = null)
        {
            try
            {
                // ✅ تهيئة الاتصال الديناميكي
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null) return RedirectToAction("Login", "Account");

                string branchId = currentUser.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);

                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }
                else
                {
                    ViewBag.Error = $"❌ خطأ: لم يتم العثور على عنوان IP للفرع {branchId}.";
                    return View("Error");
                }

                using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();

                    int currentYear = DateTime.Now.Year; // السنة الحالية

                    StringBuilder query = new StringBuilder();
                    query.Append(@"
                SELECT 
                    T.VCHT_SERIAL,
                    T.VCHT_YEAR,
                    T.VCHT_BRANCH_INVOICE_NO,
                    T.VCHT_BRANCHNO,
                    B.BRA_DESCR AS BranchName,
                    T.VCHT_STORE,
                    T.VCHT_TOTAL_QTY,
                    T.VCHT_INVOICE_SUM,
                    T.VCHT_STATUS,
                    S.SVS_DESCR AS StatusDesc,
                    T.VCHT_PRINTED,
                    T.VCHT_CURRENTDATE
                FROM IN_VCHHDR_TRANS T
                INNER JOIN SYS_BRANCH B ON T.VCHT_BRANCHNO = B.BRA_NUMBER
                INNER JOIN SYS_VCHSTATUS S ON T.VCHT_STATUS = S.SVS_NUMBER
                WHERE B.BRA_LEVEL = 1
                  AND T.VCHT_TYPE = :vchtType
                  AND T.VCHT_YEAR = :currentYear
                  AND T.VCHT_PRINTED = 0
            ");

                    if (!string.IsNullOrEmpty(search))
                    {
                        query.Append(@" AND (
                    LOWER(T.VCHT_INVOICE_NO) LIKE '%' || :search || '%' OR
                    LOWER(B.BRA_DESCR) LIKE '%' || :search || '%' OR
                    LOWER(T.VCHT_STORE) LIKE '%' || :search || '%'
                )");
                    }

                    query.Append(" ORDER BY T.VCHT_BRANCHNO, T.VCHT_SERIAL DESC");

                    using (OracleCommand cmd = new OracleCommand(query.ToString(), conn))
                    {
                        cmd.Parameters.Add("vchtType", OracleDbType.Varchar2).Value = vchtType;
                        cmd.Parameters.Add("currentYear", OracleDbType.Int32).Value = currentYear;

                        if (!string.IsNullOrEmpty(search))
                            cmd.Parameters.Add("search", OracleDbType.Varchar2).Value = search.ToLower();

                        DataTable dt = new DataTable();
                        using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }

                        return View(dt);
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View("Error");
            }
        }

        [HttpPost]
        public async Task<IActionResult> ReceiveVouchers(string storeTo, [FromForm] List<int> selectedSerials)
        {
            if (selectedSerials == null || selectedSerials.Count == 0)
            {
                TempData["ErrorMessage"] = "لا توجد فواتير مختارة للصرف";
                return RedirectToAction("ReceiptVoucher");
            }

            // ✅ تهيئة الاتصال الديناميكي
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            if (currentUser == null) return RedirectToAction("Login", "Account");

            string branchId = currentUser.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);

            if (!string.IsNullOrEmpty(marketIp))
            {
                _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
            }
            else
            {
                TempData["ErrorMessage"] = $"❌ خطأ: لم يتم العثور على عنوان IP للفرع {branchId}.";
                return RedirectToAction("ReceiptVoucher");
            }

            int userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            int currentYear = DateTime.Now.Year;
            DateTime currentDate = DateTime.Now;

            using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
            {
                conn.Open();
                using (OracleTransaction trans = conn.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    try
                    {
                        // ===== جلب الهيدر =====
                        string serialsStr = string.Join(",", selectedSerials);
                        string hdrQuery = $@"
                    SELECT * 
                    FROM IN_VCHHDR_TRANS 
                    WHERE VCHT_TYPE='014' AND VCHT_PRINTED=0 AND VCHT_YEAR=:year AND VCHT_SERIAL IN ({serialsStr})";

                        DataTable hdrTable = new DataTable();
                        using (OracleCommand cmd = new OracleCommand(hdrQuery, conn))
                        {
                            cmd.Transaction = trans;
                            cmd.Parameters.Add("year", OracleDbType.Int32).Value = currentYear;
                            using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                                adapter.Fill(hdrTable);
                        }

                        if (hdrTable.Rows.Count == 0)
                        {
                            trans.Rollback();
                            TempData["ErrorMessage"] = "لا توجد فواتير للصرف";
                            return RedirectToAction("ReceiptVoucher");
                        }

                        // ===== جلب التفاصيل =====
                        string dtlQuery = $@"
                    SELECT * 
                    FROM IN_VCHDTL_TRANS 
                    WHERE VDTT_TYPE='014' AND VDTT_NUMBER IN ({serialsStr}) AND VDTT_YEAR=:year 
                    ORDER BY VDTT_NUMBER, VDTT_SERIAL";

                        DataTable dtlTable = new DataTable();
                        using (OracleCommand cmd = new OracleCommand(dtlQuery, conn))
                        {
                            cmd.Transaction = trans;
                            cmd.Parameters.Add("year", OracleDbType.Int32).Value = currentYear;
                            using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                                adapter.Fill(dtlTable);
                        }

                        if (dtlTable.Rows.Count == 0)
                        {
                            trans.Rollback();
                            TempData["ErrorMessage"] = "لا توجد تفاصيل للفواتير المختارة";
                            return RedirectToAction("ReceiptVoucher");
                        }

                        // ===== إنشاء رقم جديد =====
                        int newSerial;
                        using (OracleCommand cmd = new OracleCommand(
                            "SELECT NVL(MAX(VCHT_SERIAL),0)+1 FROM IN_VCHHDR_TRANS WHERE VCHT_TYPE='007' AND VCHT_YEAR=:year", conn))
                        {
                            cmd.Transaction = trans;
                            cmd.Parameters.Add("year", OracleDbType.Int32).Value = currentYear;
                            newSerial = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // ===== حساب المجاميع =====
                        decimal totalQty = 0;
                        decimal totalSum = 0;
                        HashSet<string> telegrams = new HashSet<string>();

                        foreach (DataRow row in hdrTable.Rows)
                        {
                            totalQty += row["VCHT_TOTAL_QTY"] == DBNull.Value ? 0 : Convert.ToDecimal(row["VCHT_TOTAL_QTY"]);
                            totalSum += row["VCHT_INVOICE_SUM"] == DBNull.Value ? 0 : Convert.ToDecimal(row["VCHT_INVOICE_SUM"]);
                            string telegram = row["VCHT_TELEGRAM"]?.ToString()?.Trim();
                            if (!string.IsNullOrEmpty(telegram)) telegrams.Add(telegram);
                        }

                        string allTelegrams = string.Join(",", telegrams);
                        DataRow firstRow = hdrTable.Rows[0];

                        // ===== إدخال الهيدر الجديد (007) =====
                        using (OracleCommand cmd = new OracleCommand(@"
                    INSERT INTO IN_VCHHDR_TRANS 
                        (VCHT_TYPE,VCHT_YEAR,VCHT_SERIAL,VCHT_BRANCHNO,VCHT_BRANCHNO_TO,
                         VCHT_ORDER_NUMBER,VCHT_CURRENTDATE,VCHT_INVOICE_NO,VCHT_STATUS,
                         VCHT_STATION_NO,VCHT_STORE,VCHT_STORE_TO,VCHT_PRINT_COUNT,VCHT_PRINTED,
                         VCHT_TOTAL_QTY,VCHT_ISTRANS,VCHT_BY,CREATED_DATE,MODIFIED_DATE,
                         CREATED_USER,MODIFIED_USER,VCHT_BYTYPE,VCHT_INVOICE_SUM,VCHT_TELEGRAM)
                    VALUES
                        (:VCHT_TYPE,:VCHT_YEAR,:VCHT_SERIAL,:VCHT_BRANCHNO,:VCHT_BRANCHNO_TO,
                         :VCHT_ORDER_NUMBER,:VCHT_CURRENTDATE,:VCHT_INVOICE_NO,:VCHT_STATUS,
                         :VCHT_STATION_NO,:VCHT_STORE,:VCHT_STORE_TO,:VCHT_PRINT_COUNT,:VCHT_PRINTED,
                         :VCHT_TOTAL_QTY,:VCHT_ISTRANS,:VCHT_BY,:CREATED_DATE,:MODIFIED_DATE,
                         :CREATED_USER,:MODIFIED_USER,:VCHT_BYTYPE,:VCHT_INVOICE_SUM,:VCHT_TELEGRAM)", conn))
                        {
                            cmd.Transaction = trans;
                            cmd.Parameters.Add("VCHT_TYPE", OracleDbType.Varchar2).Value = "007";
                            cmd.Parameters.Add("VCHT_YEAR", OracleDbType.Int32).Value = currentYear;
                            cmd.Parameters.Add("VCHT_SERIAL", OracleDbType.Int32).Value = newSerial;
                            cmd.Parameters.Add("VCHT_BRANCHNO", OracleDbType.Int32).Value = firstRow["VCHT_BRANCHNO"] == DBNull.Value ? 0 : Convert.ToInt32(firstRow["VCHT_BRANCHNO"]);
                            cmd.Parameters.Add("VCHT_BRANCHNO_TO", OracleDbType.Int32).Value = firstRow["VCHT_BRANCHNO_TO"] == DBNull.Value ? 0 : Convert.ToInt32(firstRow["VCHT_BRANCHNO_TO"]);
                            cmd.Parameters.Add("VCHT_ORDER_NUMBER", OracleDbType.Int32).Value = firstRow["VCHT_ORDER_NUMBER"] == DBNull.Value ? 0 : Convert.ToInt32(firstRow["VCHT_ORDER_NUMBER"]);
                            cmd.Parameters.Add("VCHT_CURRENTDATE", OracleDbType.Date).Value = currentDate;
                            cmd.Parameters.Add("VCHT_INVOICE_NO", OracleDbType.Int32).Value = firstRow["VCHT_INVOICE_NO"] == DBNull.Value ? 0 : Convert.ToInt32(firstRow["VCHT_INVOICE_NO"]);
                            cmd.Parameters.Add("VCHT_STATUS", OracleDbType.Int32).Value = 0;
                            cmd.Parameters.Add("VCHT_STATION_NO", OracleDbType.Int32).Value = firstRow["VCHT_STATION_NO"] == DBNull.Value ? 0 : Convert.ToInt32(firstRow["VCHT_STATION_NO"]);
                            cmd.Parameters.Add("VCHT_STORE", OracleDbType.Varchar2).Value = firstRow["VCHT_STORE_TO"]?.ToString() ?? "";
                            cmd.Parameters.Add("VCHT_STORE_TO", OracleDbType.Varchar2).Value = storeTo;
                            cmd.Parameters.Add("VCHT_PRINT_COUNT", OracleDbType.Int32).Value = 0;
                            cmd.Parameters.Add("VCHT_PRINTED", OracleDbType.Int32).Value = 0;
                            cmd.Parameters.Add("VCHT_TOTAL_QTY", OracleDbType.Decimal).Value = totalQty;
                            cmd.Parameters.Add("VCHT_ISTRANS", OracleDbType.Int32).Value = firstRow["VCHT_ISTRANS"] == DBNull.Value ? 0 : Convert.ToInt32(firstRow["VCHT_ISTRANS"]);
                            cmd.Parameters.Add("VCHT_BY", OracleDbType.Varchar2).Value = firstRow["VCHT_BY"]?.ToString() ?? "";
                            cmd.Parameters.Add("CREATED_DATE", OracleDbType.Date).Value = currentDate;
                            cmd.Parameters.Add("MODIFIED_DATE", OracleDbType.Date).Value = currentDate;
                            cmd.Parameters.Add("CREATED_USER", OracleDbType.Int32).Value = userId;
                            cmd.Parameters.Add("MODIFIED_USER", OracleDbType.Int32).Value = userId;
                            cmd.Parameters.Add("VCHT_BYTYPE", OracleDbType.Int32).Value = 0;
                            cmd.Parameters.Add("VCHT_INVOICE_SUM", OracleDbType.Decimal).Value = totalSum;
                            cmd.Parameters.Add("VCHT_TELEGRAM", OracleDbType.Varchar2).Value = allTelegrams;
                            cmd.ExecuteNonQuery();
                        }

                        // ===== إدخال التفاصيل =====
                        int serialCounter = 1;
                        foreach (DataRow dtlRow in dtlTable.Rows)
                        {
                            using (OracleCommand cmd = new OracleCommand(@"
                        INSERT INTO IN_VCHDTL_TRANS
                            (VDTT_TYPE,VDTT_YEAR,VDTT_NUMBER,VDTT_BRANCHNO,VDTT_ARRANGE_SERIAL,VDTT_SERIAL,
                             VDTT_ITMCODE,VDTT_UPC,VDTT_STORE,VDTT_STORE_TO,VDTT_CARTON,VDTT_UNIT,VDTT_QTY,
                             VDTT_PRICE,VDTT_TOTALROW,VDTT_TAX,CREATED_DATE,MODIFIED_DATE,CREATED_USER,MODIFIED_USER)
                        VALUES
                            (:VDTT_TYPE,:VDTT_YEAR,:VDTT_NUMBER,:VDTT_BRANCHNO,:VDTT_ARRANGE_SERIAL,:VDTT_SERIAL,
                             :VDTT_ITMCODE,:VDTT_UPC,:VDTT_STORE,:VDTT_STORE_TO,:VDTT_CARTON,:VDTT_UNIT,:VDTT_QTY,
                             :VDTT_PRICE,:VDTT_TOTALROW,:VDTT_TAX,:CREATED_DATE,:MODIFIED_DATE,:CREATED_USER,:MODIFIED_USER)", conn))
                            {
                                cmd.Transaction = trans;

                                cmd.Parameters.Add("VDTT_TYPE", OracleDbType.Varchar2).Value = "007";
                                cmd.Parameters.Add("VDTT_YEAR", OracleDbType.Int32).Value = currentYear;
                                cmd.Parameters.Add("VDTT_NUMBER", OracleDbType.Int32).Value = newSerial;
                                cmd.Parameters.Add("VDTT_BRANCHNO", OracleDbType.Int32).Value = dtlRow["VDTT_BRANCHNO"] == DBNull.Value ? 0 : Convert.ToInt32(dtlRow["VDTT_BRANCHNO"]);
                                cmd.Parameters.Add("VDTT_ARRANGE_SERIAL", OracleDbType.Int32).Value = serialCounter;
                                cmd.Parameters.Add("VDTT_SERIAL", OracleDbType.Int32).Value = serialCounter;
                                cmd.Parameters.Add("VDTT_ITMCODE", OracleDbType.Varchar2).Value = dtlRow["VDTT_ITMCODE"]?.ToString() ?? "";
                                cmd.Parameters.Add("VDTT_UPC", OracleDbType.Varchar2).Value = dtlRow["VDTT_UPC"]?.ToString() ?? "";
                                cmd.Parameters.Add("VDTT_STORE", OracleDbType.Varchar2).Value = dtlRow["VDTT_STORE_TO"]?.ToString() ?? "";
                                cmd.Parameters.Add("VDTT_STORE_TO", OracleDbType.Varchar2).Value = storeTo;
                                cmd.Parameters.Add("VDTT_CARTON", OracleDbType.Int32).Value = dtlRow["VDTT_CARTON"] == DBNull.Value ? 0 : Convert.ToInt32(dtlRow["VDTT_CARTON"]);
                                cmd.Parameters.Add("VDTT_UNIT", OracleDbType.Varchar2).Value = dtlRow["VDTT_UNIT"]?.ToString() ?? "";
                                cmd.Parameters.Add("VDTT_QTY", OracleDbType.Decimal).Value = dtlRow["VDTT_QTY"] == DBNull.Value ? 0 : Convert.ToDecimal(dtlRow["VDTT_QTY"]);
                                cmd.Parameters.Add("VDTT_PRICE", OracleDbType.Decimal).Value = dtlRow["VDTT_PRICE"] == DBNull.Value ? 0 : Convert.ToDecimal(dtlRow["VDTT_PRICE"]);
                                cmd.Parameters.Add("VDTT_TOTALROW", OracleDbType.Decimal).Value = dtlRow["VDTT_TOTALROW"] == DBNull.Value ? 0 : Convert.ToDecimal(dtlRow["VDTT_TOTALROW"]);
                                cmd.Parameters.Add("VDTT_TAX", OracleDbType.Decimal).Value = dtlRow["VDTT_TAX"] == DBNull.Value ? 0 : Convert.ToDecimal(dtlRow["VDTT_TAX"]);
                                cmd.Parameters.Add("CREATED_DATE", OracleDbType.Date).Value = currentDate;
                                cmd.Parameters.Add("MODIFIED_DATE", OracleDbType.Date).Value = currentDate;
                                cmd.Parameters.Add("CREATED_USER", OracleDbType.Int32).Value = userId;
                                cmd.Parameters.Add("MODIFIED_USER", OracleDbType.Int32).Value = userId;

                                cmd.ExecuteNonQuery();
                                serialCounter++;
                            }
                        }

                        // ===== تحديث فواتير 014 =====
                        using (OracleCommand cmd = new OracleCommand($@"
                    UPDATE IN_VCHHDR_TRANS 
                    SET VCHT_PRINTED=1, VCHT_STATUS=2, MODIFIED_DATE=:modDate, MODIFIED_USER=:modUser
                    WHERE VCHT_TYPE='014' AND VCHT_YEAR=:year AND VCHT_SERIAL IN ({serialsStr})", conn))
                        {
                            cmd.Transaction = trans;
                            cmd.Parameters.Add("modDate", OracleDbType.Date).Value = currentDate;
                            cmd.Parameters.Add("modUser", OracleDbType.Int32).Value = userId;
                            cmd.Parameters.Add("year", OracleDbType.Int32).Value = currentYear;
                            cmd.ExecuteNonQuery();
                        }

                        trans.Commit();

                        TempData["SuccessMessage"] = $"تم الصرف وإنشاء حركة 007 بنجاح (الرقم الجديد: {newSerial})";
                        return RedirectToAction("ReceiptVoucher");
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        TempData["ErrorMessage"] = "حدث خطأ أثناء الصرف: " + ex.Message +
                            (ex.InnerException != null ? " - " + ex.InnerException.Message : "");
                        return RedirectToAction("ReceiptVoucher");
                    }
                }
            }
        }
        private void AdjustItemQty(OracleConnection conn, OracleTransaction trans, string storeNo, string itemCode, string unit, decimal qtyChange)
        {
            using (OracleCommand cmd = new OracleCommand($@"
        SELECT COUNT(*) FROM In_Stores_Items_Units
        WHERE IU_ITEM=:item AND IU_STORE=:store AND IU_UNIT=:unit
    ", conn))
            {
                cmd.Transaction = trans;
                cmd.Parameters.Add("item", OracleDbType.Varchar2).Value = itemCode;
                cmd.Parameters.Add("store", OracleDbType.Varchar2).Value = storeNo;
                cmd.Parameters.Add("unit", OracleDbType.Varchar2).Value = unit;

                int exists = Convert.ToInt32(cmd.ExecuteScalar());
                cmd.Parameters.Clear();

                if (exists == 0)
                {
                    cmd.CommandText = @"
                INSERT INTO In_Stores_Items_Units (IU_ITEM,IU_STORE,IU_UNIT,IU_ITEMQTY)
                VALUES (:item,:store,:unit,:qty)
            ";
                    cmd.Parameters.Add("item", OracleDbType.Varchar2).Value = itemCode;
                    cmd.Parameters.Add("store", OracleDbType.Varchar2).Value = storeNo;
                    cmd.Parameters.Add("unit", OracleDbType.Varchar2).Value = unit;
                    cmd.Parameters.Add("qty", OracleDbType.Decimal).Value = Math.Max(0, qtyChange);
                }
                else
                {
                    cmd.CommandText = @"
                UPDATE In_Stores_Items_Units
                SET IU_ITEMQTY = IU_ITEMQTY + :qty
                WHERE IU_ITEM=:item AND IU_STORE=:store AND IU_UNIT=:unit
            ";
                    cmd.Parameters.Add("qty", OracleDbType.Decimal).Value = qtyChange;
                    cmd.Parameters.Add("item", OracleDbType.Varchar2).Value = itemCode;
                    cmd.Parameters.Add("store", OracleDbType.Varchar2).Value = storeNo;
                    cmd.Parameters.Add("unit", OracleDbType.Varchar2).Value = unit;
                }

                cmd.ExecuteNonQuery();
            }
        }

        private void ZeroStoreItem(OracleConnection conn, OracleTransaction trans, string storeNo, string itemCode, string unit)
        {
            using (OracleCommand cmd = new OracleCommand($@"
        SELECT COUNT(*) FROM In_Stores_Items_Units
        WHERE IU_ITEM=:item AND IU_STORE=:store AND IU_UNIT=:unit
    ", conn))
            {
                cmd.Transaction = trans;
                cmd.Parameters.Add("item", OracleDbType.Varchar2).Value = itemCode;
                cmd.Parameters.Add("store", OracleDbType.Varchar2).Value = storeNo;
                cmd.Parameters.Add("unit", OracleDbType.Varchar2).Value = unit;

                int exists = Convert.ToInt32(cmd.ExecuteScalar());
                cmd.Parameters.Clear();

                if (exists == 0)
                {
                    cmd.CommandText = @"
                INSERT INTO In_Stores_Items_Units (IU_ITEM,IU_STORE,IU_UNIT,IU_ITEMQTY)
                VALUES (:item,:store,:unit,0)
            ";
                    cmd.Parameters.Add("item", OracleDbType.Varchar2).Value = itemCode;
                    cmd.Parameters.Add("store", OracleDbType.Varchar2).Value = storeNo;
                    cmd.Parameters.Add("unit", OracleDbType.Varchar2).Value = unit;
                }
                else
                {
                    cmd.CommandText = @"
                UPDATE In_Stores_Items_Units SET IU_ITEMQTY=0
                WHERE IU_ITEM=:item AND IU_STORE=:store AND IU_UNIT=:unit
            ";
                    cmd.Parameters.Add("item", OracleDbType.Varchar2).Value = itemCode;
                    cmd.Parameters.Add("store", OracleDbType.Varchar2).Value = storeNo;
                    cmd.Parameters.Add("unit", OracleDbType.Varchar2).Value = unit;
                }

                cmd.ExecuteNonQuery();
            }
        }

        /////////////////////////////////شاشة كرت المادة////////////////////////////

        public async Task<IActionResult> TransferVouchers()
        {
            try
            {
                // ✅ جلب المستخدم الحالي
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null) return RedirectToAction("Login", "Account");

                string branchId = currentUser.BRANCHID;

                // ✅ جلب IP السوق وبناء الاتصال الديناميكي
                string marketIp = GetMarketIpAddress(branchId);
                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }

                // تحديد السنة الحالية تلقائياً
                int year = DateTime.Now.Year;

                DataTable dt = LoadVoucherData(year);
                return View(dt);
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"خطأ في تحميل صفحة صرف للأقسام: {ex.Message}";
                return View("Error", new ErrorViewModel { Message = $"خطأ في تحميل صفحة صرف للأقسام: {ex.Message}" });
            }
        }

        private DataTable LoadVoucherData(int year)
        {
            DataTable dt = new DataTable();

            try
            {
                string sql = @"
                    SELECT 
                        T.VCHT_SERIAL,
                        T.VCHT_YEAR,
                        T.VCHT_TYPE,
                        T.VCHT_BRANCHNO,
                        T.VCHT_BRANCH_INVOICE_NO,
                        to_char(T.VCHT_CURRENTDATE,'dd/MM/yyyy') as VCHT_DATE,
                        T.VCHT_INVOICE_SUM,
                        T.VCHT_PRINTED,
                        SB.Bra_Descr as BranchName,
                        SBT.Bra_Descr as ToBranchName,
                        S.SVS_Descr as Status
                    FROM ORION.IN_VCHHDR_TRANS T
                    JOIN ORION.SYS_BRANCH SB ON T.VCHT_BranchNo = SB.BRA_NUMBER
                    JOIN ORION.SYS_BRANCH SBT ON T.VCHT_BranchNo_to = SBT.BRA_NUMBER
                    JOIN ORION.Sys_VCHSTATUS S ON T.VCHT_STATUS = S.SVS_Number
                    WHERE T.VCHT_TYPE = '007'
                    AND T.VCHT_YEAR = :Year
                    AND SB.Bra_Level = 1
                    AND SBT.Bra_Level = 1
                    ORDER BY T.VCHT_SERIAL DESC";

                using (var conn = new OracleConnection(_dynamicConnOrion))
                using (var cmd = new OracleCommand(sql, conn))
                using (var da = new OracleDataAdapter(cmd))
                {
                    cmd.Parameters.Add("Year", year);

                    da.Fill(dt);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطأ في جلب بيانات الفواتير: {ex.Message}");
                throw;
            }

            return dt;
        }

        [HttpPost]
        public async Task<IActionResult> PrintReturnVouchers(DateTime? selectedDate)
        {
            try
            {
                // ✅ جلب المستخدم الحالي
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null) return RedirectToAction("Login", "Account");
                string branchId = currentUser.BRANCHID;

                // ✅ جلب IP السوق وبناء الاتصال الديناميكي
                string marketIp = GetMarketIpAddress(branchId);
                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }

                DateTime targetDate = selectedDate ?? DateTime.Now;

                // ✅ تحديد بداية ونهاية اليوم كـ DateTime مباشرة
                DateTime startDate = targetDate.Date;                          // 13/04/2026 00:00:00
                DateTime endDate = DateTime.Now;             // تاريخ ووقت الآن
                int currentYear = targetDate.Year;

                DataTable dt = new DataTable();

                string sql = @"
            Select 
                A.VCH_DESCR v_desc,
                D.VDTT_TYPE v_Type,
                D.VDTT_YEAR v_Year,
                H.VCHT_SERIAL v_Serial,
                H.VCHT_BRANCH_INVOICE_NO As v_InvNO,
                ORION.GetBranchDesc(D.VDTT_STORE_TO) v_Store,
                to_char(H.VCHT_CURRENTDATE,'dd/MM/yyyy') v_Date,
                Sum(D.VDTT_TOTALROW) v_Total 
            From ORION.IN_VCHDTL_TRANS D 
            INNER Join ORION.IN_VCHHDR_TRANS H ON H.VCHT_TYPE=D.VDTT_TYPE And H.VCHT_SERIAL = D.VDTT_NUMBER 
            Inner Join ORION.IN_VCHTYPE A on A.VCH_CODE = D.VDTT_TYPE  
            Where D.VDTT_TYPE = '012'  
            AND H.VCHT_CURRENTDATE BETWEEN :StartDate AND :EndDate
            And D.VDTT_YEAR = :Year And H.VCHT_YEAR = :Year 
            GROUP BY A.VCH_DESCR,D.VDTT_TYPE,D.VDTT_YEAR,H.VCHT_SERIAL,D.VDTT_BRANCHNO,D.VDTT_STORE_TO,to_char(H.VCHT_CURRENTDATE,'dd/MM/yyyy'),H.VCHT_BRANCH_INVOICE_NO 
            Order by H.VCHT_SERIAL";

                using (var conn = new OracleConnection(_dynamicConnOrion))
                using (var cmd = new OracleCommand(sql, conn))
                using (var da = new OracleDataAdapter(cmd))
                {
                    // ✅ تمرير DateTime مباشرة بدون To_date في SQL
                    cmd.Parameters.Add("StartDate", OracleDbType.Date).Value = startDate;
                    cmd.Parameters.Add("EndDate", OracleDbType.Date).Value = endDate;
                    cmd.Parameters.Add("Year", OracleDbType.Int32).Value = currentYear;
                    da.Fill(dt);
                }

                string branchName = GetBranchDesc(branchId);
                ViewBag.BranchName = branchName;
                ViewBag.ReportDate = targetDate.ToString("yyyy/MM/dd");

                return View("PrintReturnVouchers", dt);
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"خطأ في طباعة المرتجعات: {ex.Message}";
                return View("Error", new ErrorViewModel { Message = $"خطأ في طباعة المرتجعات: {ex.Message}" });
            }
        }
        // PRINT
        public IActionResult Print(string type, int year, int serial, int branchNo)
        {
            try
            {
                // ✅ بناء الاتصال الديناميكي بناءً على الفرع القادم من الرابط
                string marketIp = GetMarketIpAddress(branchNo.ToString());
                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }

                DataSet ds = GetVoucherDetails(type, year, serial, branchNo);
                if (ds == null || ds.Tables[0].Rows.Count == 0) return NotFound();

                // Update print count only once (when first printed)
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    string updateSql = @"
                        UPDATE ORION.IN_VCHHDR_TRANS 
                        SET VCHT_PRINT_COUNT = NVL(VCHT_PRINT_COUNT, 0) + 1,
                            VCHT_PRINTED = 1
                        WHERE VCHT_TYPE = :Type
                        AND VCHT_YEAR = :Year
                        AND VCHT_SERIAL = :Serial
                        AND VCHT_BRANCHNO = :BranchNo
                        AND NVL(VCHT_PRINTED, 0) = 0";

                    using (var updateCmd = new OracleCommand(updateSql, conn))
                    {
                        updateCmd.Parameters.Add("Type", type);
                        updateCmd.Parameters.Add("Year", year);
                        updateCmd.Parameters.Add("Serial", serial);
                        updateCmd.Parameters.Add("BranchNo", branchNo);
                        updateCmd.ExecuteNonQuery();
                    }
                }

                // جلب اسم السوق وعرضه
                string branchName = GetBranchDesc(branchNo.ToString());
                ViewBag.BranchName = branchName;

                return View("Print", ds);
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"خطأ في طباعة الفاتورة: {ex.Message}";
                return View("Error", new ErrorViewModel { Message = $"خطأ في طباعة الفاتورة: {ex.Message}" });
            }
        }

        // PRINT PREVIEW
        public IActionResult PrintPreview(string type, int year, int serial, int branchNo)
        {
            try
            {
                // ✅ بناء الاتصال الديناميكي بناءً على الفرع القادم من الرابط
                string marketIp = GetMarketIpAddress(branchNo.ToString());
                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }

                DataSet ds = GetVoucherDetails(type, year, serial, branchNo);
                if (ds == null || ds.Tables[0].Rows.Count == 0) return NotFound();

                return View("PrintPreview", ds);
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"خطأ في معاينة الفاتورة: {ex.Message}";
                return View("Error", new ErrorViewModel { Message = $"خطأ في معاينة الفاتورة: {ex.Message}" });
            }
        }

        private DataSet GetVoucherDetails(string type, int year, int serial, int branchNo)
        {
            DataSet ds = new DataSet();
            try
            {
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    string headerSql = @"
                SELECT *
                FROM ORION.IN_VCHHDR_TRANS
                WHERE VCHT_TYPE = :Type
                AND VCHT_YEAR = :Year
                AND VCHT_SERIAL = :Serial";
                    using (var headerCmd = new OracleCommand(headerSql, conn))
                    {
                        headerCmd.Parameters.Add("Type", type);
                        headerCmd.Parameters.Add("Year", year);
                        headerCmd.Parameters.Add("Serial", serial);
                        new OracleDataAdapter(headerCmd).Fill(ds, "Header");
                    }
                    string detailSql = @"
                SELECT D.*, I.ITM_NAME
                FROM ORION.IN_VCHDTL_TRANS D
                LEFT JOIN ORION.IN_ITEMS I ON D.VDTT_ITMCODE = I.ITM_CODE
                WHERE D.VDTT_TYPE = :Type
                AND D.VDTT_YEAR = :Year
                AND D.VDTT_NUMBER = :Serial";
                    using (var detailCmd = new OracleCommand(detailSql, conn))
                    {
                        detailCmd.Parameters.Add("Type", type);
                        detailCmd.Parameters.Add("Year", year);
                        detailCmd.Parameters.Add("Serial", serial);
                        new OracleDataAdapter(detailCmd).Fill(ds, "Items");
                    }
                    // Print count update removed - now handled in Print action only
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطأ في جلب تفاصيل الفاتورة: {ex.Message}");
                throw;
            }
            return ds;
        }



        // BULK PRINT
        [HttpPost]
        public IActionResult PrintMultiple(List<int> selectedSerials, string type, int year, int branchNo)
        {
            try
            {
                // ✅ بناء الاتصال الديناميكي بناءً على الفرع القادم من الرابط
                string marketIp = GetMarketIpAddress(branchNo.ToString());
                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }

                if (selectedSerials == null || selectedSerials.Count == 0)
                {
                    return RedirectToAction("TransferVouchers");
                }

                List<DataSet> vouchers = new List<DataSet>();

                // ✅ فتح اتصال واحد للتحديث على كل الفواتير دفعة واحدة
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();

                    foreach (var serial in selectedSerials)
                    {
                        // ✅ تحديث عداد الطباعة لكل فاتورة (فقط إذا لم تُطبع مسبقاً)
                        string updateSql = @"
                    UPDATE ORION.IN_VCHHDR_TRANS 
                    SET VCHT_PRINT_COUNT = NVL(VCHT_PRINT_COUNT, 0) + 1,
                        VCHT_PRINTED = 1
                    WHERE VCHT_TYPE = :Type
                    AND VCHT_YEAR = :Year
                    AND VCHT_SERIAL = :Serial
                    AND VCHT_BRANCHNO = :BranchNo
                    AND NVL(VCHT_PRINTED, 0) = 0";

                        using (var updateCmd = new OracleCommand(updateSql, conn))
                        {
                            updateCmd.Parameters.Add("Type", type);
                            updateCmd.Parameters.Add("Year", year);
                            updateCmd.Parameters.Add("Serial", serial);
                            updateCmd.Parameters.Add("BranchNo", branchNo);
                            updateCmd.ExecuteNonQuery();
                        }

                        // ✅ جلب بيانات الفاتورة بعد التحديث
                        DataSet ds = GetVoucherDetails(type, year, serial, branchNo);
                        if (ds != null && ds.Tables[0].Rows.Count > 0)
                        {
                            vouchers.Add(ds);
                        }
                    }
                }

                if (vouchers.Count == 0) return NotFound();

                string branchName = GetBranchDesc(branchNo.ToString());
                ViewBag.BranchName = branchName;

                return View("PrintMultiple", vouchers);
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"خطأ في طباعة الفواتير المتعددة: {ex.Message}";
                return View("Error", new ErrorViewModel { Message = $"خطأ في طباعة الفواتير المتعددة: {ex.Message}" });
            }
        }


        // دالة مساعدة لجلب اسم الفرع
        private string GetBranchDesc(string storeNo)
        {
            try
            {
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    string sql = "SELECT ORION.GetBranchDesc(:StoreNo) FROM DUAL";
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("StoreNo", storeNo);
                        object result = cmd.ExecuteScalar();
                        return result != null ? result.ToString() : "";
                    }
                }
            }
            catch
            {
                return "";
            }
        }
        /// <summary>
        /// ///////////////////////////////////////////////////////////////////////
        /// </summary>
        /// <param name="year"></param>
        /// <param name="qohNo"></param>
        /// <returns></returns>
        #region QOH Master (Quantity On Hand - نظام الحصر والجرد)

        // GET: QOHMasterIndex - مع مزامنة تلقائية من المديرية
        public async Task<IActionResult> QOHMasterIndex(int? year, int? qohNo)
        {
            var viewModel = new MCE_Electronic_Orders.Models.QOH.QOHMasterIndexViewModel
            {
                Year = year ?? DateTime.Now.Year,
                QohNo = qohNo,
                QOHMasters = new List<MCE_Electronic_Orders.Models.QOH.QOHMasterViewModel>()
            };

            try
            {
                // ✅ الحصول على المستخدم والفرع لبناء الـ Connection String
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null) return RedirectToAction("Login", "Account");

                string branchId = currentUser.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);
                //string marketIp = GetMarketIpAddress("4");
                //string branchId ="4";

                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }

                // 1️⃣ تم إزالة المزامنة التلقائية من هنا لتحسين سرعة الصفحة.
                // يمكن استخدام زر "مزامنة من المديرية" يدوياً عند الحاجة.

                // 2️⃣ عرض البيانات من ORION.QOH_MASTER
                string sql = @"
                    SELECT 
                        QOH_NO, QOH_TYPE,
                        DECODE(QOH_TYPE, 1, 'حصر مع التوقف', 2, 'حصر مع الاستمرار') AS QOH_TYPE1,
                        QOH_MARKETS_CODE, QOH_DATE, QOH_STATUS, QOH_PRINT_DATE, 
                        QOH_SPECIAL_NOTE, QOH_YEAR, QOH_INSERT_DATE, QOH_MODIFY_USER, QOH_FLAG,
                        DECODE(QOH_FLAG,
                            1, 'تم إدخال الحصر',
                            4, 'تم طباعة مسودة الحصر',
                            5, 'تم طباعة نموذج الحصر النهائي',
                            6, 'تم تفعيل الحصر بالأسواق',
                            7, 'تم حفظ الكميات بالأسواق',
                            8, 'تم ترحيل الحصر الى المديرية ولا يمكن التعديل عليه',
                            9, 'تم طباعة مسودة مباشرة الحصر',
                            10, 'تم طباعة المباشرة النهائي',
                            11, 'تم تفعيل المباشرة',
                            12, 'تم الغاء تفعيل الحصر'
                        ) AS QOH_FLAG1,
                        DECODE(QOH_STATUS, 1, 'فعال', 2, 'متوقف') AS QOH_STATUS1,
                        (SELECT SUM(QOH_ITEM_QTY) FROM ORION.QOH_ITEMS 
                         WHERE QOH_NO = QOH_MASTER.QOH_NO AND QOH_YEAR = QOH_MASTER.QOH_YEAR) AS QTY_SUM
                    FROM ORION.QOH_MASTER
                    WHERE QOH_FLAG IN (6, 7, 8)
                      AND QOH_YEAR = :Year";

                if (qohNo.HasValue)
                    sql += " AND QOH_NO = :QohNo";

                sql += " ORDER BY TO_NUMBER(QOH_YEAR) DESC, TO_NUMBER(QOH_NO) DESC";

                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("Year", viewModel.Year);
                        if (qohNo.HasValue)
                            cmd.Parameters.Add("QohNo", qohNo.Value);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                viewModel.QOHMasters.Add(new MCE_Electronic_Orders.Models.QOH.QOHMasterViewModel
                                {
                                    QohNo = Convert.ToInt32(reader["QOH_NO"]),
                                    QohType = Convert.ToInt32(reader["QOH_TYPE"]),
                                    QohTypeDesc = reader["QOH_TYPE1"].ToString(),
                                    QohMarketsCode = reader["QOH_MARKETS_CODE"].ToString(),
                                    QohDate = Convert.ToDateTime(reader["QOH_DATE"]),
                                    QohStatus = Convert.ToInt32(reader["QOH_STATUS"]),
                                    QohStatusDesc = reader["QOH_STATUS1"].ToString(),
                                    QohPrintDate = reader["QOH_PRINT_DATE"] != DBNull.Value ? Convert.ToDateTime(reader["QOH_PRINT_DATE"]) : (DateTime?)null,
                                    QohSpecialNote = reader["QOH_SPECIAL_NOTE"].ToString(),
                                    QohYear = Convert.ToInt32(reader["QOH_YEAR"]),
                                    QohInsertDate = Convert.ToDateTime(reader["QOH_INSERT_DATE"]),
                                    QohModifyUser = reader["QOH_MODIFY_USER"]?.ToString(),
                                    QohFlag = Convert.ToInt32(reader["QOH_FLAG"]),
                                    QohFlagDesc = reader["QOH_FLAG1"].ToString(),
                                    QtySum = reader["QTY_SUM"] != DBNull.Value ? Convert.ToDecimal(reader["QTY_SUM"]) : (decimal?)null
                                });
                            }
                        }
                    }
                }

                viewModel.IsSuccess = true;
            }
            catch (Exception ex)
            {
                viewModel.Message = $"حدث خطأ: {ex.Message}";
                viewModel.IsSuccess = false;
            }

            return View(viewModel);
        }

        // دالة مساعدة للمزامنة التلقائية من COMMDIV
        private async Task AutoSyncFromCOMDIV(int year)
        {
            try
            {
                // 1. Get HQ connection string
                string hqConnStr;
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    string sql = "SELECT SER_CONSTR FROM ORION.SYS_DBCON WHERE SER_ID = 1";
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        var result = await cmd.ExecuteScalarAsync();
                        hqConnStr = result?.ToString();
                    }
                }

                if (string.IsNullOrEmpty(hqConnStr))
                    return;

                // 2. Fetch QOH Masters from COMMDIV
                DataTable dtMasters;
                string sqlMasters = $@"
                    SELECT QOH_NO, QOH_TYPE, QOH_MARKETS_CODE, QOH_DATE, QOH_STATUS, 
                           QOH_PRINT_DATE, QOH_SPECIAL_NOTE, QOH_YEAR, QOH_INSERT_DATE, 
                           QOH_INSERT_USER, QOH_FLAG
                    FROM COMMDIV.QOH_MASTER
                    WHERE QOH_FLAG = 6 
                      AND QOH_FLAG NOT IN (8, 12, 13, 14)
                      AND QOH_YEAR = {year}";

                using (var conn = new OracleConnection(hqConnStr))
                {
                    await conn.OpenAsync();
                    using (var adapter = new OracleDataAdapter(sqlMasters, conn))
                    {
                        dtMasters = new DataTable();
                        adapter.Fill(dtMasters);
                    }
                }

                // 3. Insert each master with its items if not exists
                foreach (DataRow masterRow in dtMasters.Rows)
                {
                    int qohNo = Convert.ToInt32(masterRow["QOH_NO"]);
                    int qohYear = Convert.ToInt32(masterRow["QOH_YEAR"]);

                    // Check if already exists in ORION
                    bool exists;
                    using (var conn = new OracleConnection(_dynamicConnOrion))
                    {
                        await conn.OpenAsync();
                        string checkSql = "SELECT COUNT(*) FROM ORION.QOH_MASTER WHERE QOH_NO = :QohNo AND QOH_YEAR = :QohYear";
                        using (var cmd = new OracleCommand(checkSql, conn))
                        {
                            cmd.Parameters.Add("QohNo", qohNo);
                            cmd.Parameters.Add("QohYear", qohYear);
                            var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                            exists = count > 0;
                        }
                    }

                    if (exists) continue; // Skip if already exists

                    // Fetch items from COMMDIV
                    DataTable dtItems;
                    string sqlItems = $@"
                        SELECT QOH_NO, QOH_ITEM_NO, QOH_ITEM_BARCODE, QOH_AGR_NO, 
                               ITEM_CURR_PRICE, QOH_COMPANY, QOH_STATUS, QOH_YEAR, 
                               QOH_INSERT_DATE, QOH_INSERT_USER, QOH_FLAG, QOH_IS_OFFER
                        FROM COMMDIV.QOH_ITEMS
                        WHERE QOH_FLAG = 6 
                          AND QOH_NO = {qohNo} 
                          AND QOH_YEAR = {qohYear}";

                    using (var conn = new OracleConnection(hqConnStr))
                    {
                        await conn.OpenAsync();
                        using (var adapter = new OracleDataAdapter(sqlItems, conn))
                        {
                            dtItems = new DataTable();
                            adapter.Fill(dtItems);
                        }
                    }

                    // Insert with transaction
                    using (var conn = new OracleConnection(_dynamicConnOrion))
                    {
                        await conn.OpenAsync();
                        using (var transaction = conn.BeginTransaction())
                        {
                            try
                            {
                                // Insert master
                                string insertMasterSql = @"
                                    INSERT INTO ORION.QOH_MASTER 
                                    (QOH_NO, QOH_TYPE, QOH_MARKETS_CODE, QOH_DATE, QOH_STATUS, 
                                     QOH_PRINT_DATE, QOH_SPECIAL_NOTE, QOH_YEAR, QOH_INSERT_DATE, QOH_FLAG)
                                    VALUES (:QohNo, :QohType, :MarketsCode, :QohDate, :Status, 
                                            :PrintDate, :SpecialNote, :Year, SYSDATE, :Flag)";

                                using (var cmd = new OracleCommand(insertMasterSql, conn))
                                {
                                    cmd.Transaction = transaction;
                                    cmd.Parameters.Add("QohNo", masterRow["QOH_NO"]);
                                    cmd.Parameters.Add("QohType", masterRow["QOH_TYPE"]);
                                    cmd.Parameters.Add("MarketsCode", masterRow["QOH_MARKETS_CODE"]);
                                    cmd.Parameters.Add("QohDate", masterRow["QOH_DATE"]);
                                    cmd.Parameters.Add("Status", masterRow["QOH_STATUS"]);
                                    cmd.Parameters.Add("PrintDate", masterRow["QOH_PRINT_DATE"]);
                                    cmd.Parameters.Add("SpecialNote", masterRow["QOH_SPECIAL_NOTE"]);
                                    cmd.Parameters.Add("Year", masterRow["QOH_YEAR"]);
                                    cmd.Parameters.Add("Flag", masterRow["QOH_FLAG"]);
                                    await cmd.ExecuteNonQueryAsync();
                                }

                                // Bulk insert items
                                if (dtItems.Rows.Count > 0)
                                {
                                    string insertItemsSql = @"
                                        INSERT INTO ORION.QOH_ITEMS 
                                        (QOH_NO, QOH_ITEM_NO, QOH_ITEM_BARCODE, QOH_AGR_NO, 
                                         ITEM_CURR_PRICE, QOH_COMPANY, QOH_STATUS, QOH_YEAR, 
                                         QOH_INSERT_DATE, QOH_FLAG, QOH_IS_OFFER)
                                        VALUES (:1, :2, :3, :4, :5, :6, :7, :8, :9, :10, :11)";

                                    using (var cmd = new OracleCommand(insertItemsSql, conn))
                                    {
                                        cmd.Transaction = transaction;
                                        cmd.ArrayBindCount = dtItems.Rows.Count;

                                        var qohNos = new int[dtItems.Rows.Count];
                                        var itemNos = new string[dtItems.Rows.Count];
                                        var barcodes = new string[dtItems.Rows.Count];
                                        var agrNos = new string[dtItems.Rows.Count];
                                        var prices = new string[dtItems.Rows.Count];
                                        var companies = new int[dtItems.Rows.Count];
                                        var statuses = new int[dtItems.Rows.Count];
                                        var years = new int[dtItems.Rows.Count];
                                        var insertDates = new DateTime[dtItems.Rows.Count];
                                        var flags = new int[dtItems.Rows.Count];
                                        var isOffers = new int[dtItems.Rows.Count];

                                        for (int i = 0; i < dtItems.Rows.Count; i++)
                                        {
                                            qohNos[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_NO"]);
                                            itemNos[i] = dtItems.Rows[i]["QOH_ITEM_NO"].ToString();
                                            barcodes[i] = dtItems.Rows[i]["QOH_ITEM_BARCODE"].ToString();
                                            agrNos[i] = dtItems.Rows[i]["QOH_AGR_NO"].ToString();
                                            prices[i] = dtItems.Rows[i]["ITEM_CURR_PRICE"].ToString();
                                            companies[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_COMPANY"]);
                                            statuses[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_STATUS"]);
                                            years[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_YEAR"]);
                                            insertDates[i] = Convert.ToDateTime(dtItems.Rows[i]["QOH_INSERT_DATE"]);
                                            flags[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_FLAG"]);
                                            isOffers[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_IS_OFFER"]);
                                        }

                                        cmd.Parameters.Add("QOH_NO", OracleDbType.Int32).Value = qohNos;
                                        cmd.Parameters.Add("QOH_ITEM_NO", OracleDbType.Varchar2).Value = itemNos;
                                        cmd.Parameters.Add("QOH_ITEM_BARCODE", OracleDbType.Varchar2).Value = barcodes;
                                        cmd.Parameters.Add("QOH_AGR_NO", OracleDbType.Varchar2).Value = agrNos;
                                        cmd.Parameters.Add("ITEM_CURR_PRICE", OracleDbType.Varchar2).Value = prices;
                                        cmd.Parameters.Add("QOH_COMPANY", OracleDbType.Int32).Value = companies;
                                        cmd.Parameters.Add("QOH_STATUS", OracleDbType.Int32).Value = statuses;
                                        cmd.Parameters.Add("QOH_YEAR", OracleDbType.Int32).Value = years;
                                        cmd.Parameters.Add("QOH_INSERT_DATE", OracleDbType.Date).Value = insertDates;
                                        cmd.Parameters.Add("QOH_FLAG", OracleDbType.Int32).Value = flags;
                                        cmd.Parameters.Add("QOH_IS_OFFER", OracleDbType.Int32).Value = isOffers;

                                        await cmd.ExecuteNonQueryAsync();
                                    }
                                }

                                transaction.Commit();
                            }
                            catch
                            {
                                transaction.Rollback();
                                // Silent fail - continue with next record
                            }
                        }
                    }
                }
            }
            catch
            {
                // Silent fail - page will show existing data from ORION
            }
        }

        // POST: SyncQOHFromHQ - مزامنة الحصورات من المديرية
        [HttpPost]
        public async Task<IActionResult> SyncQOHFromHQ(int year)
        {
            try
            {
                // ✅ الحصول على المستخدم والفرع لبناء الـ Connection String
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null)
                    return Json(new { success = false, message = "خطأ في تحديد المستخدم" });

                string branchId = currentUser.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);
                //string marketIp = GetMarketIpAddress("4");
                //string branchId ="4";


                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }

                // 1. Get HQ connection string
                string hqConnStr;
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    string sql = "SELECT SER_CONSTR FROM ORION.SYS_DBCON WHERE SER_ID = 1";
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        var result = await cmd.ExecuteScalarAsync();
                        hqConnStr = result?.ToString();
                    }
                }

                if (string.IsNullOrEmpty(hqConnStr))
                {
                    return Json(new { success = false, message = "لم يتم العثور على إعدادات الاتصال بالمديرية" });
                }

                // 2. Fetch QOH Masters from HQ
                DataTable dtMasters;
                string sqlMasters = $@"
                    SELECT QOH_NO, QOH_TYPE, QOH_MARKETS_CODE, QOH_DATE, QOH_STATUS, 
                           QOH_PRINT_DATE, QOH_SPECIAL_NOTE, QOH_YEAR, QOH_INSERT_DATE, 
                           QOH_INSERT_USER, QOH_FLAG
                    FROM COMMDIV.QOH_MASTER
                    WHERE QOH_FLAG = 6 
                      AND QOH_FLAG NOT IN (8, 12, 13, 14)
                      AND QOH_YEAR = {year}";

                using (var conn = new OracleConnection(hqConnStr))
                {
                    await conn.OpenAsync();
                    using (var adapter = new OracleDataAdapter(sqlMasters, conn))
                    {
                        dtMasters = new DataTable();
                        adapter.Fill(dtMasters);
                    }
                }

                int syncedCount = 0;

                // 3. Insert each master with its items
                foreach (DataRow masterRow in dtMasters.Rows)
                {
                    int qohNo = Convert.ToInt32(masterRow["QOH_NO"]);
                    int qohYear = Convert.ToInt32(masterRow["QOH_YEAR"]);

                    // Check if already exists
                    bool exists;
                    using (var conn = new OracleConnection(_dynamicConnOrion))
                    {
                        await conn.OpenAsync();
                        string checkSql = "SELECT COUNT(*) FROM QOH_MASTER WHERE QOH_NO = :QohNo AND QOH_YEAR = :QohYear";
                        using (var cmd = new OracleCommand(checkSql, conn))
                        {
                            cmd.Parameters.Add("QohNo", qohNo);
                            cmd.Parameters.Add("QohYear", qohYear);
                            var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                            exists = count > 0;
                        }
                    }

                    if (exists) continue;

                    // Fetch items from HQ
                    DataTable dtItems;
                    string sqlItems = $@"
                        SELECT QOH_NO, QOH_ITEM_NO, QOH_ITEM_BARCODE, QOH_AGR_NO, 
                               ITEM_CURR_PRICE, QOH_COMPANY, QOH_STATUS, QOH_YEAR, 
                               QOH_INSERT_DATE, QOH_INSERT_USER, QOH_FLAG, QOH_IS_OFFER
                        FROM COMMDIV.QOH_ITEMS
                        WHERE QOH_FLAG = 6 
                          AND QOH_NO = {qohNo} 
                          AND QOH_YEAR = {qohYear}";

                    using (var conn = new OracleConnection(hqConnStr))
                    {
                        await conn.OpenAsync();
                        using (var adapter = new OracleDataAdapter(sqlItems, conn))
                        {
                            dtItems = new DataTable();
                            adapter.Fill(dtItems);
                        }
                    }

                    // Insert with transaction
                    using (var conn = new OracleConnection(_dynamicConnOrion))
                    {
                        await conn.OpenAsync();
                        using (var transaction = conn.BeginTransaction())
                        {
                            try
                            {
                                // Insert master
                                string insertMasterSql = @"
                                    INSERT INTO ORION.QOH_MASTER 
                                    (QOH_NO, QOH_TYPE, QOH_MARKETS_CODE, QOH_DATE, QOH_STATUS, 
                                     QOH_PRINT_DATE, QOH_SPECIAL_NOTE, QOH_YEAR, QOH_INSERT_DATE, QOH_FLAG)
                                    VALUES (:QohNo, :QohType, :MarketsCode, :QohDate, :Status, 
                                            :PrintDate, :SpecialNote, :Year, SYSDATE, :Flag)";

                                using (var cmd = new OracleCommand(insertMasterSql, conn))
                                {
                                    cmd.Transaction = transaction;
                                    cmd.Parameters.Add("QohNo", masterRow["QOH_NO"]);
                                    cmd.Parameters.Add("QohType", masterRow["QOH_TYPE"]);
                                    cmd.Parameters.Add("MarketsCode", masterRow["QOH_MARKETS_CODE"]);
                                    cmd.Parameters.Add("QohDate", masterRow["QOH_DATE"]);
                                    cmd.Parameters.Add("Status", masterRow["QOH_STATUS"]);
                                    cmd.Parameters.Add("PrintDate", masterRow["QOH_PRINT_DATE"]);
                                    cmd.Parameters.Add("SpecialNote", masterRow["QOH_SPECIAL_NOTE"]);
                                    cmd.Parameters.Add("Year", masterRow["QOH_YEAR"]);
                                    cmd.Parameters.Add("Flag", masterRow["QOH_FLAG"]);
                                    await cmd.ExecuteNonQueryAsync();
                                }

                                // Bulk insert items
                                if (dtItems.Rows.Count > 0)
                                {
                                    string insertItemsSql = @"
                                        INSERT INTO ORION.QOH_ITEMS 
                                        (QOH_NO, QOH_ITEM_NO, QOH_ITEM_BARCODE, QOH_AGR_NO, 
                                         ITEM_CURR_PRICE, QOH_COMPANY, QOH_STATUS, QOH_YEAR, 
                                         QOH_INSERT_DATE, QOH_FLAG, QOH_IS_OFFER)
                                        VALUES (:1, :2, :3, :4, :5, :6, :7, :8, :9, :10, :11)";

                                    using (var cmd = new OracleCommand(insertItemsSql, conn))
                                    {
                                        cmd.Transaction = transaction;
                                        cmd.ArrayBindCount = dtItems.Rows.Count;

                                        var qohNos = new int[dtItems.Rows.Count];
                                        var itemNos = new string[dtItems.Rows.Count];
                                        var barcodes = new string[dtItems.Rows.Count];
                                        var agrNos = new string[dtItems.Rows.Count];
                                        var prices = new string[dtItems.Rows.Count];
                                        var companies = new int[dtItems.Rows.Count];
                                        var statuses = new int[dtItems.Rows.Count];
                                        var years = new int[dtItems.Rows.Count];
                                        var insertDates = new DateTime[dtItems.Rows.Count];
                                        var flags = new int[dtItems.Rows.Count];
                                        var isOffers = new int[dtItems.Rows.Count];

                                        for (int i = 0; i < dtItems.Rows.Count; i++)
                                        {
                                            qohNos[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_NO"]);
                                            itemNos[i] = dtItems.Rows[i]["QOH_ITEM_NO"].ToString();
                                            barcodes[i] = dtItems.Rows[i]["QOH_ITEM_BARCODE"].ToString();
                                            agrNos[i] = dtItems.Rows[i]["QOH_AGR_NO"].ToString();
                                            prices[i] = dtItems.Rows[i]["ITEM_CURR_PRICE"].ToString();
                                            companies[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_COMPANY"]);
                                            statuses[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_STATUS"]);
                                            years[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_YEAR"]);
                                            insertDates[i] = Convert.ToDateTime(dtItems.Rows[i]["QOH_INSERT_DATE"]);
                                            flags[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_FLAG"]);
                                            isOffers[i] = Convert.ToInt32(dtItems.Rows[i]["QOH_IS_OFFER"]);
                                        }

                                        cmd.Parameters.Add("QOH_NO", OracleDbType.Int32).Value = qohNos;
                                        cmd.Parameters.Add("QOH_ITEM_NO", OracleDbType.Varchar2).Value = itemNos;
                                        cmd.Parameters.Add("QOH_ITEM_BARCODE", OracleDbType.Varchar2).Value = barcodes;
                                        cmd.Parameters.Add("QOH_AGR_NO", OracleDbType.Varchar2).Value = agrNos;
                                        cmd.Parameters.Add("ITEM_CURR_PRICE", OracleDbType.Varchar2).Value = prices;
                                        cmd.Parameters.Add("QOH_COMPANY", OracleDbType.Int32).Value = companies;
                                        cmd.Parameters.Add("QOH_STATUS", OracleDbType.Int32).Value = statuses;
                                        cmd.Parameters.Add("QOH_YEAR", OracleDbType.Int32).Value = years;
                                        cmd.Parameters.Add("QOH_INSERT_DATE", OracleDbType.Date).Value = insertDates;
                                        cmd.Parameters.Add("QOH_FLAG", OracleDbType.Int32).Value = flags;
                                        cmd.Parameters.Add("QOH_IS_OFFER", OracleDbType.Int32).Value = isOffers;

                                        await cmd.ExecuteNonQueryAsync();
                                    }
                                }

                                transaction.Commit();
                                syncedCount++;
                            }
                            catch
                            {
                                transaction.Rollback();
                                throw;
                            }
                        }
                    }
                }

                return Json(new { success = true, message = $"تمت مزامنة {syncedCount} حصر بنجاح" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }

        // GET: QOHEdit - صفحة تعديل الحصر التفاعلية (مثل IN_FrmPOS_QOH)
        public async Task<IActionResult> QOHEdit(int qohNo, int year)
        {
            var viewModel = new MCE_Electronic_Orders.Models.QOH.QOHDetailsViewModel
            {
                Items = new List<MCE_Electronic_Orders.Models.QOH.QOHItemViewModel>()
            };

            try
            {
                // ✅ الحصول على المستخدم والفرع لبناء الـ Connection String
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null) return RedirectToAction("Login", "Account");

                string branchId = currentUser.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);
                //string marketIp = GetMarketIpAddress("4");
                //string branchId ="4";


                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }

                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();

                    // Get master
                    string sqlMaster = @"
                        SELECT QOH_NO, QOH_TYPE,
                               DECODE(QOH_TYPE, 1, 'حصر مع التوقف', 2, 'حصر مع الاستمرار') AS QOH_TYPE1,
                               QOH_MARKETS_CODE, QOH_DATE, QOH_STATUS,
                               DECODE(QOH_STATUS, 1, 'فعال', 2, 'متوقف') AS QOH_STATUS1,
                               QOH_PRINT_DATE, QOH_SPECIAL_NOTE, QOH_YEAR, 
                               QOH_INSERT_DATE, QOH_MODIFY_USER, QOH_FLAG,
                               DECODE(QOH_FLAG,
                                   1, 'تم إدخال الحصر',
                                   4, 'تم طباعة مسودة الحصر',
                                   5, 'تم طباعة نموذج الحصر النهائي',
                                   6, 'تم تفعيل الحصر بالأسواق',
                                   7, 'تم حفظ الكميات بالأسواق',
                                   8, 'تم ترحيل الحصر الى المديرية ولا يمكن التعديل عليه',
                                   9, 'تم طباعة مسودة مباشرة الحصر',
                                   10, 'تم طباعة المباشرة النهائي',
                                   11, 'تم تفعيل المباشرة',
                                   12, 'تم الغاء تفعيل الحصر'
                               ) AS QOH_FLAG1
                        FROM ORION.QOH_MASTER
                        WHERE QOH_NO = :QohNo AND QOH_YEAR = :Year";

                    using (var cmd = new OracleCommand(sqlMaster, conn))
                    {
                        cmd.Parameters.Add("QohNo", qohNo);
                        cmd.Parameters.Add("Year", year);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                viewModel.Master = new MCE_Electronic_Orders.Models.QOH.QOHMasterViewModel
                                {
                                    QohNo = Convert.ToInt32(reader["QOH_NO"]),
                                    QohType = Convert.ToInt32(reader["QOH_TYPE"]),
                                    QohTypeDesc = reader["QOH_TYPE1"].ToString(),
                                    QohMarketsCode = reader["QOH_MARKETS_CODE"].ToString(),
                                    QohDate = Convert.ToDateTime(reader["QOH_DATE"]),
                                    QohStatus = Convert.ToInt32(reader["QOH_STATUS"]),
                                    QohStatusDesc = reader["QOH_STATUS1"].ToString(),
                                    QohPrintDate = reader["QOH_PRINT_DATE"] != DBNull.Value ? Convert.ToDateTime(reader["QOH_PRINT_DATE"]) : (DateTime?)null,
                                    QohSpecialNote = reader["QOH_SPECIAL_NOTE"].ToString(),
                                    QohYear = Convert.ToInt32(reader["QOH_YEAR"]),
                                    QohInsertDate = Convert.ToDateTime(reader["QOH_INSERT_DATE"]),
                                    QohModifyUser = reader["QOH_MODIFY_USER"]?.ToString(),
                                    QohFlag = Convert.ToInt32(reader["QOH_FLAG"]),
                                    QohFlagDesc = reader["QOH_FLAG1"].ToString()
                                };
                            }
                        }
                    }

                    // Get items
                    string sqlItems = @"
                        SELECT I.QOH_NO, I.QOH_ITEM_NO, I.QOH_ITEM_BARCODE, I.QOH_AGR_NO,
                               I.ITEM_CURR_PRICE, I.QOH_COMPANY, I.QOH_STATUS, I.QOH_YEAR,
                               I.QOH_INSERT_DATE, I.QOH_FLAG, I.QOH_IS_OFFER, I.QOH_ITEM_QTY,
                               IT.ITM_NAME AS ITEM_NAME,
                               -- MARKETSDATA.GetCompanyDesc(I.QOH_COMPANY) AS COMPANY_NAME
                               '' AS COMPANY_NAME
                        FROM ORION.QOH_ITEMS I
                        LEFT JOIN ORION.IN_ITEMS IT ON IT.ITM_CODE = I.QOH_ITEM_NO
                        WHERE I.QOH_NO = :QohNo AND I.QOH_YEAR = :Year
                        ORDER BY I.QOH_ITEM_NO";

                    using (var cmd = new OracleCommand(sqlItems, conn))
                    {
                        cmd.Parameters.Add("QohNo", qohNo);
                        cmd.Parameters.Add("Year", year);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                viewModel.Items.Add(new MCE_Electronic_Orders.Models.QOH.QOHItemViewModel
                                {
                                    QohNo = Convert.ToInt32(reader["QOH_NO"]),
                                    QohItemNo = reader["QOH_ITEM_NO"].ToString(),
                                    QohItemBarcode = reader["QOH_ITEM_BARCODE"].ToString(),
                                    QohAgrNo = reader["QOH_AGR_NO"].ToString(),
                                    ItemCurrPrice = Convert.ToDecimal(reader["ITEM_CURR_PRICE"]),
                                    QohCompany = Convert.ToInt32(reader["QOH_COMPANY"]),
                                    QohStatus = Convert.ToInt32(reader["QOH_STATUS"]),
                                    QohYear = Convert.ToInt32(reader["QOH_YEAR"]),
                                    QohInsertDate = Convert.ToDateTime(reader["QOH_INSERT_DATE"]),
                                    QohFlag = Convert.ToInt32(reader["QOH_FLAG"]),
                                    QohIsOffer = Convert.ToInt32(reader["QOH_IS_OFFER"]),
                                    QohItemQty = reader["QOH_ITEM_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["QOH_ITEM_QTY"]) : (decimal?)null,
                                    ItemName = reader["ITEM_NAME"]?.ToString(),
                                    CompanyName = reader["COMPANY_NAME"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"حدث خطأ: {ex.Message}";
            }

            return View(viewModel);
        }
        // POST: TransferQOH - ترحيل الحصر إلى المديرية (محدّث ليطابق منطق VB.NET)
        [HttpPost]
        public async Task<IActionResult> TransferQOH(int qohNo, int year)
        {
            try
            {
                // 1. جلب المستخدم الحالي
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null)
                    return Json(new { success = false, message = "خطأ في تحديد المستخدم" });

                string username = currentUser.UserName;
                string branchId = currentUser.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);
                //string marketIp = GetMarketIpAddress("4");
                //string branchId ="4";


                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }

                // 2. جلب connection string للمديرية
                string hqConnStr = await GetHQConnectionString();
                if (string.IsNullOrEmpty(hqConnStr))
                    return Json(new { success = false, message = "لم يتم العثور على إعدادات الاتصال بالمديرية" });

                // 3. فحص ما قبل الترحيل - التأكد أن الحصر غير مغلق من المديرية
                bool canTransfer = await CheckBeforeTransferToCOMDIV(qohNo, year, hqConnStr);
                if (!canTransfer)
                    return Json(new { success = false, message = "تم إغلاق الحصر من قبل المديرية" });

                // 4. فحص أن QOH_FLAG = 7 (تم الحفظ)
                int currentFlag = await GetQOHFlag(qohNo, year);
                if (currentFlag != 7)
                    return Json(new { success = false, message = "يجب حفظ الحصر أولاً قبل الترحيل" });

                // 5. تحديث QOH_MARKETS في المديرية
                bool marketsUpdated = await UpdateQOHMarkets(qohNo, year, branchId, username, hqConnStr);
                if (!marketsUpdated)
                    return Json(new { success = false, message = "فشل تحديث QOH_MARKETS في المديرية" });

                // 6. إدراج البيانات في QOH_SUMMARY
                bool summaryInserted = await InsertToQOHSummary(qohNo, year, branchId, username, hqConnStr);
                if (!summaryInserted)
                {
                    // في حالة الفشل، تحديث FLAG المحلي إلى 8
                    await UpdateLocalFlagTo8(qohNo, year);
                    return Json(new { success = false, message = "تم إغلاق الحصر من قبل الشعبة التجارية" });
                }

                // 7. تحديث FLAG المحلي إلى 8 بعد النجاح
                await UpdateLocalFlagTo8(qohNo, year);

                return Json(new { success = true, message = "تم الترحيل بنجاح" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"حدث خطأ أثناء الترحيل: {ex.Message}" });
            }
        }

        // Helper: جلب connection string للمديرية
        private async Task<string> GetHQConnectionString()
        {
            try
            {
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    string sql = "SELECT SER_CONSTR FROM ORION.SYS_DBCON WHERE SER_ID = 1";
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        var result = await cmd.ExecuteScalarAsync();
                        return result?.ToString();
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        // Helper: فحص ما قبل الترحيل - التأكد أن الحصر غير مغلق من المديرية
        private async Task<bool> CheckBeforeTransferToCOMDIV(int qohNo, int year, string hqConnStr)
        {
            try
            {
                using (var conn = new OracleConnection(hqConnStr))
                {
                    await conn.OpenAsync();
                    string sql = @"
                        SELECT COUNT(*) 
                        FROM COMMDIV.QOH_MASTER 
                        WHERE QOH_NO = :QohNo 
                          AND QOH_YEAR = :Year 
                          AND QOH_FLAG IN (8, 12, 13, 14)";

                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("QohNo", qohNo);
                        cmd.Parameters.Add("Year", year);
                        int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                        return count == 0; // true إذا لم يكن مغلق
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        // Helper: جلب QOH_FLAG الحالي
        private async Task<int> GetQOHFlag(int qohNo, int year)
        {
            try
            {
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    string sql = "SELECT QOH_FLAG FROM ORION.QOH_MASTER WHERE QOH_NO = :QohNo AND QOH_YEAR = :Year";
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("QohNo", qohNo);
                        cmd.Parameters.Add("Year", year);
                        var result = await cmd.ExecuteScalarAsync();
                        return result != null ? Convert.ToInt32(result) : 0;
                    }
                }
            }
            catch
            {
                return 0;
            }
        }

        // Helper: تحديث QOH_MARKETS في المديرية
        private async Task<bool> UpdateQOHMarkets(int qohNo, int year, string branchId, string username, string hqConnStr)
        {
            try
            {
                using (var conn = new OracleConnection(hqConnStr))
                {
                    await conn.OpenAsync();
                    string sql = @"
UPDATE COMMDIV.QOH_MARKETS 
SET QOH_FLAG = 8, 
    QOH_INSERT_USER = :Username
WHERE QOH_NO = :QohNo 
  AND QOH_MARKET_NO = DECODE(:BranchNo1,
                             2, 216,
                             3, 202,
                             4, 100,
                             7, 225,
                             8, 132,
                             :BranchNo2)
  AND QOH_YEAR = :Year";
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("Username", username);
                        cmd.Parameters.Add("QohNo", qohNo);
                        cmd.Parameters.Add("BranchNo1", branchId);  // أول ظهور في DECODE
                        cmd.Parameters.Add("BranchNo2", branchId);  // ثاني ظهور (القيمة الافتراضية)
                        cmd.Parameters.Add("Year", year);

                        int rows = await cmd.ExecuteNonQueryAsync();
                        return rows > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }
        // Helper: إدراج البيانات في QOH_SUMMARY
        private async Task<bool> InsertToQOHSummary(int qohNo, int year, string branchId, string username, string hqConnStr)
        {
            try
            {
                // 1. جلب البيانات من ORION
                DataTable items;
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    string sql = @"
                        SELECT B.QOH_NO, A.QOH_YEAR, B.QOH_TYPE, A.QOH_ITEM_NO, 
                               A.QOH_ITEM_QTY, B.QOH_STATUS, A.ITEM_CURR_PRICE
                        FROM ORION.QOH_ITEMS A 
                        INNER JOIN ORION.QOH_MASTER B 
                          ON A.QOH_NO = B.QOH_NO AND A.QOH_YEAR = B.QOH_YEAR
                        WHERE B.QOH_FLAG = 7 
                          AND B.QOH_NO = :QohNo 
                          AND B.QOH_YEAR = :Year";

                    using (var adapter = new OracleDataAdapter(sql, conn))
                    {
                        adapter.SelectCommand.Parameters.Add("QohNo", qohNo);
                        adapter.SelectCommand.Parameters.Add("Year", year);
                        items = new DataTable();
                        adapter.Fill(items);
                    }
                }

                if (items.Rows.Count == 0)
                    return false;

                // 2. إدراج في COMMDIV.QOH_SUMMARY
                using (var conn = new OracleConnection(hqConnStr))
                {
                    await conn.OpenAsync();
                    string insertSql = @"
                        INSERT INTO COMMDIV.QOH_SUMMARY (
                            QOH_NO, QOH_YEAR, QOH_TYPE, QOH_ITEM_NO, QOH_ITEM_QTY, 
                            QOH_STATUS, QOH_INSERT_DATE, QOH_INSERT_USER, QOH_FLAG, 
                            QOH_MARKET_NO, ITEM_CURR_PRICE
                        ) VALUES (
                            :QohNo, :Year, :Type, :ItemNo, :Qty, 
                            :Status, SYSDATE, :Username, 8, 
                            :BranchNo, :Price
                        )";

                    foreach (DataRow row in items.Rows)
                    {
                        using (var cmd = new OracleCommand(insertSql, conn))
                        {
                            cmd.Parameters.Add("QohNo", row["QOH_NO"]);
                            cmd.Parameters.Add("Year", row["QOH_YEAR"]);
                            cmd.Parameters.Add("Type", row["QOH_TYPE"]);
                            cmd.Parameters.Add("ItemNo", row["QOH_ITEM_NO"]);
                            cmd.Parameters.Add("Qty", row["QOH_ITEM_QTY"]);
                            cmd.Parameters.Add("Status", row["QOH_STATUS"]);
                            cmd.Parameters.Add("Username", username);
                            cmd.Parameters.Add("BranchNo", branchId);
                            cmd.Parameters.Add("Price", row["ITEM_CURR_PRICE"]);
                            await cmd.ExecuteNonQueryAsync();
                        }
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        // Helper: تحديث FLAG المحلي إلى 8 بعد الترحيل
        private async Task UpdateLocalFlagTo8(int qohNo, int year)
        {
            using (var conn = new OracleConnection(_dynamicConnOrion))
            {
                await conn.OpenAsync();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // تحديث MASTER
                        string updateMaster = @"
                            UPDATE ORION.QOH_MASTER 
                            SET QOH_FLAG = 8
                            WHERE QOH_NO = :QohNo AND QOH_YEAR = :Year";

                        using (var cmd = new OracleCommand(updateMaster, conn))
                        {
                            cmd.Transaction = transaction;
                            cmd.Parameters.Add("QohNo", qohNo);
                            cmd.Parameters.Add("Year", year);
                            await cmd.ExecuteNonQueryAsync();
                        }

                        // تحديث ITEMS
                        string updateItems = @"
                            UPDATE ORION.QOH_ITEMS 
                            SET QOH_FLAG = 8
                            WHERE QOH_NO = :QohNo AND QOH_YEAR = :Year";

                        using (var cmd = new OracleCommand(updateItems, conn))
                        {
                            cmd.Transaction = transaction;
                            cmd.Parameters.Add("QohNo", qohNo);
                            cmd.Parameters.Add("Year", year);
                            await cmd.ExecuteNonQueryAsync();
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }


        // POST: SaveQOHItems - حفظ الكميات (محدّث ليطابق منطق VB.NET)
        [HttpPost]
        public async Task<IActionResult> SaveQOHItems([FromBody] List<QOHItemUpdateModel> items)
        {
            try
            {
                if (items == null || !items.Any())
                    return Json(new { success = false, message = "لا توجد بيانات للحفظ" });

                // ✅ جلب المستخدم الحالي
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null)
                    return Json(new { success = false, message = "خطأ في تحديد المستخدم" });

                string username = currentUser.UserName;
                string branchId = currentUser.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);
                //string marketIp = GetMarketIpAddress("4");
                //string branchId ="4";


                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }

                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // ✅ تحديث QOH_ITEMS مع جميع الحقول المطلوبة
                            foreach (var item in items)
                            {
                                string updateSql = @"
                                    UPDATE ORION.QOH_ITEMS 
                                    SET QOH_ITEM_QTY = :Qty,
                                        QOH_FLAG = 7,
                                        QOH_IS_OFFER = :IsOffer,
                                        QOH_MODIFY_USER = :ModifyUser,
                                        QOH_MODIFY_DATE = SYSDATE
                                    WHERE QOH_NO = :QohNo 
                                      AND QOH_YEAR = :Year 
                                      AND QOH_ITEM_NO = :ItemNo";

                                using (var cmd = new OracleCommand(updateSql, conn))
                                {
                                    cmd.Transaction = transaction;
                                    cmd.Parameters.Add("Qty", item.Quantity ?? 0);
                                    cmd.Parameters.Add("IsOffer", item.IsOffer ?? 0);
                                    cmd.Parameters.Add("ModifyUser", username);
                                    cmd.Parameters.Add("QohNo", item.QohNo);
                                    cmd.Parameters.Add("Year", item.Year);
                                    cmd.Parameters.Add("ItemNo", item.ItemNo);
                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }

                            // ✅ تحديث QOH_MASTER مع المستخدم والتاريخ
                            string updateMasterSql = @"
                                UPDATE ORION.QOH_MASTER 
                                SET QOH_FLAG = 7,
                                    QOH_MODIFY_USER = :ModifyUser,
                                    QOH_MODIFY_DATE = SYSDATE
                                WHERE QOH_NO = :QohNo AND QOH_YEAR = :Year";

                            using (var cmd = new OracleCommand(updateMasterSql, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add("ModifyUser", username);
                                cmd.Parameters.Add("QohNo", items[0].QohNo);
                                cmd.Parameters.Add("Year", items[0].Year);
                                await cmd.ExecuteNonQueryAsync();
                            }

                            transaction.Commit();
                            return Json(new { success = true, message = "تم الحفظ بنجاح" });
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }

        #endregion

        // ====================================================================================
        // START: QOH Refunds Logic (Ported from IN_FrmPOS_QOH_Refunds.vb)
        // ====================================================================================

        [HttpGet]
        public async Task<IActionResult> QOHRefunds(int? year, string searchQohNos)
        {
            var model = new QOHRefundViewModel();
            model.Year = year ?? DateTime.Now.Year;
            model.SearchQohNos = searchQohNos;

            try
            {
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null) return RedirectToAction("Login", "Account");

                // Legacy logic for BranchNo mapping
                string legacyBranchNo = GetLegacyBranchCode(currentUser.BRANCHID);
                // Or use: string legacyBranchNo = GetLegacyBranchCode("3"); // For testing if needed as per VB code comments? 
                // VB Code used AshDll.GetRealBranchNo() which likely does this mapping or returns the real branch ID. 
                // The switch case in VB Load event suggests specific mappings for certain branches.

                // Using the mapping logic found in VB comments/code:
                /*
                    Case "3" -> "202"
                    Case "2" -> "216"
                    ...
                */

                string sql = @"
                    SELECT QOH_NO, QOH_YEAR, QOH_ITEM_NO, SHORT_NAME, TOTAL,
                           (CASE WHEN TOTAL > 0 THEN 'مرتجع' WHEN TOTAL < 0 THEN 'علاوة' END) AS STATUS
                    FROM COMMDIV.QOH_MARKETS_REFUND 
                    WHERE QOH_MARKET_NO = :branchNo 
                      AND QOH_YEAR = :year
                ";

                if (!string.IsNullOrWhiteSpace(searchQohNos))
                {
                    // Sanitize input to prevent SQL Injection since we might need IN clause with dynamic values
                    // However, using parameters for IN clause is tricky in Oracle without binding arrays.
                    // For simplicity and safety, let's validate it's comma separated numbers.
                    var qohList = searchQohNos.Split(',')
                        .Select(s => s.Trim())
                        .Where(s => long.TryParse(s, out _)) // Ensure only numbers
                        .ToList();

                    if (qohList.Any())
                    {
                        // If list is valid, we can append it. 
                        // Note: Oracle limits number of expressions in a list to 1000.
                        sql += $" AND QOH_NO IN ({string.Join(",", qohList)})";
                    }
                }

                sql += " ORDER BY QOH_NO";

                using (var conn = new OracleConnection(_connCommdiv))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("branchNo", OracleDbType.Varchar2).Value = legacyBranchNo;
                        cmd.Parameters.Add("year", OracleDbType.Int32).Value = model.Year;

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var item = new QOHRefundItem
                                {
                                    QohNo = reader.IsDBNull(0) ? 0 : Convert.ToDecimal(reader[0]),
                                    Year = reader.IsDBNull(1) ? 0 : Convert.ToInt32(reader[1]),
                                    ItemNo = reader.IsDBNull(2) ? "" : reader[2].ToString(),
                                    ShortName = reader.IsDBNull(3) ? "" : reader[3].ToString(),
                                    Total = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader[4]),
                                    Status = reader.IsDBNull(5) ? "" : reader[5].ToString()
                                };
                                model.Items.Add(item);
                            }
                        }
                    }
                }

                // Calculate Totals like in ReCalc()
                // VB Logic:
                // If Total < 0 Then Bonus += Total
                // Else Sum1 += Total
                // Note: The VB code had checks for IsDBNull but we handled that in reading.

                model.TotalBonuses = model.Items.Where(i => i.Total < 0).Sum(i => i.Total);
                model.TotalRefunds = model.Items.Where(i => i.Total >= 0).Sum(i => i.Total);

            }
            catch (Exception ex)
            {
                TempData["Message"] = $"❌ خطأ: {ex.Message}";
            }

            return View(model);
        }

        // 📌 صفحة عرض بيانات المادة من التجارة
        public IActionResult ItemTradeData()
        {
            return View();
        }

        // 📌 دالة جلب بيانات المادة من جدول التجارة (MARKETSPOS.VOCHERPRICE)
        // مطابقة لـ GetFromTrade في IN_FrmItems.vb
        [HttpGet]
        public async Task<IActionResult> GetItemTradeData(string barcode)
        {
            try
            {
                // التحقق من إدخال الباركود
                if (string.IsNullOrWhiteSpace(barcode))
                {
                    return Json(new { success = false, message = "الرجاء إدخال الباركود" });
                }

                // جلب المستخدم الحالي
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null)
                    return Json(new { success = false, message = "المستخدم غير مسجل الدخول" });

                string branchId = currentUser.BRANCHID;

                // الاستعلام من MARKETSPOS.VOCHERPRICE وإعادة تسمية الأعمدة لتطابق الواجهة
                string sql = @"
                    SELECT 
                        RF1_STNO AS ITM_CODE,
                        SYS_DESC AS ITM_NAME,
                        SYS_DESCE AS ITM_NAME_EN,
                        ITEM_PRICE1 AS ITM_PRICE,
                        DESC_SUPPLIER AS ITM_NOTES,
                        SYS_ABBREV AS ITM_UNIT,
                        0 AS ITM_QTYONHAND,
                        '' AS IS_DESCR,
                        '' AS IB_ITEMSTOP,
                        ITEM_BAR AS BARCODE
                    FROM MARKETSPOS.VOCHERPRICE 
                    WHERE ITEM_BAR LIKE '%' || :barcode || '%'
                       OR TO_CHAR(RF1_STNO) LIKE '%' || :barcode || '%'";

                DataTable dt = new DataTable();

                using (var conn = new OracleConnection(_connCommdiv))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("barcode", OracleDbType.Varchar2).Value = barcode;
                        using (var adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }

                // إرجاع البيانات بصيغة JSON
                if (dt.Rows.Count > 0)
                {
                    var itemData = new List<Dictionary<string, object>>();

                    foreach (DataRow row in dt.Rows)
                    {
                        var dict = new Dictionary<string, object>();
                        foreach (DataColumn col in dt.Columns)
                        {
                            dict[col.ColumnName] = row[col];
                        }
                        itemData.Add(dict);
                    }

                    return Json(new { success = true, data = itemData });
                }
                else
                {
                    return Json(new { success = false, message = "لم يتم العثور على بيانات للباركود المدخل" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ: {ex.Message}" });
            }
        }

        // 📌 دالة جلب جميع بيانات المواد من جدول التجارة (للعرض التلقائي عند فتح الصفحة)
        [HttpGet]
        public async Task<IActionResult> GetAllItemTradeData(int limit = 100)
        {
            try
            {
                // جلب المستخدم الحالي
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null)
                    return Json(new { success = false, message = "المستخدم غير مسجل الدخول" });

                string branchId = currentUser.BRANCHID;

                // جلب IP السوق وبناء الاتصال الديناميكي
                string marketIp = GetMarketIpAddress(branchId);
                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }
                else
                {
                    return Json(new { success = false, message = $"لم يتم العثور على IP للفرع {branchId}" });
                }

                // الاستعلام من MARKETSPOS.VOCHERPRICE (جلب أحدث البيانات)
                string sql = $@"SELECT * FROM (
                               SELECT * FROM MARKETSPOS.VOCHERPRICE 
                               ORDER BY ROWNUM DESC
                           ) WHERE ROWNUM <= :limit";

                DataTable dt = new DataTable();

                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("limit", OracleDbType.Int32).Value = limit;
                        using (var adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }

                // إرجاع البيانات بصيغة JSON
                if (dt.Rows.Count > 0)
                {
                    var itemData = new List<Dictionary<string, object>>();

                    foreach (DataRow row in dt.Rows)
                    {
                        var dict = new Dictionary<string, object>();
                        foreach (DataColumn col in dt.Columns)
                        {
                            dict[col.ColumnName] = row[col];
                        }
                        itemData.Add(dict);
                    }

                    return Json(new { success = true, data = itemData });
                }
                else
                {
                    return Json(new { success = false, message = "لا توجد بيانات في الجدول" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ: {ex.Message}" });
            }
        }

        // 📌 مساعد: تحويل رمز الفرع
        private string GetActualBranchNo(string branchNo)
        {
            return branchNo switch
            {
                "216" => "2",
                "202" => "3",
                "100" => "4",
                "225" => "7",
                "132" => "8",
                _ => branchNo
            };
        }

        // 📌 دالة جلب قائمة المواد - Server-Side DataTables (pagination من الخادم)
        [HttpGet]
        public async Task<IActionResult> GetItemsListServerSide(
            int draw = 1,
            int start = 0,
            int length = 25,
            string searchValue = "",
            string orderColumn = "ITM_CODE",
            string orderDir = "asc")
        {
            try
            {
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null)
                    return Json(new { draw, recordsTotal = 0, recordsFiltered = 0, data = new object[0], error = "المستخدم غير مسجل الدخول" });

                string branchId = currentUser.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);
                if (!string.IsNullOrEmpty(marketIp))
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                else
                    return Json(new { draw, recordsTotal = 0, recordsFiltered = 0, data = new object[0], error = $"لم يتم العثور على IP للفرع {branchId}" });

                // تحويل رقم الفرع
                string branchNo = branchId;
                branchNo = GetActualBranchNo(branchNo);

                // تنظيف قيمة البحث لمنع SQL Injection
                string safeSearch = searchValue?.Replace("'", "''") ?? "";

                // شرط البحث
                string searchCondition = string.IsNullOrWhiteSpace(safeSearch)
                    ? "1=1"
                    : $"(UPPER(I.ITM_CODE) LIKE UPPER('%{safeSearch}%') OR UPPER(I.ITM_NAME) LIKE UPPER('%{safeSearch}%') OR UPPER(I.ITM_NAME_EN) LIKE UPPER('%{safeSearch}%'))";

                // الأعمدة المسموح بالترتيب عليها (لمنع SQL Injection)
                var allowedColumns = new HashSet<string> { "ITM_CODE", "ITM_NAME", "ITM_PRICE", "ITM_QTYONHAND", "IS_DESCR" };
                if (!allowedColumns.Contains(orderColumn)) orderColumn = "ITM_CODE";
                if (orderDir != "asc" && orderDir != "desc") orderDir = "asc";

                // استعلام العدد الكلي
                string countSql = $@"
SELECT COUNT(*) 
FROM IN_ITEMS I
LEFT JOIN IN_BRANCH_ITEMS B ON B.IB_ITEM = I.ITM_CODE AND B.IB_BRANCHNO = {branchNo}
WHERE LENGTH(I.ITM_CODE) > 5";

                // استعلام العدد بعد الفلتر
                string countFilteredSql = $@"
SELECT COUNT(*) 
FROM IN_ITEMS I
LEFT JOIN IN_BRANCH_ITEMS B ON B.IB_ITEM = I.ITM_CODE AND B.IB_BRANCHNO = {branchNo}
LEFT JOIN IN_ITEMS_STATUS S ON S.IS_CODE = B.IB_ITEMSTOP
WHERE LENGTH(I.ITM_CODE) > 5 AND {searchCondition}";

                // استعلام البيانات مع pagination
                string dataSql = $@"
SELECT * FROM (
    SELECT ROWNUM AS RN, T.* FROM (
        SELECT 
            I.ITM_CODE,
            I.ITM_NAME,
            I.ITM_NAME_EN,
            I.ITM_UNIT,
            I.ITM_NOTES,
            I.ITM_STOP,
            B.IB_ITEM_PRICE AS ITM_PRICE,
            B.IB_ITEMSTOP,
            S.IS_DESCR,
            NVL(B.IB_ITEMQTY, 0) AS ITM_QTYONHAND
        FROM IN_ITEMS I
        LEFT JOIN IN_BRANCH_ITEMS B ON B.IB_ITEM = I.ITM_CODE AND B.IB_BRANCHNO = {branchNo}
        LEFT JOIN IN_ITEMS_STATUS S ON S.IS_CODE = B.IB_ITEMSTOP
        WHERE LENGTH(I.ITM_CODE) > 5 AND {searchCondition}
        ORDER BY {orderColumn} {orderDir}
    ) T
    WHERE ROWNUM <= {start + length}
)
WHERE RN > {start}";

                int totalRecords = 0;
                int filteredRecords = 0;
                var itemData = new List<Dictionary<string, object>>();

                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();

                    // جلب العدد الكلي
                    using (var cmd = new OracleCommand(countSql, conn))
                    {
                        var result = await cmd.ExecuteScalarAsync();
                        totalRecords = Convert.ToInt32(result);
                    }

                    // جلب العدد بعد الفلتر
                    using (var cmd = new OracleCommand(countFilteredSql, conn))
                    {
                        var result = await cmd.ExecuteScalarAsync();
                        filteredRecords = Convert.ToInt32(result);
                    }

                    // جلب البيانات
                    using (var cmd = new OracleCommand(dataSql, conn))
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var dict = new Dictionary<string, object>();

                            // تعبئة البيانات في القاموس للحفاظ على حالة الأحرف (Uppercase)
                            // كما هو متوقع في الواجهة الأمامية
                            dict["ITM_CODE"] = reader["ITM_CODE"]?.ToString() ?? "";
                            dict["ITM_NAME"] = reader["ITM_NAME"]?.ToString() ?? "";
                            dict["ITM_NAME_EN"] = reader["ITM_NAME_EN"]?.ToString() ?? "";
                            dict["ITM_UNIT"] = reader["ITM_UNIT"]?.ToString() ?? "";
                            dict["ITM_NOTES"] = reader["ITM_NOTES"]?.ToString() ?? "";

                            decimal price = reader.IsDBNull(reader.GetOrdinal("ITM_PRICE")) ? 0 : Convert.ToDecimal(reader["ITM_PRICE"]);
                            dict["ITM_PRICE"] = price;

                            dict["IB_ITEMSTOP"] = reader["IB_ITEMSTOP"]?.ToString() ?? "";
                            dict["IS_DESCR"] = reader["IS_DESCR"]?.ToString() ?? "";

                            decimal qty = reader.IsDBNull(reader.GetOrdinal("ITM_QTYONHAND")) ? 0 : Convert.ToDecimal(reader["ITM_QTYONHAND"]);
                            dict["ITM_QTYONHAND"] = qty;

                            dict["TotalPrice"] = qty * price;

                            itemData.Add(dict);
                        }
                    }
                }

                return Json(new
                {
                    draw,
                    recordsTotal = totalRecords,
                    recordsFiltered = filteredRecords,
                    data = itemData
                });
            }
            catch (Exception ex)
            {
                return Json(new { draw, recordsTotal = 0, recordsFiltered = 0, data = new object[0], error = ex.Message });
            }
        }

        // 📌 دالة جلب قائمة المواد (مطابقة لـ RefList في IN_FrmItems.vb)
        [HttpGet]
        public async Task<IActionResult> GetItemsList(string filter = "1=1", bool qtyFilter = false, int limit = 10000)
        {
            try
            {
                // جلب المستخدم الحالي
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null)
                    return Json(new { success = false, message = "المستخدم غير مسجل الدخول" });

                string branchId = currentUser.BRANCHID;

                // جلب IP السوق وبناء الاتصال الديناميكي
                string marketIp = GetMarketIpAddress(branchId);
                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }
                else
                {
                    return Json(new { success = false, message = $"لم يتم العثور على IP للفرع {branchId}" });
                }

                // بناء الاستعلام
                string sql = BuildItemsListQuery(branchId, filter, qtyFilter, limit);

                DataTable dt = new DataTable();

                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        using (var adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }

                // إضافة العمود المحسوب للسعر الإجمالي
                if (dt.Rows.Count > 0)
                {
                    dt.Columns.Add("TotalPrice", typeof(decimal), "ITM_QTYONHAND * ITM_PRICE");
                }

                // إرجاع البيانات بصيغة JSON
                if (dt.Rows.Count > 0)
                {
                    var itemData = new List<Dictionary<string, object>>();

                    foreach (DataRow row in dt.Rows)
                    {
                        var dict = new Dictionary<string, object>();
                        foreach (DataColumn col in dt.Columns)
                        {
                            dict[col.ColumnName] = row[col];
                        }
                        itemData.Add(dict);
                    }

                    return Json(new { success = true, data = itemData, count = dt.Rows.Count });
                }
                else
                {
                    return Json(new { success = false, message = "لا توجد مواد لعرضها" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ: {ex.Message}" });
            }
        }

        // 📌 دالة بناء استعلام قائمة المواد
        private string BuildItemsListQuery(string branchNo, string filter, bool qtyFilter, int limit)
        {
            // تحويل رقم الفرع حسب طلب المستخدم (عكس التحويل السابق)
            // لأن الجداول تحتاج الرقم القديم (مثلاً 4 بدلاً من 100)
            branchNo = GetActualBranchNo(branchNo);

            // ✅ تحسين الأداء: استخدام JOIN مباشر بدلاً من استدعاء GetBranchQTY لكل صف
            // هذا يحسن الأداء بشكل كبير خاصة مع البيانات الكبيرة
            string sql = $@"
SELECT * FROM (
    SELECT 
        I.ITM_TYPE,
        I.ITM_CODE,
        I.ITM_NAME,
        I.ITM_NAME_EN,
        I.ITM_NAME_SHORT,
        I.ITM_UNIT,
        I.ITM_CLASS,
        I.ITM_STOP,
        I.ITM_QTY,
        I.ITM_QTYDAMAGE,
        B.IB_ITEM_PRICE AS ITM_PRICE,
        I.ITM_COST,
        I.ITM_TAX,
        I.ITM_COUNTRY,
        I.ITM_DISCOUNT,
        I.ITM_NOTES,
        I.CREATED_DATE,
        I.MODIFIED_DATE,
        B.IB_ITEMSTOP,
        S.IS_DESCR,
        NVL(B.IB_ITEMQTY, 0) AS ITM_QTYONHAND
    FROM IN_ITEMS I
    LEFT JOIN IN_BRANCH_ITEMS B
           ON B.IB_ITEM = I.ITM_CODE
          AND B.IB_BRANCHNO = {branchNo}
    LEFT JOIN IN_ITEMS_STATUS S
           ON S.IS_CODE = B.IB_ITEMSTOP
    WHERE LENGTH(I.ITM_CODE) > 5
      AND {filter}
    ORDER BY I.ITM_CODE
)
WHERE ROWNUM <= {limit}";

            return sql;
        }

        // 📌 دالة بناء جملة WHERE
        private string BuildWhereClause(string branchNo, string filter, bool qtyFilter)
        {
            // تحويل رقم الفرع حسب طلب المستخدم
            branchNo = GetActualBranchNo(branchNo);

            string where = " WHERE ";

            if (qtyFilter)
            {
                // عرض المواد التي لها كمية فقط
                if (!string.IsNullOrEmpty(filter) && filter != "1=1")
                {
                    where += $"GetBranchQTY(IN_BRANCH_ITEMS.IB_BRANCHNO, IN_ITEMS.ITM_CODE) <> 0 AND IN_BRANCH_ITEMS.IB_BRANCHNO = {branchNo} AND LENGTH(ITM_CODE) > 5 AND {filter}";
                }
                else
                {
                    where += $"GetBranchQTY(IN_BRANCH_ITEMS.IB_BRANCHNO, IN_ITEMS.ITM_CODE) <> 0 AND IN_BRANCH_ITEMS.IB_BRANCHNO = {branchNo} AND LENGTH(ITM_CODE) > 5";
                }
            }
            else
            {
                // عرض جميع المواد
                where += $"IN_BRANCH_ITEMS.IB_BRANCHNO = {branchNo} AND LENGTH(ITM_CODE) > 5 AND {filter}";
            }

            return where;
        }

        // 📌 دالة جلب تفاصيل المادة (Btn_BranchPrice_Click)
        [HttpGet]
        public async Task<IActionResult> GetItemDetails(string itemCode)
        {
            try
            {
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                string branchId = currentUser.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);
                _dynamicConnOrion = BuildDynamicConnectionString(marketIp);

                // تحويل رقم الفرع (عكس التحويل) ليناسب قاعدة البيانات
                branchId = GetActualBranchNo(branchId);

                string sql = @"
    SELECT 
        I.ITM_CODE AS IB_ITEM, 
        I.ITM_NAME,
        I.ITM_NAME_EN,
        I.ITM_NAME_SHORT,
        I.ITM_CARTON,
        I.ITM_TAX,
        I.ITM_COST,
        U.UNI_DESCR,
        C.COU_DESCR,
        B.IB_BranchNO, 
        SB.Bra_Descr,
        B.IB_ITEMSTOP, 
        S.IS_Descr,
        B.IB_ITEMQTY, 
        B.IB_ITEM_PRICE, 
        B.IB_ITEM_QTYDamage, 
        B.IB_ITEM_MAXQTYSALE,
        GetBranchQTY(:branchNum, I.ITM_CODE) AS IB_ITEMQTYONHAND,
        (SELECT MIN(UPC.IB_UPC) FROM IN_ITEMS_UPC UPC WHERE UPC.IB_ITEM = I.ITM_CODE AND ROWNUM = 1) AS BARCODE
    FROM IN_ITEMS I
    JOIN IN_BRANCH_ITEMS B ON I.ITM_CODE = B.IB_ITEM
    JOIN SYS_BRANCH SB ON B.IB_BranchNO = SB.Bra_Number
    LEFT JOIN IN_ITEMS_STATUS S ON B.IB_ITEMSTOP = S.IS_Code
    LEFT JOIN IN_UNITS U ON I.ITM_UNIT = U.UNI_CODE
    LEFT JOIN IN_COUNTRY C ON I.ITM_COUNTRY = C.COU_CODE
    WHERE I.ITM_CODE = :itCode 
      AND B.IB_BranchNO = :branchNum 
      AND SB.Bra_LEVEL = 1";

                if (string.IsNullOrEmpty(_dynamicConnOrion))
                {
                    return Json(new { success = false, message = "لم يتم تهيئة الاتصال بقاعدة البيانات." });
                }

                DataTable dt = new DataTable();
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("branchNum", branchId));
                        cmd.Parameters.Add(new OracleParameter("itCode", itemCode));

                        using (var adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }

                if (dt.Rows.Count > 0)
                {
                    // تحويل DataRow إلى Dictionary
                    var row = dt.Rows[0];
                    var dict = new Dictionary<string, object>();
                    foreach (DataColumn col in dt.Columns)
                    {
                        dict[col.ColumnName] = row[col];
                    }
                    return Json(new { success = true, data = dict });
                }
                else
                {
                    return Json(new { success = false, message = "لم يتم العثور على تفاصيل لهذه المادة في هذا الفرع." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ: {ex.Message}" });
            }
        }

        // 📌 دالة جلب تاريخ حركات المادة (حياة المادة) - مطابقة لـ TransQuery في IN_FrmItems.vb
        [HttpGet]

        public async Task<IActionResult> GetItemLifecycle(string itemCode, string vchType = null, int? year = null)
        {
            try
            {


                // التحقق من إدخال رمز المادة
                if (string.IsNullOrWhiteSpace(itemCode))
                {
                    return Json(new { success = false, message = "الرجاء تحديد المادة" });
                }


                // جلب المستخدم الحالي
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null)
                    return Json(new { success = false, message = "المستخدم غير مسجل الدخول" });

                string branchId = currentUser.BRANCHID;

                // جلب IP السوق وبناء الاتصال الديناميكي
                string marketIp = GetMarketIpAddress(branchId);
                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }
                else
                {
                    return Json(new { success = false, message = $"لم يتم العثور على IP للفرع {branchId}" });
                }

                // تحديد السنة الحالية إذا لم يتم تمريرها
                int currentYear = year ?? DateTime.Now.Year;

                // تحويل رقم الفرع (عكس التحويل) ليناسب قاعدة البيانات
                string actualBranchNo = branchId;
                actualBranchNo = GetActualBranchNo(branchId);

                // الاستعلام الرئيسي - مطابق تماماً للكود في VB.NET
                string sql = @"
                    SELECT 
                        H.VCHT_TYPE,
                        H.VCHT_SERIAL,
                        H.VCHT_STATUS,
                        H.VCHT_CURRENTDATE,
                        H.VCHT_NOTES,
                        H.VCHT_BY,
                        S.SVS_DESCR,
                        D.VDTT_ITMCODE,
                        I.ITM_NAME,
                        D.VDTT_QTY,
                        D.VDTT_PRICE,
                        D.VDTT_Old_PRICE,
                        D.VDTT_PRICE_difference,
                        D.VDTT_TotalRow,
                        H.VCHT_TELEGRAM,
                        V.VCH_DESCR,
                        H.VCHT_INVOICE_DATE,
                        H.VCHT_Branch_INVOICE_NO,
                        D.VDTT_Current_UPC,
                        D.VDTT_New_UPC
                    FROM IN_VCHHDR_TRANS H
                    INNER JOIN SYS_VCHSTATUS S ON H.VCHT_STATUS = S.SVS_NUMBER
                    INNER JOIN IN_VCHDTL_TRANS D ON 
                        H.VCHT_TYPE = D.VDTT_TYPE AND
                        H.VCHT_YEAR = D.VDTT_YEAR AND
                        H.VCHT_SERIAL = D.VDTT_NUMBER AND
                        H.VCHT_BRANCHNO = D.VDTT_BRANCHNO
                    INNER JOIN IN_ITEMS I ON D.VDTT_ITMCODE = I.ITM_CODE
                    INNER JOIN IN_VCHTYPE V ON H.VCHT_TYPE = V.VCH_CODE
                    WHERE D.VDTT_ITMCODE = :itemCode 
                      AND H.VCHT_YEAR = :year";

                // إضافة فلتر نوع الفاتورة إذا تم تحديده
                if (!string.IsNullOrEmpty(vchType))
                {
                    sql += " AND H.VCHT_TYPE = :vchType";
                }

                sql += " ORDER BY H.VCHT_CURRENTDATE";

                DataTable dt = new DataTable();

                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("itemCode", OracleDbType.Varchar2).Value = itemCode;
                        cmd.Parameters.Add("year", OracleDbType.Int32).Value = currentYear;

                        if (!string.IsNullOrEmpty(vchType))
                        {
                            cmd.Parameters.Add("vchType", OracleDbType.Varchar2).Value = vchType;
                        }

                        using (var adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }

                // حساب معلومات إضافية (تم نقل حساب أول استلام إلى دالة GetItemAdditionalLifecycleInfo)
                string firstReceivedDate = "";

                // إرجاع البيانات بصيغة JSON
                if (dt.Rows.Count > 0)
                {
                    var lifecycleData = new List<Dictionary<string, object>>();

                    foreach (DataRow row in dt.Rows)
                    {
                        var dict = new Dictionary<string, object>();
                        foreach (DataColumn col in dt.Columns)
                        {
                            dict[col.ColumnName] = row[col];
                        }
                        lifecycleData.Add(dict);
                    }

                    return Json(new
                    {
                        success = true,
                        data = lifecycleData,
                        count = dt.Rows.Count,
                        firstReceivedDate = firstReceivedDate,
                        lastSaleDate = "",
                        totalSales = 0
                    });
                }
                else
                {
                    return Json(new
                    {
                        success = false,
                        message = "لا توجد حركات لهذه المادة",
                        firstReceivedDate = firstReceivedDate,
                        lastSaleDate = "",
                        totalSales = 0
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ: {ex.Message}" });
            }
        }

        // 📌 دالة جلب معلومات إضافية عن المادة (تاريخ آخر بيع وكمية المبيعات) بشكل منفصل لتفادي الـ Timeout
        [HttpGet]
        public async Task<IActionResult> GetItemAdditionalLifecycleInfo(string itemCode)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(itemCode))
                {
                    return Json(new { success = false, message = "الرجاء تحديد المادة" });
                }

                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null)
                    return Json(new { success = false, message = "المستخدم غير مسجل الدخول" });

                string branchId = currentUser.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);
                if (string.IsNullOrEmpty(marketIp))
                {
                    return Json(new { success = false, message = $"لم يتم العثور على IP للفرع {branchId}" });
                }

                string dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                string actualBranchNo = GetActualBranchNo(branchId);

                string firstReceivedDate = "";
                string lastSaleDate = "";
                double totalSales = 0;
                bool firstReceivedSuccess = false;
                bool lastSaleSuccess = false;
                bool salesSuccess = false;

                // 1. جلب آخر تاريخ بيع من POS مع مهلة زمنية قصيرة (8 ثواني) لتفادي تعليق الصفحة
                string lastSaleSql = @"
                    SELECT MAX(R.CurDateTime) 
                    FROM IN_POSRECEIPT R
                    INNER JOIN IN_POSRECEIPTDTL D ON 
                        R.CURYear = D.CURYear AND
                        R.BranchNo = D.BranchNo AND
                        R.POSNO = D.POSNO AND
                        R.RECEIPTno = D.RECEIPTno
                    WHERE R.POS_Status IN (1,2) 
                      AND R.receiptType = 1 
                      AND D.itemno = :itemCode";

                try
                {
                    using (var conn = new OracleConnection(dynamicConnOrion))
                    {
                        await conn.OpenAsync();
                        using (var cmd = new OracleCommand(lastSaleSql, conn))
                        {
                            cmd.CommandTimeout = 8; // مهلة قصيرة
                            cmd.Parameters.Add("itemCode", OracleDbType.Varchar2).Value = itemCode;
                            var result = await cmd.ExecuteScalarAsync();
                            if (result != null && result != DBNull.Value)
                            {
                                lastSaleDate = Convert.ToDateTime(result).ToString("dd/MM/yyyy");
                            }
                            lastSaleSuccess = true; // تمت العملية بنجاح (حتى لو لم تكن هناك بيانات)
                        }
                    }
                }
                catch (Exception ex)
                {
                    // فشل أو timeout
                    Console.WriteLine($"Error or Timeout in lastSaleSql: {ex.Message}");
                }

                // 2. جلب كمية المبيعات والمرتجعات
                string salesSql = @"
                    SELECT 
                        NVL(IB_ITEM_SALESQTY, 0) AS SalesQty,
                        NVL(IB_ITEM_RETURNQTY, 0) AS ReturnQty
                    FROM IN_BRANCH_ITEMS 
                    WHERE IB_ITEM = :itemCode 
                      AND IB_BRANCHNO = :branchNo";

                try
                {
                    using (var conn = new OracleConnection(dynamicConnOrion))
                    {
                        await conn.OpenAsync();
                        using (var cmd = new OracleCommand(salesSql, conn))
                        {
                            cmd.CommandTimeout = 5;
                            cmd.Parameters.Add("itemCode", OracleDbType.Varchar2).Value = itemCode;
                            cmd.Parameters.Add("branchNo", OracleDbType.Varchar2).Value = actualBranchNo;

                            using (var reader = await cmd.ExecuteReaderAsync())
                            {
                                if (await reader.ReadAsync())
                                {
                                    double salesQty = reader.IsDBNull(0) ? 0 : Convert.ToDouble(reader[0]);
                                    double returnQty = reader.IsDBNull(1) ? 0 : Convert.ToDouble(reader[1]);
                                    totalSales = salesQty - returnQty;
                                    salesSuccess = true;
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error or Timeout in salesSql: {ex.Message}");
                }

                // 3. جلب تاريخ أول استلام من قاعدة بيانات الفرع
                string firstReceivedSql = @"
                    SELECT MIN(H.VCHT_CURRENTDATE)
                    FROM IN_VCHHDR_TRANS H
                    INNER JOIN IN_VCHDTL_TRANS D ON 
                        H.VCHT_TYPE = D.VDTT_TYPE AND
                        H.VCHT_YEAR = D.VDTT_YEAR AND
                        H.VCHT_SERIAL = D.VDTT_NUMBER AND
                        H.VCHT_BRANCHNO = D.VDTT_BRANCHNO
                    WHERE H.VCHT_TYPE = '008'
                      AND H.VCHT_STATUS IN ('1', '2')
                      AND D.VDTT_ITMCODE = :itemCode";

                try
                {
                    using (var conn = new OracleConnection(dynamicConnOrion))
                    {
                        await conn.OpenAsync();
                        using (var cmd = new OracleCommand(firstReceivedSql, conn))
                        {
                            cmd.CommandTimeout = 8;
                            cmd.Parameters.Add("itemCode", OracleDbType.Varchar2).Value = itemCode;
                            var result = await cmd.ExecuteScalarAsync();
                            if (result != null && result != DBNull.Value)
                            {
                                firstReceivedDate = Convert.ToDateTime(result).ToString("dd/MM/yyyy");
                            }
                            firstReceivedSuccess = true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error or Timeout in firstReceivedSql: {ex.Message}");
                }

                return Json(new
                {
                    success = true,
                    firstReceivedDate = firstReceivedSuccess && !string.IsNullOrEmpty(firstReceivedDate) ? firstReceivedDate : null,
                    lastSaleDate = lastSaleSuccess && !string.IsNullOrEmpty(lastSaleDate) ? lastSaleDate : null,
                    totalSales = salesSuccess ? (double?)totalSales : null,
                    firstReceivedSuccess = firstReceivedSuccess && !string.IsNullOrEmpty(firstReceivedDate),
                    lastSaleSuccess = lastSaleSuccess && !string.IsNullOrEmpty(lastSaleDate),
                    salesSuccess = salesSuccess
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ: {ex.Message}" });
            }
        }
        // 📌 دالة تحويل رقم الفرع حسب المنطق القديم في VB
        private string GetLegacyBranchCode(string branchId)
        {


            return branchId switch
            {
                "3" => "202", // سوق طارق
                "2" => "216", // سوق الكرامة
                "4" => "100", // سوق خالد
                "7" => "225", // مجمع راس العين
                "8" => "132", // سوق ياجوز
                _ => branchId

            };
        }

        // ============================================================
        // 📦 ConnToMarket - جلب مبيعات الأسواق الشهرية
        // ============================================================

        // GET: VoucherReceipt/ConnToMarket
        [Authorize(Roles = "admin,Marketsales")]
        public IActionResult ConnToMarket()
        {
            var model = new MCE_Electronic_Orders.Models.VoucherReceipt.ConnToMarketViewModel
            {
                MarketList = GetMarketsFromMcepos(),
                FromDate = DateTime.Now.AddDays(-1),
                ToDate = DateTime.Now.AddDays(-1)
            };
            return View(model);
        }

        private (DataTable SalesSummary, DataTable DisconnectedMarkets, int SuccessCount, int FailCount)
            GenerateSalesDataTables(DateTime fromDate, DateTime toDate, List<string> selectedMarkets)
        {
            // ─── تعريف الجداول ────────────────────────────────────────────
            var salesTable = new DataTable();
            salesTable.Columns.Add("MARKETID", typeof(string));
            salesTable.Columns.Add("MARKETDESC", typeof(string));
            salesTable.Columns.Add("CASHSALES", typeof(decimal));
            salesTable.Columns.Add("INCASHSALES", typeof(decimal));
            salesTable.Columns.Add("VISASALES", typeof(decimal));
            salesTable.Columns.Add("CPONSALES", typeof(decimal));
            salesTable.Columns.Add("RSALES", typeof(decimal));
            salesTable.Columns.Add("NETTALBAT", typeof(decimal));
            salesTable.Columns.Add("RECEIVABLE", typeof(decimal));
            salesTable.Columns.Add("SUMSALES", typeof(decimal));
            salesTable.Columns.Add("NETSUMSALES", typeof(decimal));
            salesTable.Columns.Add("INCASH", typeof(decimal));
            salesTable.Columns.Add("DIFFINCASH", typeof(decimal));

            var discoTable = new DataTable();
            discoTable.Columns.Add("MARKETID", typeof(string));
            discoTable.Columns.Add("MARKETDESC", typeof(string));
            discoTable.Columns.Add("MARKETIP", typeof(string));
            discoTable.Columns.Add("SYEAR", typeof(string));
            discoTable.Columns.Add("SMONTH", typeof(string));
            discoTable.Columns.Add("NOTES", typeof(string));

            string syear = fromDate.ToString("yyyy");
            string smonth = fromDate.ToString("MM");

            // ─── تحضير الأسواق المطلوبة فقط ──────────────────────────────
            var marketsToProcess = GetMarketsFromMcepos()
                .Where(m => selectedMarkets != null && selectedMarkets.Contains(m.MarketId))
                .ToList();

            // ─── ConcurrentBag لجمع النتائج بأمان من عدة Threads ─────────
            var salesResults = new ConcurrentBag<object[]>();
            var discoResults = new ConcurrentBag<object[]>();
            int successCount = 0;
            int failCount = 0;

            Parallel.ForEach(
       marketsToProcess,
       new ParallelOptions { MaxDegreeOfParallelism = 15 },
       market =>
       {
           // ✅ تحقق من الاتصال أولاً (Ping)
           if (!IsReachable(market.IpAddress))
           {
               discoResults.Add(new object[]
               {
                market.MarketId, market.MarketDesc,
                market.IpAddress, syear, smonth,
                "السوق غير متصل (Ping failed)"
               });

               Interlocked.Increment(ref failCount);
               return; // 🔥 مهم جدًا - تخطي السوق
           }

           string marketConn = BuildMcePosConnectionString(market.IpAddress);

           try
           {
               DataTable dbData = FetchMarketSales(
                   market.IpAddress,
                   market.SystemId.ToString(),
                   fromDate, toDate, marketConn);

               if (dbData != null && dbData.Rows.Count > 0)
               {
                   var row = dbData.Rows[0];

                   // helper داخلي
                   decimal GetVal(string col) =>
                       row[col] == DBNull.Value ? 0m : Convert.ToDecimal(row[col]);

                   salesResults.Add(new object[]
                   {
                        market.MarketId,   market.MarketDesc,
                        GetVal("CashSales"),   GetVal("InCashSales"),
                        GetVal("VisaSales"),   GetVal("CponSales"),
                        GetVal("RSales"),      GetVal("NetTalbat"),
                        GetVal("Receivable"),  GetVal("SUMSALES"),
                        GetVal("netSUMSALES"), GetVal("In_Cash"),
                        GetVal("diff_In_Cash")
                   });

                   Interlocked.Increment(ref successCount);
               }
               else
               {
                   discoResults.Add(new object[]
                   {
                        market.MarketId, market.MarketDesc,
                        market.IpAddress, syear, smonth,
                        "لا يوجد مبيعات لهذا السوق ضمن الفترة المحددة"
                   });
                   Interlocked.Increment(ref failCount);
               }
           }
           catch (Exception ex)
           {
               discoResults.Add(new object[]
               {
                    market.MarketId, market.MarketDesc,
                    market.IpAddress, syear, smonth,
                    $"خطأ: {ex.GetType().Name} - {ex.Message}"
               });
               Interlocked.Increment(ref failCount);
           }
       });

            // ─── نملأ الجداول بعد انتهاء جميع الـ Threads ────────────────
            foreach (var r in salesResults) salesTable.Rows.Add(r);
            foreach (var r in discoResults) discoTable.Rows.Add(r);

            // ─── ترتيب تصاعدي حسب رقم السوق MARKETID ─────────────────────────
            salesTable.DefaultView.Sort = "MARKETID ASC";
            salesTable = salesTable.DefaultView.ToTable();

            return (salesTable, discoTable, successCount, failCount);
        }
        // POST: VoucherReceipt/GetMonthlySales - جلب مبيعات الأسواق
        [HttpPost]
        [Authorize(Roles = "view_voucher_receipts,admin,Marketsales")]
        public IActionResult GetMonthlySales(DateTime fromDate, DateTime toDate, List<string> selectedMarkets)
        {
            var model = new MCE_Electronic_Orders.Models.VoucherReceipt.ConnToMarketViewModel
            {
                FromDate = fromDate,
                ToDate = toDate,
                MarketList = GetMarketsFromMcepos(),
                SelectedMarkets = selectedMarkets ?? new List<string>() // ✅ حفظ الأسواق المحددة
            };

            try
            {
                if (selectedMarkets == null || selectedMarkets.Count == 0)
                {
                    model.ResultMessage = "⚠️ الرجاء اختيار سوق واحد على الأقل";
                    model.IsSuccess = false;
                    model.SalesSummary = new DataTable();
                    model.DisconnectedMarkets = new DataTable();
                    return View("ConnToMarket", model);
                }

                var data = GenerateSalesDataTables(fromDate, toDate, selectedMarkets);

                model.SalesSummary = data.SalesSummary;
                model.DisconnectedMarkets = data.DisconnectedMarkets;
                model.IsSuccess = true;
                model.ResultMessage = $"✅ تمت العملية: {data.SuccessCount} سوق بنجاح، {data.FailCount} سوق غير متصل";
            }
            catch (Exception ex)
            {
                model.IsSuccess = false;
                model.ResultMessage = $"❌ خطأ: {ex.Message}";
            }

            return View("ConnToMarket", model);
        }

        // POST: VoucherReceipt/RetryDisconnected - إعادة الاتصال بالأسواق المنقطعة
        [HttpPost]
        [Authorize(Roles = "view_voucher_receipts,admin,Marketsales")]
        public IActionResult RetryDisconnected(DateTime fromDate, DateTime toDate, List<string> selectedMarkets)
        {
            // بما أننا توقفنا عن استخدام قاعدة البيانات لحفظ النتائج، يجب علينا جلب الكل للحفاظ على التقرير
            return GetMonthlySales(fromDate, toDate, selectedMarkets);
        }

        // ─── دوال مساعدة لـ ConnToMarket ─────────────────────────────

        private List<MCE_Electronic_Orders.Models.VoucherReceipt.MarketItem> GetMarketsFromMcepos()
        {
            var list = new List<MCE_Electronic_Orders.Models.VoucherReceipt.MarketItem>();
            try
            {
                using var conn = new OracleConnection(_connCommdiv);
                conn.Open();
                using var cmd = new OracleCommand("COMMDIV.GET_ACTIVE_MARKETS_IP ", conn);
                cmd.CommandType = System.Data.CommandType.StoredProcedure;

                // إضافة بارامتر الـ REF CURSOR للإخراج
                var cursorParam = cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor);
                cursorParam.Direction = System.Data.ParameterDirection.Output;

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new MCE_Electronic_Orders.Models.VoucherReceipt.MarketItem
                    {
                        MarketId = reader["MARKET_ID"].ToString(),
                        MarketDesc = reader["MARKET_NAME"].ToString(),
                        IpAddress = reader["IP_ADDRESS"].ToString().Trim(),
                        SystemId = 0 // أو احذفه إذا مش ضروري
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطأ في جلب الأسواق: {ex.Message}");
            }
            return list;
        }


        private DataTable FetchMarketSales(string ip, string systemType,
            DateTime d1, DateTime d2, string marketConn)
        {
            var dt = new DataTable();
            dt.Columns.Add("CashSales", typeof(decimal));
            dt.Columns.Add("InCashSales", typeof(decimal));
            dt.Columns.Add("VisaSales", typeof(decimal));
            dt.Columns.Add("CponSales", typeof(decimal));
            dt.Columns.Add("RSales", typeof(decimal));
            dt.Columns.Add("NetTalbat", typeof(decimal));
            dt.Columns.Add("Receivable", typeof(decimal));
            dt.Columns.Add("SUMSALES", typeof(decimal));
            dt.Columns.Add("netSUMSALES", typeof(decimal));
            dt.Columns.Add("In_Cash", typeof(decimal));
            dt.Columns.Add("diff_In_Cash", typeof(decimal));

            // ✅ Open() العادية — الـ "Connection Timeout=5" في الـ string يحكم الانتظار
            using var conn = new OracleConnection(marketConn);
            conn.Open();

            using var cmd = new OracleCommand("ORION.PROC_GET_SALES_bra", conn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.BindByName = true;
            cmd.CommandTimeout = 10;

            cmd.Parameters.Add("P_fromdate", OracleDbType.Date).Value = d1.Date;
            cmd.Parameters.Add("P_todate", OracleDbType.Date).Value = d2.Date;
            cmd.Parameters.Add("P_CashSales", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("P_InCashSales", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("P_VisaSales", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("P_CponSales", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("P_RSales", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("P_NetTalbat", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("P_Receivable", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("P_SUMSALES", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("P_netSUMSALES", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("P_In_Cash", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("P_diff_In_Cash", OracleDbType.Decimal).Direction = ParameterDirection.Output;

            cmd.ExecuteNonQuery();

            decimal GetDecimalValue(string paramName)
            {
                try
                {
                    var val = cmd.Parameters[paramName].Value;
                    if (val == null || val == DBNull.Value) return 0m;
                    if (val is Oracle.ManagedDataAccess.Types.OracleDecimal od)
                        return od.IsNull ? 0m : od.Value;
                    return Convert.ToDecimal(val);
                }
                catch { return 0m; }
            }

            DataRow row = dt.NewRow();
            row["CashSales"] = GetDecimalValue("P_CashSales");
            row["InCashSales"] = GetDecimalValue("P_InCashSales");
            row["VisaSales"] = GetDecimalValue("P_VisaSales");
            row["CponSales"] = GetDecimalValue("P_CponSales");
            row["RSales"] = GetDecimalValue("P_RSales");
            row["NetTalbat"] = GetDecimalValue("P_NetTalbat");
            row["Receivable"] = GetDecimalValue("P_Receivable");
            row["SUMSALES"] = GetDecimalValue("P_SUMSALES");
            row["netSUMSALES"] = GetDecimalValue("P_netSUMSALES");
            row["In_Cash"] = GetDecimalValue("P_In_Cash");
            row["diff_In_Cash"] = GetDecimalValue("P_diff_In_Cash");
            dt.Rows.Add(row);

            return dt;
        }        // 1. BtnPrintAllSales_Click -> طباعة ملخص المبيعات
        [HttpPost]
        public IActionResult BtnPrintAllSales(DateTime fromDate, DateTime toDate, List<string> selectedMarkets)
        {
            var data = GenerateSalesDataTables(fromDate, toDate, selectedMarkets);
            return View("PrintReport", new { ReportName = "ملخص المبيعات لكافة الأسواق", Data = data.SalesSummary, ReportType = "Summary" });
        }

        // 2. BtnPrintAllSalesByMarket_Click -> طباعة تفصيلية لكل سوق
        [HttpPost]
        public IActionResult BtnPrintAllSalesByMarket(DateTime fromDate, DateTime toDate, List<string> selectedMarkets)
        {
            var data = GenerateSalesDataTables(fromDate, toDate, selectedMarkets);
            return View("PrintReport", new { ReportName = "مبيعات الأسواق - تفصيلي", Data = data.SalesSummary, ReportType = "Detailed" });
        }

        // 3. BtnNotConeectMarket_Click -> طباعة الأسواق المنقطعة
        [HttpPost]
        public IActionResult BtnNotConeectMarket(DateTime fromDate, DateTime toDate, List<string> selectedMarkets)
        {
            var data = GenerateSalesDataTables(fromDate, toDate, selectedMarkets);
            return View("PrintReport", new { ReportName = "قائمة الأسواق المنقطعة", Data = data.DisconnectedMarkets, ReportType = "Disconnected" });
        }

        bool IsReachable(string ip)
        {
            try
            {
                using var ping = new System.Net.NetworkInformation.Ping();
                var reply = ping.Send(ip, 1000); // 1 ثانية فقط
                return reply.Status == System.Net.NetworkInformation.IPStatus.Success;
            }
            catch
            {
                return false;
            }
        }

        // POST: VoucherReceipt/ExportSalesToExcel - تصدير ملخص المبيعات إلى Excel
        [HttpPost]
        [Authorize(Roles = "admin,Marketsales")]
        public IActionResult ExportSalesToExcel(DateTime fromDate, DateTime toDate, List<string> selectedMarkets)
        {
            try
            {
                var data = GenerateSalesDataTables(fromDate, toDate, selectedMarkets);
                DataTable dt = data.SalesSummary;

                using var workbook = new ClosedXML.Excel.XLWorkbook();
                var ws = workbook.Worksheets.Add("ملخص المبيعات");

                // ─── العنوان الرئيسي ───────────────────────────────────
                ws.Cell(1, 1).Value = "ملخص مبيعات الأسواق الشهرية";
                var titleRange = ws.Range(1, 1, 1, 13);
                titleRange.Merge();
                titleRange.Style.Font.Bold = true;
                titleRange.Style.Font.FontSize = 14;
                titleRange.Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;
                titleRange.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#1a3a5c");
                titleRange.Style.Font.FontColor = ClosedXML.Excel.XLColor.White;

                // ─── سطر الفترة ───────────────────────────────────────
                ws.Cell(2, 1).Value = $"الفترة: {fromDate:dd/MM/yyyy} - {toDate:dd/MM/yyyy}";
                var periodRange = ws.Range(2, 1, 2, 13);
                periodRange.Merge();
                periodRange.Style.Font.Italic = true;
                periodRange.Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;
                periodRange.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#e3f2fd");

                // ─── رؤوس الأعمدة ─────────────────────────────────────
                string[] headers = {
                    "#", "السوق",
                    "مبيع نقد", "مدخل نقد",
                    "مبيع فيزا", "مبيع كوبون",
                    "مرتجع", "صافي طلبات", "ذمم",
                    "إجمالي المبيعات", "صافي المبيعات",
                    "النقد الفعلي", "فرق النقد"
                };

                int headerRow = 3;
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = ws.Cell(headerRow, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#2196f3");
                    cell.Style.Font.FontColor = ClosedXML.Excel.XLColor.White;
                    cell.Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;
                    cell.Style.Border.OutsideBorder = ClosedXML.Excel.XLBorderStyleValues.Thin;
                }

                // ─── البيانات ─────────────────────────────────────────
                string[] cols = {
                    "MARKETDESC",
                    "CASHSALES","INCASHSALES",
                    "VISASALES","CPONSALES",
                    "RSALES","NETTALBAT","RECEIVABLE",
                    "SUMSALES","NETSUMSALES",
                    "INCASH","DIFFINCASH"
                };

                int dataRow = headerRow + 1;
                int rowNum = 1;
                foreach (DataRow row in dt.Rows)
                {
                    ws.Cell(dataRow, 1).Value = rowNum++;
                    for (int c = 0; c < cols.Length; c++)
                    {
                        var cell = ws.Cell(dataRow, c + 2);
                        if (c == 0)
                        {
                            cell.Value = row[cols[c]]?.ToString();
                            cell.Style.Font.Bold = true;
                        }
                        else
                        {
                            cell.Value = row[cols[c]] == DBNull.Value ? 0 : Convert.ToDouble(row[cols[c]]);
                            cell.Style.NumberFormat.Format = "#,##0.000";
                        }
                        cell.Style.Alignment.Horizontal = c == 0
                            ? ClosedXML.Excel.XLAlignmentHorizontalValues.Right
                            : ClosedXML.Excel.XLAlignmentHorizontalValues.Center;
                        cell.Style.Border.OutsideBorder = ClosedXML.Excel.XLBorderStyleValues.Thin;
                    }

                    // تلوين الصفوف بالتناوب
                    if (dataRow % 2 == 0)
                        ws.Row(dataRow).Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#f5f8ff");

                    dataRow++;
                }

                // ─── سطر الإجماليات ───────────────────────────────────
                int totalRow = dataRow;
                ws.Cell(totalRow, 1).Value = "الإجمالي";
                ws.Range(totalRow, 1, totalRow, 2).Merge();
                ws.Cell(totalRow, 1).Style.Font.Bold = true;
                ws.Cell(totalRow, 1).Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#e8f4fd");

                string[] sumCols = { "CASHSALES", "INCASHSALES", "VISASALES", "CPONSALES", "RSALES", "NETTALBAT", "RECEIVABLE", "SUMSALES", "NETSUMSALES", "INCASH", "DIFFINCASH" };
                for (int i = 0; i < sumCols.Length; i++)
                {
                    var totalCell = ws.Cell(totalRow, i + 3);
                    var sum = dt.Compute($"SUM({sumCols[i]})", "");
                    totalCell.Value = sum == DBNull.Value ? 0 : Convert.ToDouble(sum);
                    totalCell.Style.NumberFormat.Format = "#,##0.000";
                    totalCell.Style.Font.Bold = true;
                    totalCell.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#e8f4fd");
                    totalCell.Style.Border.OutsideBorder = ClosedXML.Excel.XLBorderStyleValues.Thin;
                }

                // ─── تنسيق الأعمدة ────────────────────────────────────
                ws.Column(1).Width = 5;
                ws.Column(2).Width = 25;
                for (int c = 3; c <= 13; c++) ws.Column(c).Width = 14;

                // ─── RTL ──────────────────────────────────────────────
                ws.RightToLeft = true;

                using var stream = new System.IO.MemoryStream();
                workbook.SaveAs(stream);
                stream.Seek(0, System.IO.SeekOrigin.Begin);

                string fileName = $"مبيعات_الأسواق_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.xlsx";
                return File(stream.ToArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"❌ خطأ في التصدير: {ex.Message}";
                return RedirectToAction("ConnToMarket");
            }
        }

        private string BuildMcePosConnectionString(string ipAddress)
        {
            // ✅ أضف Connection Timeout=5 هنا
            return $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)" +
                   $"(HOST={ipAddress})(PORT=1521)))(CONNECT_DATA=(SERVER=DEDICATED)" +
                   $"(SERVICE_NAME=orcl)));Persist Security Info=True;" +
                   $"User Id=orion;Password=orion;Connection Timeout=5;";
        }
        // 📌 واجهة طباعة فاتورة كاشير ضريبية مفصلة (بناءً على طلب CrRepTaxDetails)
        [HttpGet]
        public async Task<IActionResult> PrintSlip(int branchNo, int year, int posNo, int receiptNo)
        {
            DataSet ds = new DataSet();
            try
            {
                // التحقق من صلاحيات المستخدم وجلب الفرع
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null) return Content("غير مصرح بالدخول");

                string marketIp = GetMarketIpAddress(currentUser.BRANCHID);
                if (string.IsNullOrEmpty(marketIp)) return Content("الفرع غير متوفر");
                string dynamicConn = BuildDynamicConnectionString(marketIp);
                _dynamicConnOrion = dynamicConn;

                using (OracleConnection conn = new OracleConnection(dynamicConn))
                {
                    await conn.OpenAsync();

                    // 1. Header (IN_POSRECEIPT)
                    string headerSql = @"SELECT R.*, 
                                        R.PAYVALUE AS PAYCASHAMOUNT, 
                                        R.PAYVALUEVISA AS PAYVISAAMOUNT, 
                                        R.PAYVALUEWALLET AS PAYWALLETAMOUNT, 
                                        R.PAYRECEIVABLEVALUE AS PAYRECEIVABLEAMOUNT
                                        FROM ORION.IN_POSRECEIPT R 
                                        WHERE BranchNo=:br AND CURYear=:yr AND POSNO=:pos AND RECEIPTno=:rcp";
                    using (OracleCommand cmd = new OracleCommand(headerSql, conn))
                    {
                        cmd.BindByName = true;
                        cmd.Parameters.Add("br", branchNo);
                        cmd.Parameters.Add("yr", year);
                        cmd.Parameters.Add("pos", posNo);
                        cmd.Parameters.Add("rcp", receiptNo);
                        new OracleDataAdapter(cmd).Fill(ds, "Header");
                    }

                    // 2. Items
                    string dtlSql = branchNo == 507  ? @"SELECT A.*, A.TOTAL_PRICE, I.ITM_NAME,
                                COALESCE(CASE WHEN B.ITEM_PRICE_TYPE IN (8) THEN (B.ITEM_SALE_TAX/100) ELSE 0 END, 0) AS TaxType,
                                COALESCE(CASE WHEN B.ITEM_PRICE_TYPE IN (8) THEN (A.TOTAL_PRICE * B.ITEM_SALE_TAX)/100 ELSE 0 END, 0) AS TotalTaxSum
                            FROM ORION.IN_POSRECEIPTDTL A 
                            LEFT JOIN COMMDIV.ITEM_PRICE@CommDiv B ON B.ITEM_CODE = A.ITEMNO AND B.ITEM_PRICE_TYPE IN (8)
                            LEFT JOIN ORION.IN_ITEMS I ON A.ITEMNO = I.ITM_CODE
                            WHERE A.BranchNo = :br AND A.CURYear = :yr AND A.POSNO = :pos AND A.RECEIPTno = :rcp
                            ORDER BY A.ITEMNO"
                        : @"SELECT A.*, A.TOTAL_PRICE, I.ITM_NAME,
          COALESCE(CASE WHEN B.ITEM_PRICE_TYPE NOT IN (3,4,8) THEN (B.ITEM_SALE_TAX/100) ELSE 0 END, 0) AS TaxType,
         COALESCE( CASE WHEN B.ITEM_PRICE_TYPE NOT IN (3,4,8) THEN ROUND(A.TOTAL_PRICE * (B.ITEM_SALE_TAX / (100.0 + B.ITEM_SALE_TAX)), 3) ELSE 0 END,0) AS TotalTaxSum
                            FROM ORION.IN_POSRECEIPTDTL A 
                            LEFT JOIN COMMDIV.ITEM_PRICE@CommDiv B ON B.ITEM_CODE = A.ITEMNO AND B.ITEM_PRICE_TYPE NOT IN (3,4,8)
                            LEFT JOIN ORION.IN_ITEMS I ON A.ITEMNO = I.ITM_CODE
                            WHERE A.BranchNo = :br AND A.CURYear = :yr AND A.POSNO = :pos AND A.RECEIPTno = :rcp
                            ORDER BY A.ITEMNO";

                    using (OracleCommand cmd = new OracleCommand(dtlSql, conn))
                    {
                        cmd.BindByName = true;
                        cmd.Parameters.Add("br", branchNo);
                        cmd.Parameters.Add("yr", year);
                        cmd.Parameters.Add("pos", posNo);
                        cmd.Parameters.Add("rcp", receiptNo);
                        new OracleDataAdapter(cmd).Fill(ds, "Items");
                    }

                    // 3. Tax Details (Grouping from Details)
                    string taxSql = branchNo == 507
                        ? @"SELECT 'ضريبة مبيعات ' || (TaxType * 100) || '%' AS ""TaxLabel"", SUM(TotalTaxSum) AS ""TotalTaxSum""
                            FROM (
                                SELECT 
                                COALESCE(CASE WHEN B.ITEM_PRICE_TYPE IN (8) THEN (B.ITEM_SALE_TAX/100) ELSE 0 END, 0) AS TaxType,
                                COALESCE(CASE WHEN B.ITEM_PRICE_TYPE IN (8) THEN (A.TOTAL_PRICE * B.ITEM_SALE_TAX)/100 ELSE 0 END, 0) AS TotalTaxSum
                                FROM ORION.IN_POSRECEIPTDTL A 
                                LEFT JOIN COMMDIV.ITEM_PRICE@CommDiv B ON B.ITEM_CODE = A.ITEMNO AND B.ITEM_PRICE_TYPE IN (8)
                                WHERE A.BranchNo = :br AND A.CURYear = :yr AND A.POSNO = :pos AND A.RECEIPTno = :rcp
                            ) WHERE TaxType > 0 GROUP BY TaxType"
                        : @"SELECT 'ضريبة مبيعات ' || (TaxType * 100) || '%' AS ""TaxLabel"", SUM(TotalTaxSum) AS ""TotalTaxSum""
                            FROM (
                                SELECT 
                                COALESCE(CASE WHEN B.ITEM_PRICE_TYPE NOT IN (3,4,8) THEN (B.ITEM_SALE_TAX/100) ELSE 0 END, 0) AS TaxType,
                                 COALESCE( CASE WHEN B.ITEM_PRICE_TYPE NOT IN (3,4,8) THEN ROUND(A.TOTAL_PRICE * (B.ITEM_SALE_TAX / (100.0 + B.ITEM_SALE_TAX)), 3) ELSE 0 END,0) AS TotalTaxSum
                            FROM ORION.IN_POSRECEIPTDTL A 
                                LEFT JOIN COMMDIV.ITEM_PRICE@CommDiv B ON B.ITEM_CODE = A.ITEMNO AND B.ITEM_PRICE_TYPE NOT IN (3,4,8)
                                WHERE A.BranchNo = :br AND A.CURYear = :yr AND A.POSNO = :pos AND A.RECEIPTno = :rcp
                            ) WHERE TaxType > 0 GROUP BY TaxType";

                    using (OracleCommand cmd = new OracleCommand(taxSql, conn))
                    {
                        cmd.BindByName = true;
                        cmd.Parameters.Add("br", branchNo);
                        cmd.Parameters.Add("yr", year);
                        cmd.Parameters.Add("pos", posNo);
                        cmd.Parameters.Add("rcp", receiptNo);
                        new OracleDataAdapter(cmd).Fill(ds, "TaxDetails");
                    }

                    // 4. Branch Info
                    string branchSql = @"SELECT BRA_CODE, BRA_DESCR, BRA_TEL, BRA_FAX 
                                         FROM ORION.SYS_BRANCH WHERE BRA_NUMBER=:br AND BRA_LEVEL=1";
                    using (OracleCommand cmd = new OracleCommand(branchSql, conn))
                    {
                        cmd.Parameters.Add("br", OracleDbType.Int32).Value = branchNo;
                        new OracleDataAdapter(cmd).Fill(ds, "Branch");
                    }

                    // 5. Customer Type
                    if (ds.Tables["Header"].Rows.Count > 0)
                    {
                        var custTypeObj = ds.Tables["Header"].Rows[0]["CUSTTYPE"];
                        if (custTypeObj != DBNull.Value && custTypeObj.ToString() != "")
                        {
                            string custSql = "SELECT VISADECR FROM ORION.SYS_VISATYPE WHERE VISATYPE=:vtype";
                            using (OracleCommand cmd = new OracleCommand(custSql, conn))
                            {
                                cmd.Parameters.Add("vtype", Convert.ToInt32(custTypeObj));
                                new OracleDataAdapter(cmd).Fill(ds, "CustType");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("خطأ في قراءة الفاتورة الضريبية: " + ex.Message);
            }

            string marketName = GetMarketName(branchNo.ToString());
            if (string.IsNullOrEmpty(marketName))
            {
                marketName = GetBranchDesc(branchNo.ToString());
            }
            ViewBag.BranchName = marketName;

            return View("~/Views/POSReceiptList/PrintSlip.cshtml", ds);
        }



        [HttpGet]
        public IActionResult ItemsCardsReport()
        {
            return View();
        }

        // 📌 دالة محولة من IN_FrmItemsCards.vb لاسترجاع بطاقة المادة
        // تجمع حركات المواد وتالف الأسواق ومبيعات الكاشير ومشتريات المركز باستخدام UNION ALL
        [HttpGet]
        public async Task<IActionResult> GetItemsCardsReportData(string itemCode, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                // التحقق من صلاحيات المستخدم
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser == null)
                    return Json(new { success = false, message = "غير مصرح." });

                string branchId = currentUser.BRANCHID;

                // إعداد الاتصال
                string marketIp = GetMarketIpAddress(branchId);
                if (!string.IsNullOrEmpty(marketIp))
                {
                    _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                }
                else
                {
                    return Json(new { success = false, message = $"لم يتم العثور على IP للفرع {branchId}" });
                }

                // بناء شروط البحث بناءً على مدخلات المستخدم
                string itemFilter1 = "", itemFilter2 = "", itemFilter3 = "";
                string dateFilter1 = "", dateFilter2 = "", dateFilter3 = "";

                if (!string.IsNullOrEmpty(itemCode))
                {
                    // تحضير الباركود أو رمز المادة
                    itemFilter1 = " AND A.VDTT_ITMCODE LIKE :itemCode ";
                    itemFilter2 = " AND IN_POSRECEIPTDTL.ITEMNO LIKE :itemCode ";
                    itemFilter3 = " AND B.ITEM_NO LIKE :itemCode ";
                }

                if (startDate.HasValue && endDate.HasValue)
                {
                    dateFilter1 = " AND B.CREATED_DATE BETWEEN :startDate AND :endDate ";
                    dateFilter2 = " AND IN_POSRECEIPT.CREATED_DATE BETWEEN :startDate AND :endDate ";
                    dateFilter3 = " AND A.DATE_TRN BETWEEN :startDate AND :endDate ";
                }

                // دمج الاستعلامات (UNION ALL) بدلاً من Truncate & Insert للحفاظ على كفاءة التصفح المتعدد
                string sql = $@"
                    SELECT * FROM (
                        SELECT 
                            1 As ITM_TRNTYPE,
                            VCHT_TYPE As ITM_TRNSUBTYPE,
                            VCH_DESCR As ITM_TRNDESC,
                            VCHT_BRANCH_INVOICE_NO As ITM_TRNINVNO,
                            to_char(B.CREATED_DATE,'dd/MM/yyyy') As ITM_TRNDATE, 
                            to_char(A.VDTT_ITMCODE) As ITM_ITEMID,
                            COMMDIV.GetItemDesc@COMMDIV(A.VDTT_ITMCODE) AS ITM_ITEMDESC,
                            VDTT_PRICE As ITM_ITEMPRICE,
                            Nvl(Sum(Decode(VCHT_TYPE,'014',VDTT_QTY)),0) As ITM_INQTY,
                            Nvl(Sum(Decode(VCHT_TYPE,'012',VDTT_QTY)),0) As ITM_OUTQTY,
                            Sum(VDTT_TOTALROW) As ITM_TOTAL 
                        FROM ORION.IN_VCHDTL_TRANS A 
                        INNER JOIN ORION.IN_VCHHDR_TRANS B On B.VCHT_YEAR = A.VDTT_YEAR and B.VCHT_TYPE = A.VDTT_TYPE and B.VCHT_SERIAL = A.VDTT_NUMBER 
                        INNER JOIN ORION.IN_VCHTYPE C on C.VCH_CODE = B.VCHT_TYPE 
                        WHERE B.VCHT_TYPE in ('014','012') 
                        {itemFilter1} {dateFilter1} 
                        GROUP BY A.VDTT_ITMCODE, VCH_DESCR, VCHT_SERIAL, VCHT_TYPE, VCHT_YEAR, VDTT_ARRANGE_SERIAL, VDTT_BRANCHNO, VDTT_STORE_TO, VCHT_BRANCH_INVOICE_NO, VDTT_PRICE, to_char(B.CREATED_DATE,'dd/MM/yyyy') 
                        
                        UNION ALL 
                        
                        SELECT 
                            2 As ITM_TRNTYPE,
                            '2' As ITM_TRNSUBTYPE,
                            'مبيعات الكاشير' As ITM_TRNDESC,
                            ('فاتورة بيع ' || to_char(IN_POSRECEIPT.RECEIPTNO)) As ITM_TRNINVNO,
                            to_char(IN_POSRECEIPT.CREATED_DATE,'dd/mm/yyyy hh24:mi') As ITM_TRNDATE, 
                            to_char(ITEMNO) As ITM_ITEMID,
                            COMMDIV.GetItemDesc@COMMDIV(ITEMNO) As ITM_ITEMDESC,
                            ITEMPRICE As ITM_ITEMPRICE,
                            0 As ITM_INQTY,
                            Sum(Decode(RECEIPTTYPE,1,ITEMQTY * 1, 2, ITEMQTY * -1)) As ITM_OUTQTY,
                            Sum(TOTAL_PRICE) As ITM_TOTAL 
                        FROM ORION.IN_POSRECEIPTDTL 
                        INNER JOIN ORION.IN_POSRECEIPT ON IN_POSRECEIPT.CURYEAR = IN_POSRECEIPTDTL.CURYEAR AND IN_POSRECEIPT.BRANCHNO = IN_POSRECEIPTDTL.BRANCHNO AND IN_POSRECEIPT.POSNO = IN_POSRECEIPTDTL.POSNO AND IN_POSRECEIPT.RECEIPTNO = IN_POSRECEIPTDTL.RECEIPTNO 
                        WHERE IN_POSRECEIPT.POS_STATUS in(1,2) 
                        {itemFilter2} {dateFilter2} 
                        GROUP BY ITEMNO, BARCODE, ITEMSHORTNAME, ITEMPRICE, to_char(IN_POSRECEIPT.CREATED_DATE,'dd/mm/yyyy hh24:mi'), IN_POSRECEIPT.RECEIPTNO 

                        UNION ALL 

                        SELECT 
                            3 As ITM_TRNTYPE,
                            '3' As ITM_TRNSUBTYPE,
                            'مشتريات المركز' As ITM_TRNDESC,
                            TO_CHAR(A.VOUCHER_NO) As ITM_TRNINVNO,
                            to_char(A.DATE_TRN,'dd/MM/yyyy hh24:mi') As ITM_TRNDATE, 
                            to_char(B.ITEM_NO) As ITM_ITEMID,
                            B.ITEM_DESC As ITM_ITEMDESC,
                            B.PRICE_VAL As ITM_ITEMPRICE,
                            0 As ITM_INQTY,
                            NVL(SUM(B.Qty),0) As ITM_OUTQTY,
                            Sum(B.PRICE_DIFF) As ITM_TOTAL 
                        FROM VOUCHER.MASTER_FIN@Commdiv A 
                        INNER JOIN VOUCHER.DTLS_FIN@Commdiv B ON A.VOUCHER_NO = B.DTLS_VOUCHER_NO  
                        INNER JOIN VOUCHER.MARKET_INFO@Commdiv C on C.MARKET_NO = A.MARKET_NO 
                        WHERE 1=1 {itemFilter3} {dateFilter3} And C.MARKET_BOOK_NO = :branchNo 
                        GROUP BY A.VOUCHER_NO, A.DATE_TRN, B.ITEM_NO, B.ITEM_DESC, B.PRICE_VAL
                    ) SubTotalQuery 
                    ORDER BY ITM_TRNDATE, ITM_TRNTYPE
                ";

                DataTable dt = new DataTable();

                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.BindByName = true; // ✔️ إضافة هذه الخاصية ضرورية في أوراكل عند استخدام المتغير أكثر من مرة في الاستعلام

                        if (!string.IsNullOrEmpty(itemCode))
                        {
                            cmd.Parameters.Add("itemCode", OracleDbType.Varchar2).Value = itemCode;
                        }

                        if (startDate.HasValue && endDate.HasValue)
                        {
                            DateTime sd = new DateTime(startDate.Value.Year, startDate.Value.Month, startDate.Value.Day, 0, 0, 0);
                            DateTime ed = new DateTime(endDate.Value.Year, endDate.Value.Month, endDate.Value.Day, 23, 59, 59);
                            cmd.Parameters.Add("startDate", OracleDbType.Date).Value = sd;
                            cmd.Parameters.Add("endDate", OracleDbType.Date).Value = ed;
                        }

                        // تحويل branchId لاستخدامه بأسفل الاستعلام 
                        cmd.Parameters.Add("branchNo", OracleDbType.Int32).Value = int.Parse(GetActualBranchNo(branchId));

                        using (var adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }

                // تحويل لمتوافق JSON
                var list = new List<Dictionary<string, object>>();
                foreach (DataRow row in dt.Rows)
                {
                    var dict = new Dictionary<string, object>();
                    foreach (DataColumn col in dt.Columns)
                    {
                        dict[col.ColumnName] = row[col];
                    }
                    list.Add(dict);
                }

                return Json(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "خطأ في استرجاع البيانات: " + ex.Message });
            }
        }

    }

    // Model for updating QOH items
    public class QOHItemUpdateModel
    {
        public int QohNo { get; set; }
        public int Year { get; set; }
        public string ItemNo { get; set; }
        public decimal? Quantity { get; set; }
        public int? IsOffer { get; set; }  // ✅ إضافة جديدة لحفظ QOH_IS_OFFER


    }
}