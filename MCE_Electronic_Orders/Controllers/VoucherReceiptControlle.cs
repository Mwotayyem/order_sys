using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;

namespace back_office.Controllers
{
    public class VoucherReceiptController : Controller
    {
        private readonly string _connOrion;
        private readonly string _connCommdiv;
        private string _tmpErrorMsg = "";

        public VoucherReceiptController(IConfiguration configuration)
        {
            _connOrion = configuration.GetConnectionString("DefaultConnection1");
            _connCommdiv = configuration.GetConnectionString("DefaultConnection");
        }

        // GET: VoucherReceipt/Index
        public IActionResult Index()
        {
            return LoadVoucherData();
        }

        // POST: VoucherReceipt/LoadStoreInvoice
        [HttpPost]
        public IActionResult LoadStoreInvoice(int dayNo)
        {
            try
            {
                // التحقق من Database Link أولاً
                if (!CheckDatabaseLink())
                {
                    TempData["Message"] = "❌ خطأ: Database Link غير متوفر. يرجى التواصل مع مدير النظام.";
                    return RedirectToAction("Index");
                }

                // 1) حساب التواريخ بنفس VB
                DateTime dat1 = DateTime.Now.AddMonths(-1);   // قبل شهر كامل
                DateTime dat2 = DateTime.Now.AddHours(-10);   // ناقص 10 ساعات

                string dat1Str = dat1.ToString("dd/MM/yyyy");
                string dat2Str = dat2.ToString("dd/MM/yyyy HH:mm:ss");

                string dateFilter =
                    $" BETWEEN TO_DATE('{dat1Str} 00:00:00','dd/mm/yyyy HH24:mi:ss') " +
                    $"AND TO_DATE('{dat2Str}','dd/mm/yyyy HH24:mi:ss')";

                int vBrId = GetBranchNo();

                TempData["DebugInfo"] = $"📅 الفترة: {dat1Str} إلى {dat2Str} | الفرع: {vBrId}";

                // 2) تحقق من وجود بيانات في المصدر
                string sqlCheckSource = $@"
            SELECT COUNT(*) 
            FROM ARMYINV.HIST_TRAN@Commdiv
            WHERE (HIS_UNIT = {vBrId} OR HIS_STORE = {vBrId})
              AND HIS_ENTER_DATE {dateFilter}
              AND (HIS_ERC IS NULL OR (HIS_ERC <> {vBrId}))";

                int sourceCount = GetScalarValueSafe<int>(sqlCheckSource, _connOrion);

                if (sourceCount == 0)
                {
                    TempData["Message"] = $"⚠️ لا توجد بيانات في المصدر للفترة المحددة. الفرع: {vBrId}";
                    return RedirectToAction("Index");
                }

                // 3) إدراج البيانات الجديدة إلى ORION
                string sqlInsert = $@"
INSERT INTO ORION.IN_HIST_TRAN
(HIS_DOCID, HIS_STNO, HIS_VOUCHER, HIS_PHONE, HIS_QTY, HIS_CAP,
 HIS_PRICE, HIS_TOT_PRICE, HIS_STORE, HIS_UNIT, HIS_ENTER_DATE, HIS_FLAG)
SELECT HIS_DOCID, HIS_STNO, HIS_VOUCHER, HIS_PHONE, HIS_QTY,
       NVL(HIS_CAP,9999), HIS_PRICE, HIS_TOT_PRICE, HIS_STORE, HIS_UNIT, HIS_ENTER_DATE, '0'
FROM ARMYINV.HIST_TRAN@Commdiv src
WHERE (src.HIS_UNIT = {vBrId} OR src.HIS_STORE = {vBrId})
  AND src.HIS_ENTER_DATE {dateFilter}
  AND (src.HIS_ERC IS NULL OR (src.HIS_ERC <> {vBrId}))
  AND NOT EXISTS (
      SELECT 1 FROM ORION.IN_HIST_TRAN dest
      WHERE dest.HIS_VOUCHER = src.HIS_VOUCHER
        AND dest.HIS_DOCID = src.HIS_DOCID
        AND dest.HIS_ENTER_DATE = src.HIS_ENTER_DATE
        AND dest.HIS_STORE = src.HIS_STORE
        AND dest.HIS_UNIT = src.HIS_UNIT
)";

                int rowsInserted = ExecuteNonQuery(sqlInsert, _connOrion);

                // 4) تحديث المصدر (وسم HIS_ERC)
                if (rowsInserted > 0)
                {
                    string sqlUpdate = $@"
UPDATE ARMYINV.HIST_TRAN@Commdiv
SET HIS_ERC = 1
WHERE (HIS_UNIT = {vBrId} OR HIS_STORE = {vBrId})
  AND HIS_ENTER_DATE {dateFilter}
  AND (HIS_ERC IS NULL OR HIS_ERC <> 1)";

                    ExecuteNonQuery(sqlUpdate, _connOrion);
                }

                // 5) فحص الفروقات بين المصدر والهدف
                string sqlDiff = $@"
SELECT COUNT(*) 
FROM (
    SELECT t.HIS_VOUCHER,
           SUM(t.HIS_TOT_PRICE) AS TARGET_TOTAL,
           SUM(s.HIS_TOT_PRICE) AS SOURCE_TOTAL
    FROM ORION.IN_HIST_TRAN t
    JOIN ARMYINV.HIST_TRAN@Commdiv s ON t.HIS_VOUCHER = s.HIS_VOUCHER
    WHERE (s.HIS_UNIT = {vBrId} OR s.HIS_STORE = {vBrId})
      AND s.HIS_ENTER_DATE {dateFilter}
    GROUP BY t.HIS_VOUCHER
    HAVING SUM(t.HIS_TOT_PRICE) <> SUM(s.HIS_TOT_PRICE)
)";

                int diffCount = GetScalarValueSafe<int>(sqlDiff, _connOrion);

                if (diffCount > 0)
                {
                    RunNotEquale_Voucher(vBrId, dat1Str, dat2Str);
                }

                TempData["Message"] = $@"
✅ تمت العملية بنجاح:
📊 البيانات في المصدر: {sourceCount}
➕ تم إدراج: {rowsInserted} سجل
⚠️ فروقات وجدت: {diffCount} فاتورة";
            }
            catch (OracleException ex) when (ex.Number == 2019)
            {
                TempData["Message"] = "❌ خطأ في الاتصال: Database Link غير موجود أو غير صحيح. يرجى التحقق من إعدادات قاعدة البيانات.";
            }
            catch (OracleException ex)
            {
                TempData["Message"] = $"❌ خطأ في قاعدة البيانات: {ex.Message} (كود الخطأ: {ex.Number})";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"❌ خطأ عام: {ex.Message}";
            }

            return RedirectToAction("Index");
        }


        // 📌 دالة حفظ بيانات الفاتورة
        // POST: VoucherReceipt/ProcessInvoiceReceipt - معدل حسب كود VB
        [HttpPost]
        public IActionResult ProcessInvoiceReceipt([FromForm] List<string> selectedVouchers)
        {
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
                        // 1. فحص وجود الفاتورة مسبقاً في جدول الترحيل
                        string checkDuplicateSql = $@"
                    SELECT COUNT(*) 
                    FROM ORION.IN_VCHHDR_TRANS 
                    WHERE VCHT_BRANCH_INVOICE_NO = '{voucher}'";

                        int duplicateCount = GetScalarValueSafe<int>(checkDuplicateSql, _connOrion);

                        if (duplicateCount > 0)
                        {
                            errorMessages.Add($"الفاتورة رقم {voucher} تم ترحيلها مسبقاً");
                            skippedCount++;
                            continue;
                        }

                        // 2. جلب بيانات الفاتورة أولاً للحصول على UNIT
                        string sqlGetUnit = $@"
                    SELECT HIS_UNIT 
                    FROM ORION.IN_HIST_TRAN 
                    WHERE HIS_VOUCHER = '{voucher}' 
                    AND ROWNUM = 1";

                        string unit = GetScalarValue<string>(sqlGetUnit, _connOrion) ?? "";

                        if (string.IsNullOrEmpty(unit))
                        {
                            errorMessages.Add($"لا توجد بيانات للفاتورة رقم {voucher}");
                            skippedCount++;
                            continue;
                        }

                        // 3. فحص تطابق المبالغ (الفحص الأصلي)
                        string checkSumSql = $@"
                    SELECT COUNT(*) 
                    FROM (
                        SELECT t.HIS_VOUCHER,
                               SUM(t.HIS_TOT_PRICE) AS TARGET_TOTAL,
                               SUM(s.HIS_TOT_PRICE) AS SOURCE_TOTAL
                        FROM ORION.IN_HIST_TRAN t
                        JOIN ARMYINV.HIST_TRAN@Commdiv s ON t.HIS_VOUCHER = s.HIS_VOUCHER
                        WHERE t.HIS_VOUCHER = '{voucher}'
                          AND (s.HIS_UNIT = {unit} OR s.HIS_STORE = {unit})
                        GROUP BY t.HIS_VOUCHER
                        HAVING SUM(t.HIS_TOT_PRICE) <> SUM(s.HIS_TOT_PRICE)
                    )";

                        int notEqual = GetScalarValueSafe<int>(checkSumSql, _connOrion);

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

                        int flaggedCount = GetScalarValueSafe<int>(checkFlagSql, _connOrion);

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

                        DataTable headerData = GetDataTable(sqlHeader, _connOrion);

                        string sqlItems = $@"
                    SELECT * 
                    FROM ORION.IN_HIST_TRAN 
                    WHERE HIS_VOUCHER = '{voucher}'";

                        DataTable itemsData = GetDataTable(sqlItems, _connOrion);

                        // 6. حفظ البيانات
                        if (SaveInvoiceDataImproved(headerData, itemsData, voucher))
                        {
                            processedCount++;

                            // 7. تحديث الفلاج بعد الحفظ الناجح
                            string updateFlagSql = $@"
                        UPDATE ORION.IN_HIST_TRAN 
                        SET HIS_FLAG = 1 
                        WHERE HIS_VOUCHER = '{voucher}'";

                            int updateResult = ExecuteNonQuery(updateFlagSql, _connOrion);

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

                conn = new OracleConnection(_connOrion);
                conn.Open();
                transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted);

                int branchNo = GetBranchNo();
                int currentYear = DateTime.Now.Year;
                int stationNo = GetStationNo();
                int userId = GetUserId();

                var headerRow = headerData.Rows[0];
                string docId = headerRow["HIS_DOCID"].ToString();
                string hisUnit = headerRow["HIS_UNIT"].ToString();
                string hisStore = headerRow["HIS_STORE"].ToString();

                string voucherType = DetermineVoucherType(docId, hisUnit, hisStore, branchNo);
                int serial = GetNewSerial(voucherType, currentYear, branchNo);

                var stores = GetStoreInfo(voucherType);
                string storeFrom = stores.Item1;
                string storeTo = stores.Item2;

                decimal totalQty = 0;
                if (itemsData != null && itemsData.Rows.Count > 0)
                {
                    foreach (DataRow item in itemsData.Rows)
                    {
                        totalQty += Convert.ToDecimal(item["HIS_QTY"]);
                    }
                }

                // ✅ 1. إدراج بيانات الرأس
                string sqlInsertHeader = @"
        INSERT INTO ORION.IN_VCHHDR_TRANS (
            VCHT_TYPE, VCHT_YEAR, VCHT_SERIAL, VCHT_BRANCHNO, VCHT_BRANCHNO_TO,
            VCHT_CURRENTDATE, VCHT_INVOICE_DATE, VCHT_STATUS, VCHT_STATION_NO,
            VCHT_INVOICE_SUM, VCHT_STORE, VCHT_STORE_TO, VCHT_PRINT_COUNT,
            VCHT_PRINTED, VCHT_TOTAL_QTY, VCHT_ISTRANS, CREATED_DATE,
            CREATED_USER, VCHT_BRANCH_INVOICE_NO, VCHT_BY, VCHT_RECEIVED, VCHT_BYTYPE
        ) VALUES (
            :vchtType, :vchtYear, :vchtSerial, :vchtBranchNo, :vchtBranchNoTo,
            :vchtCurrentDate, :vchtInvoiceDate, :vchtStatus, :vchtStationNo,
            :vchtInvoiceSum, :vchtStore, :vchtStoreTo, :vchtPrintCount,
            :vchtPrinted, :vchtTotalQty, :vchtIsTrans, :createdDate,
            :createdUser, :vchtBranchInvoiceNo, :vchtBy, :vchtReceived, :vchtByType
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
                    cmd.Parameters.Add("vchtInvoiceSum", OracleDbType.Decimal).Value = Convert.ToDecimal(headerRow["HIS_TOT_PRICE"]);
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
                    cmd.Parameters.Add("vchtReceived", OracleDbType.Int32).Value = 1;
                    cmd.Parameters.Add("vchtByType", OracleDbType.Int32).Value = 1;

                    cmd.ExecuteNonQuery();
                }

                // ✅ 2. إدراج التفاصيل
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

                    // ✅ 3. تحديث المخزون (نفس منطق VB)
                    decimal qty = Convert.ToDecimal(item["HIS_QTY"]);
                    string itmCode = item["HIS_STNO"].ToString();

                    // التحقق من وجود الصنف في المخزن

                    UpdateOrInsertItemQty(conn, transaction, storeTo, itmCode, "1", qty);
                    // إضافة للمستقبل
                }

                // ✅ 4. تحديث العداد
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
                    return "014";
                case "H1":
                    if (hisUnit == branchId.ToString())
                        return "014";
                    else if (hisStore == branchId.ToString())
                        return "012";
                    break;
                case "F1":
                    return "012";
            }
            return "014"; // القيمة الافتراضية
        }

        // 📌 الحصول على معلومات المخزن
        private (string, string) GetStoreInfo(string voucherType)
        {
            string storeFrom = "";
            string storeTo = "";

            if (voucherType == "014")
            {
                storeFrom = GetScalarValue<string>(
                    "SELECT BRA_CODE FROM ORION.SYS_BRANCH WHERE BRA_TYPE = 1 AND BRA_MAIN = 1",
                    _connOrion) ?? "";
                storeTo = GetScalarValue<string>(
                    "SELECT MIN(BRA_CODE) FROM ORION.SYS_BRANCH WHERE BRA_TYPE = 1 AND BRA_MAIN = 0",
                    _connOrion) ?? "";
            }
            else if (voucherType == "012")
            {
                storeFrom = GetScalarValue<string>(
                    "SELECT BRA_CODE FROM ORION.SYS_BRANCH WHERE BRA_TYPE = 2 AND BRA_MAIN = 1",
                    _connOrion) ?? "";
                storeTo = GetScalarValue<string>(
                    "SELECT MIN(BRA_CODE) FROM ORION.SYS_BRANCH WHERE BRA_TYPE = 1 AND BRA_MAIN = 1",
                    _connOrion) ?? "";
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
                int linkCount = GetScalarValue<int>(sql, _connOrion);

                if (linkCount == 0)
                {
                    Console.WriteLine("⚠️ Database Link COMMDIV غير موجود");
                    return false;
                }

                string testSql = "SELECT 1 FROM DUAL@Commdiv";
                GetScalarValue<int>(testSql, _connOrion);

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
        private T? GetScalarValue<T>(string sql, string connectionString)
        {
            using var conn = new OracleConnection(connectionString);
            conn.Open();

            using var cmd = new OracleCommand(sql, conn);
            cmd.CommandTimeout = 120;
            object result = cmd.ExecuteScalar();

            if (result == null || result == DBNull.Value)
                return default;

            return (T)Convert.ChangeType(result, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));

        }

        // 📌 استعلام يرجع DataTable
        private DataTable GetDataTable(string sql, string connectionString = null)
        {
            connectionString ??= _connOrion;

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
            connectionString ??= _connOrion;

            using var conn = new OracleConnection(connectionString);
            conn.Open();
            using var cmd = new OracleCommand(sql, conn);
            cmd.CommandTimeout = 120;
            return cmd.ExecuteNonQuery();
        }

        // 📌 عرض الفواتير مع checkbox
        private IActionResult LoadVoucherData()
        {
            var dt = new DataTable();
            try
            {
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
                if (HttpContext.Session.GetInt32("BranchNo").HasValue)
                    return HttpContext.Session.GetInt32("BranchNo").Value;

                string sql = @"
                    SELECT DISTINCT VTS_Location 
                    FROM ORION.IN_VchTypeSerialsBranch 
                    WHERE ROWNUM = 1 
                    ORDER BY VTS_Location";

                var result = GetScalarValue<int?>(sql, _connOrion);
                return result ?? 1;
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

                var result = GetScalarValue<int?>(sql, _connOrion);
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

                using var conn = new OracleConnection(_connOrion);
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
        private void RunNotEquale_Voucher(int branchId, string dat1, string dat2)
        {
            try
            {
                string logMessage = $"🚨 اختلاف مجاميع في الفرع {branchId} بين {dat1} و {dat2}";

                string checkTableSql = "SELECT COUNT(*) FROM USER_TABLES WHERE TABLE_NAME = 'SYSTEM_LOGS'";
                int tableExists = GetScalarValue<int>(checkTableSql, _connOrion);

                if (tableExists > 0)
                {
                    string sqlLog = @"
                        INSERT INTO SYSTEM_LOGS (LOG_DATE, LOG_TYPE, LOG_MESSAGE, BRANCH_ID)
                        VALUES (SYSDATE, 'VOUCHER_DIFF', :message, :branchId)";

                    using var conn = new OracleConnection(_connOrion);
                    conn.Open();
                    using var cmd = new OracleCommand(sqlLog, conn);
                    cmd.Parameters.Add("message", OracleDbType.Varchar2).Value = logMessage;
                    cmd.Parameters.Add("branchId", OracleDbType.Int32).Value = branchId;
                    cmd.ExecuteNonQuery();
                }

                Console.WriteLine(logMessage);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في تسجيل الفروقات: {ex.Message}");
            }
        }

        ///////////////////////////////////////الفواتير المستلمة///////////////////////////
        // صفحة العرض الرئيسية
        public IActionResult ReceiptVoucher(string vchtType = "014", string? search = null)
        {
            try
            {
                using (OracleConnection conn = new OracleConnection(_connOrion))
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
        public IActionResult ReceiveVouchers(string storeTo, [FromForm] List<int> selectedSerials)
        {
            if (selectedSerials == null || selectedSerials.Count == 0)
            {
                TempData["ErrorMessage"] = "لا توجد فواتير مختارة للصرف";
                return RedirectToAction("ReceiptVoucher");
            }

            int userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            int currentYear = DateTime.Now.Year;
            DateTime currentDate = DateTime.Now;

            using (OracleConnection conn = new OracleConnection(_connOrion))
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

        public IActionResult TransferVouchers(DateTime? startDate, DateTime? endDate)
        {
            if (!startDate.HasValue) startDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            if (!endDate.HasValue) endDate = DateTime.Now;

            ViewBag.StartDate = startDate.Value;
            ViewBag.EndDate = endDate.Value;

            DataTable dt = LoadVoucherData(startDate.Value, endDate.Value);
            return View(dt);
        }

        private DataTable LoadVoucherData(DateTime startDate, DateTime endDate)
        {
            DataTable dt = new DataTable();
            int branchNo = 4; // ثابت حالياً

            string sql = @"
                SELECT 
                    T.VCHT_SERIAL,
                    T.VCHT_YEAR,
                    T.VCHT_TYPE,
                    T.VCHT_BRANCHNO,
                    T.VCHT_BRANCH_INVOICE_NO,
                    to_char(T.VCHT_CURRENTDATE,'dd/MM/yyyy') as VCHT_DATE,
                    T.VCHT_INVOICE_SUM,
                    SB.Bra_Descr as BranchName,
                    SBT.Bra_Descr as ToBranchName,
                    S.SVS_Descr as Status
                FROM ORION.IN_VCHHDR_TRANS T
                JOIN ORION.SYS_BRANCH SB ON T.VCHT_BranchNo = SB.BRA_NUMBER
                JOIN ORION.SYS_BRANCH SBT ON T.VCHT_BranchNo_to = SBT.BRA_NUMBER
                JOIN ORION.Sys_VCHSTATUS S ON T.VCHT_STATUS = S.SVS_Number
                WHERE T.VCHT_TYPE = '007'
                AND T.VCHT_BranchNo = :BranchNo
                AND T.VCHT_CURRENTDATE BETWEEN :StartDate AND :EndDate
                ORDER BY T.VCHT_SERIAL DESC";

            using (var conn = new OracleConnection(_connOrion))
            using (var cmd = new OracleCommand(sql, conn))
            using (var da = new OracleDataAdapter(cmd))
            {
                cmd.Parameters.Add("BranchNo", branchNo);
                cmd.Parameters.Add("StartDate", startDate);
                cmd.Parameters.Add("EndDate", endDate);

                da.Fill(dt);
            }

            return dt;
        }

        // PRINT
        public IActionResult Print(string type, int year, int serial, int branchNo)
        {
            DataSet ds = GetVoucherDetails(type, year, serial, branchNo);
            if (ds == null || ds.Tables[0].Rows.Count == 0) return NotFound();

            return View("Print", ds);
        }

        // PRINT PREVIEW
        public IActionResult PrintPreview(string type, int year, int serial, int branchNo)
        {
            DataSet ds = GetVoucherDetails(type, year, serial, branchNo);
            if (ds == null || ds.Tables[0].Rows.Count == 0) return NotFound();

            return View("PrintPreview", ds);
        }

        private DataSet GetVoucherDetails(string type, int year, int serial, int branchNo)
        {
            DataSet ds = new DataSet();

            using (var conn = new OracleConnection(_connOrion))
            {
                conn.Open();

                string headerSql = @"
                    SELECT *
                    FROM ORION.IN_VCHHDR_TRANS
                    WHERE VCHT_TYPE = :Type
                    AND VCHT_YEAR = :Year
                    AND VCHT_SERIAL = :Serial
                    AND VCHT_BRANCHNO = :BranchNo";

                using (var headerCmd = new OracleCommand(headerSql, conn))
                {
                    headerCmd.Parameters.Add("Type", type);
                    headerCmd.Parameters.Add("Year", year);
                    headerCmd.Parameters.Add("Serial", serial);
                    headerCmd.Parameters.Add("BranchNo", branchNo);

                    new OracleDataAdapter(headerCmd).Fill(ds, "Header");
                }

                string detailSql = @"
                    SELECT D.*, I.ITM_NAME
                    FROM ORION.IN_VCHDTL_TRANS D
                    LEFT JOIN ORION.IN_ITEMS I ON D.VDTT_ITMCODE = I.ITM_CODE
                    WHERE D.VDTT_TYPE = :Type
                    AND D.VDTT_YEAR = :Year
                    AND D.VDTT_NUMBER = :Serial
                    AND D.VDTT_BRANCHNO = :BranchNo";

                using (var detailCmd = new OracleCommand(detailSql, conn))
                {
                    detailCmd.Parameters.Add("Type", type);
                    detailCmd.Parameters.Add("Year", year);
                    detailCmd.Parameters.Add("Serial", serial);
                    detailCmd.Parameters.Add("BranchNo", branchNo);

                    new OracleDataAdapter(detailCmd).Fill(ds, "Items");
                }

                // update print count
                string updateSql = @"
                    UPDATE ORION.IN_VCHHDR_TRANS 
                    SET VCHT_PRINT_COUNT = NVL(VCHT_PRINT_COUNT, 0) + 1,
                        VCHT_PRINTED = 1
                    WHERE VCHT_TYPE = :Type
                    AND VCHT_YEAR = :Year
                    AND VCHT_SERIAL = :Serial
                    AND VCHT_BRANCHNO = :BranchNo";

                using (var updateCmd = new OracleCommand(updateSql, conn))
                {
                    updateCmd.Parameters.Add("Type", type);
                    updateCmd.Parameters.Add("Year", year);
                    updateCmd.Parameters.Add("Serial", serial);
                    updateCmd.Parameters.Add("BranchNo", branchNo);

                    updateCmd.ExecuteNonQuery();
                }
            }

            return ds;
        }


    }
}