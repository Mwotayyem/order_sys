namespace MCE_Electronic_Orders.Controllers
{
    using MCE_Electronic_Orders.Models;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.Extensions.Configuration;
    using Oracle.ManagedDataAccess.Client;
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Linq;
    using System.Threading.Tasks;
    using static MCE_Electronic_Orders.Controllers.ItemData;

    public class SupplierController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly UserManager<AppUser> _userManager;

        public SupplierController(IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _configuration = configuration;
            _userManager = userManager;
        }


        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection");
        }

        public async Task<IActionResult> Index()
        {
            var suppliers = new List<SupplierViewModel>();
            var markets = new List<MarketViewModel>();
            var stores = new List<StoreViewModel>();

            using (var conn = new OracleConnection(GetConnectionString()))
            {
                await conn.OpenAsync();

                // الشركات
                var supplierQuery = @"
                    SELECT DISTINCT COMP_CODE SYS_MINOR, COMP_NAME SYS_DESC
                    FROM COMMDIV.AGREEMENTS, COMMDIV.AGREEMENT_ITEMS, COMMDIV.ITEMS, COMMDIV.COMPANIES
                    WHERE AGREEMENTS.AGRMNT_NO = AGREEMENT_ITEMS.AGRMNT_NO
                    AND AGREEMENT_ITEMS.ITEM_CODE = ITEMS.ITEM_CODE
                    AND AGREEMENTS.AGRMNT_COMP_CODE = COMPANIES.COMP_CODE
                    AND AGRMNT_END_DATE + 1 >= SYSDATE
                    AND SUBSTR(AGREEMENTS.AGRMNT_NO,1,4)||SUBSTR(AGREEMENTS.AGRMNT_NO,8,3) IN (
                        SELECT SUBSTR(AGR_NO,1,4)||SUBSTR(AGR_NO,8,3) FROM BRANCHES.AMANAT_AGREEMENTS
                    )
                    AND AGR_AMANAT_FLAG = 1
                    AND AGREEMENTS.STATUS = 1
                    GROUP BY COMP_CODE, COMP_NAME, AGRMNT_END_DATE";

                using (var cmd = new OracleCommand(supplierQuery, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        suppliers.Add(new SupplierViewModel
                        {
                            SysMinor = Convert.ToInt32(reader["SYS_MINOR"]),
                            SysDesc = reader["SYS_DESC"].ToString()
                        });
                    }
                }

                // الأسواق
                var marketQuery = @"
                    SELECT STORE_CODE, MARKET_NAME
                    FROM ALL_MCE.TBL_MARKETS@warehouse
                    WHERE region_id IS NOT NULL AND ACTIVE_FLAG = 1
                    ORDER BY MARKET_NAME";

                using (var cmd = new OracleCommand(marketQuery, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        markets.Add(new MarketViewModel
                        {
                            StoreCode = reader["STORE_CODE"].ToString(),
                            MarketName = reader["MARKET_NAME"].ToString()
                        });
                    }
                }

                // المستودعات
                var storeQuery = @"
                    SELECT DISTINCT MSS_STORE AS STORE_CODE, MSS_STORE AS STORE_NAME
                    FROM ARMYINV.MASTER_STORE
                    WHERE MSS_STORE IS NOT NULL
                    ORDER BY MSS_STORE";

                using (var cmd = new OracleCommand(storeQuery, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        stores.Add(new StoreViewModel
                        {
                            StoreCode = reader["STORE_CODE"].ToString(),
                            StoreName = reader["STORE_NAME"].ToString()
                        });
                    }
                }
            }

            var model = new MainViewModel
            {
                Suppliers = suppliers,
                Markets = markets,
                Stores = stores
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> LoadItems(int supplierId, string storeNo, string marketNo)
        {
            try
            {
                Console.WriteLine($"SupplierId: {supplierId}, StoreNo: {storeNo}, MarketNo: {marketNo}");
                var items = new List<ItemViewModel>();

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    // الاستعلام الموحد من الكود المقدم
                    var itemQuery = @"
                    WITH supplier_items AS (
                        SELECT DISTINCT sf.SYS_MINOR AS ITEM_CODE, sf.SYS_DESC AS ITEM_NAME
                        FROM ARMYGEN.SYSTEMF sf
                        WHERE sf.SYS_MAJOR = 100
                          AND sf.SYS_MINOR IN (
                              SELECT DISTINCT rf1.RF1_STNO
                              FROM ARMYINV.REQ_FOLLOW1 rf1
                              INNER JOIN ARMYINV.MASTER_REQ mr ON mr.REQ_LINKNO = rf1.RF1_LINKNO
                              WHERE mr.REQ_ENDATE >= SYSDATE
                                AND mr.REQ_SUPPLIER = :SUPPLIER_NO
                                AND SUBSTR(rf1.RF1_LINKNO,1,4)||SUBSTR(rf1.RF1_LINKNO,8,3) IN (
                                    SELECT SUBSTR(AGR_NO,1,4)||SUBSTR(AGR_NO,8,3)
                                    FROM BRANCHES.AMANAT_AGREEMENTS
                                )
                          )
                    ),
                    item_barcode_check AS (
                        SELECT DISTINCT ibc.ITEM_NO, si.ITEM_CODE, si.ITEM_NAME
                        FROM VOUCHER.ITEM_BARCODE ibc
                        INNER JOIN supplier_items si ON (ibc.ITEM_BAR = si.ITEM_CODE OR ibc.ITEM_NO = si.ITEM_CODE)
                    ),
                    agreements_data AS (
                        SELECT DISTINCT 
                            si.ITEM_CODE,
                            i.SHORT_NAME AS SYS_DESC,
                            MAX(ag.AGRMNT_NO) AS AGRMNT_NO
                        FROM supplier_items si
                        INNER JOIN COMMDIV.AGREEMENT_ITEMS ai ON ai.ITEM_CODE = si.ITEM_CODE
                        INNER JOIN COMMDIV.AGREEMENTS ag ON ag.AGRMNT_NO = ai.AGRMNT_NO
                        INNER JOIN COMMDIV.ITEMS i ON i.ITEM_CODE = ai.ITEM_CODE
                        WHERE ag.AGRMNT_COMP_CODE = :SUPPLIER_NO
                          AND (ag.AGRMNT_END_DATE + 1) >= SYSDATE
                          AND ag.STATUS = 1
                        GROUP BY si.ITEM_CODE, i.SHORT_NAME
                    ),
                    master_store_data AS (
                        SELECT DISTINCT
                            si.ITEM_CODE,
                            ms.MSS_CQTY, 
                            ms.MSS_PRICE, 
                            ms.MSS_STORE, 
                            ms.MSS_EXDATE, 
                            ms.MSS_CAP, 
                            ms.MSS_UI
                        FROM supplier_items si
                        INNER JOIN ARMYINV.MASTER_STORE ms ON ms.MSS_STNO = si.ITEM_CODE
                        WHERE ms.MSS_STORE = :STORE_NO
                          AND ms.MSS_STNO <> '11033778'
                          AND NVL(ms.MSS_CQTY, 0) >= 0
                          AND NVL(UPPER(ms.MSS_STOP), 0) <> 'S'
                    ),
                    store_details AS (
                        SELECT DISTINCT
                            si.ITEM_CODE,
                            ms.MSS_STOP,
                            ms.MSS_PRICE AS AQABA_PRICE,
                            ms.MSS_CQTY,
                            ROW_NUMBER() OVER (PARTITION BY si.ITEM_CODE ORDER BY ms.MSS_STOP DESC) as rn
                        FROM supplier_items si
                        INNER JOIN ARMYINV.MASTER_STORE ms ON ms.MSS_STNO = si.ITEM_CODE
                        WHERE ms.MSS_STORE = :STORE_NO
                    ),
                    agreement_end_date AS (
                        SELECT DISTINCT
                            si.ITEM_CODE,
                            mr.REQ_ENDATE
                        FROM supplier_items si
                        INNER JOIN (
                            SELECT 
                                rf1.RF1_STNO,
                                MAX(rf1.RF1_LINKNO) AS MAX_LINKNO
                            FROM ARMYINV.REQ_FOLLOW1 rf1
                            GROUP BY rf1.RF1_STNO
                        ) max_req ON max_req.RF1_STNO = si.ITEM_CODE
                        INNER JOIN ARMYINV.MASTER_REQ mr ON mr.REQ_LINKNO = max_req.MAX_LINKNO
                        WHERE TO_CHAR(mr.REQ_ENDATE, 'YYYYMMDD') >= TO_CHAR(SYSDATE, 'YYYYMMDD')
                    ),
                    moh_data AS (
                        SELECT DISTINCT
                            si.ITEM_CODE,
                            NVL(MAX(TO_CHAR(moh.J_EXDATE, 'DD-MM-YYYY')), TO_CHAR(SYSDATE, 'DD-MM-YYYY')) AS MOH_DATE,
                            NVL(MAX(moh.J_NNN), 0) AS JNN
                        FROM supplier_items si
                        INNER JOIN agreements_data ad ON ad.ITEM_CODE = si.ITEM_CODE
                        INNER JOIN JEHADJ.MOH moh ON moh.SYS_MINOR = si.ITEM_CODE
                        WHERE TO_CHAR(moh.J_EXDATE, 'YYYYMMDD') >= TO_CHAR(SYSDATE, 'YYYYMMDD')
                          AND moh.J_LINLKNO = ad.AGRMNT_NO
                        GROUP BY si.ITEM_CODE
                    ),
                    supplier_check AS (
                        SELECT DISTINCT
                            si.ITEM_CODE,
                            mr.REQ_SUPPLIER
                        FROM supplier_items si
                        INNER JOIN (
                            SELECT 
                                rf1.RF1_STNO,
                                MAX(mr.REQ_ENDATE) AS MAX_ENDATE
                            FROM ARMYINV.REQ_FOLLOW1 rf1
                            INNER JOIN ARMYINV.MASTER_REQ mr ON mr.REQ_LINKNO = rf1.RF1_LINKNO
                            WHERE rf1.RF1_FLAG IS NULL
                            GROUP BY rf1.RF1_STNO
                        ) max_dates ON max_dates.RF1_STNO = si.ITEM_CODE
                        INNER JOIN ARMYINV.REQ_FOLLOW1 rf1 ON rf1.RF1_STNO = si.ITEM_CODE
                        INNER JOIN ARMYINV.MASTER_REQ mr ON mr.REQ_LINKNO = rf1.RF1_LINKNO
                        WHERE mr.REQ_ENDATE = max_dates.MAX_ENDATE
                          AND mr.REQ_SUPPLIER = :SUPPLIER_NO
                          AND rf1.RF1_FLAG IS NULL
                    ),
                    hist_voucher_check AS (
                        SELECT DISTINCT
                            si.ITEM_CODE
                        FROM supplier_items si
                        INNER JOIN ARMYINV.HIST_TRAN ht ON ht.HIS_STNO = si.ITEM_CODE
                        WHERE ht.HIS_UNIT = :MARKET_NO
                          AND TO_CHAR(ht.HIS_ENTER_DATE, 'YYYY') = TO_CHAR(SYSDATE, 'YYYY')
                    ),
                    special_item_store AS (
                        SELECT DISTINCT
                            '11033778' AS ITEM_CODE,
                            ms.MSS_CQTY, 
                            ms.MSS_PRICE, 
                            ms.MSS_STORE, 
                            ms.MSS_EXDATE, 
                            ms.MSS_CAP, 
                            ms.MSS_UI
                        FROM ARMYINV.MASTER_STORE ms
                        WHERE ms.MSS_STNO = '11033778'
                          AND ms.MSS_STORE = :STORE_NO
                          AND NVL(ms.MSS_CQTY, 0) >= 0
                          AND NVL(UPPER(ms.MSS_STOP), 0) <> 'S'
                    )
                    SELECT DISTINCT
                        si.ITEM_CODE,
                        si.ITEM_NAME,
                        ibc.ITEM_NO AS BARCODE_ITEM_NO,
                        ad.SYS_DESC AS AGREEMENT_DESC,
                        ad.AGRMNT_NO,
                        CASE 
                            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_CQTY
                            ELSE sis.MSS_CQTY
                        END AS TRN_BQTY,
                        CASE 
                            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_PRICE
                            ELSE sis.MSS_PRICE
                        END AS ITEM_SALE_PRICE,
                        CASE 
                            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_STORE
                            ELSE sis.MSS_STORE
                        END AS TRN_STORE,
                        CASE 
                            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_EXDATE
                            ELSE sis.MSS_EXDATE
                        END AS TRN_EXDATE,
                        CASE 
                            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_CAP
                            ELSE sis.MSS_CAP
                        END AS TRN_CAP,
                        CASE 
                            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_UI
                            ELSE sis.MSS_UI
                        END AS TRN_SUPPLIER,
                        sd.MSS_STOP,
                        sd.AQABA_PRICE AS ITEM_AQABA_PRICE,
                        aed.REQ_ENDATE,
                        md.MOH_DATE,
                        md.JNN,
                        sc.REQ_SUPPLIER,
                        CASE 
                            WHEN si.ITEM_CODE = '11033778' THEN 'مادة خاصة'
                            ELSE 'مادة عادية'
                        END AS ITEM_TYPE
                    FROM supplier_items si
                    INNER JOIN agreements_data ad ON ad.ITEM_CODE = si.ITEM_CODE
                    INNER JOIN agreement_end_date aed ON aed.ITEM_CODE = si.ITEM_CODE
                    INNER JOIN moh_data md ON md.ITEM_CODE = si.ITEM_CODE
                    INNER JOIN supplier_check sc ON sc.ITEM_CODE = si.ITEM_CODE
                    LEFT JOIN item_barcode_check ibc ON ibc.ITEM_CODE = si.ITEM_CODE
                    LEFT JOIN master_store_data msd ON msd.ITEM_CODE = si.ITEM_CODE
                    LEFT JOIN store_details sd ON sd.ITEM_CODE = si.ITEM_CODE AND sd.rn = 1
                    LEFT JOIN hist_voucher_check hvc ON hvc.ITEM_CODE = si.ITEM_CODE
                    LEFT JOIN special_item_store sis ON sis.ITEM_CODE = si.ITEM_CODE
                    WHERE (
                        (si.ITEM_CODE <> '11033778' AND msd.MSS_CQTY IS NOT NULL) OR
                        (si.ITEM_CODE = '11033778' AND sis.MSS_CQTY IS NOT NULL)
                    )
                    ORDER BY si.ITEM_CODE";

                    using (var cmd = new OracleCommand(itemQuery, conn))
                    {
                        cmd.BindByName = true; // هذا مهم جداً

                        cmd.Parameters.Add(new OracleParameter("SUPPLIER_NO", OracleDbType.Int32) { Value = supplierId });
                        cmd.Parameters.Add(new OracleParameter("STORE_NO", OracleDbType.Varchar2) { Value = storeNo });
                        cmd.Parameters.Add(new OracleParameter("MARKET_NO", OracleDbType.Varchar2) { Value = marketNo });

                        Console.WriteLine("Executing query...");
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            Console.WriteLine("Query executed, reading results...");
                            while (await reader.ReadAsync())
                            {
                                items.Add(new ItemViewModel
                                {
                                    ItemCode = reader["ITEM_CODE"]?.ToString() ?? string.Empty,
                                    ItemName = reader["ITEM_NAME"]?.ToString() ?? string.Empty,
                                    AgreementDesc = reader["AGREEMENT_DESC"]?.ToString() ?? string.Empty,
                                    AgreementNo = reader["AGRMNT_NO"]?.ToString() ?? string.Empty,

                                    // تحويل آمن للأرقام العشرية
                                    TrnBqty = GetSafeDecimal(reader["TRN_BQTY"]),
                                    ItemSalePrice = GetSafeDecimal(reader["ITEM_SALE_PRICE"]),
                                    TrnCap = GetSafeDecimal(reader["TRN_CAP"]),
                                    ItemAqabaPrice = GetSafeDecimal(reader["ITEM_AQABA_PRICE"]),
                                    Jnn = GetSafeDecimal(reader["JNN"]),

                                    TrnStore = reader["TRN_STORE"]?.ToString() ?? string.Empty,

                                    // تحويل آمن للتواريخ
                                    TrnExdate = GetSafeDateTime(reader["TRN_EXDATE"]),
                                    ReqEndate = GetSafeDateTime(reader["REQ_ENDATE"]),

                                    TrnSupplier = reader["TRN_SUPPLIER"]?.ToString() ?? string.Empty,
                                    MssStop = reader["MSS_STOP"]?.ToString() ?? string.Empty,
                                    MohDate = reader["MOH_DATE"]?.ToString() ?? string.Empty,
                                    ItemType = reader["ITEM_TYPE"]?.ToString() ?? string.Empty
                                });
                            }
                        }
                    }
                }

                var model = new ItemsViewModel
                {
                    Items = items,
                    SupplierId = supplierId,
                    StoreNo = storeNo,
                    MarketNo = marketNo
                };
                return PartialView("_ItemsPartial", model);
            }
            catch (OracleException ex)
            {
                Console.WriteLine($"Oracle Error: {ex.Message}");
                Console.WriteLine($"Error Code: {ex.ErrorCode}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                return PartialView("_ErrorPartial", $"Oracle Error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"General Error: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                return PartialView("_ErrorPartial", $"General Error: {ex.Message}");
            }
        }
        [HttpPost]
        public async Task<JsonResult> ValidateQuantity(string itemCode, decimal quantity, string supplierNo, string storeNo, string marketNo, string trnExdate)
        {
            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    // المتغيرات المطلوبة
                    decimal availableQty = 0;
                    decimal trnCap = 0;
                    decimal itemSalePrice = 0;
                    decimal itemAqabaPrice = 0;

                    // التحقق من السوق (العقبة أم لا)
                    bool isAqabaMarket = marketNo == "507";

                    // فحص إذا كانت الكمية فارغة أو صفر
                    if (quantity <= 0)
                    {
                        return Json(new
                        {
                            isValid = false,
                            message = "يجب ادخال الكمية",
                            errorType = "quantity_required",
                            clearFields = false
                        });
                    }

                    // تحويل التاريخ بطريقة آمنة
                    DateTime expiryDate;
                    if (!DateTime.TryParse(trnExdate, out expiryDate))
                    {
                        return Json(new
                        {
                            isValid = false,
                            message = "تاريخ الانتهاء غير صحيح",
                            errorType = "invalid_date",
                            clearFields = false
                        });
                    }

                    // استعلام محسن للمخزون مع معالجة أفضل للتاريخ
                    var stockQuery = @"
                SELECT MSS_CQTY, NVL(MSS_CAP, 0) as MSS_CAP
                FROM ARMYINV.MASTER_STORE
                WHERE MSS_STNO = :itemCode
                  AND TRUNC(MSS_EXDATE) = TRUNC(:trnExdate)
                  AND MSS_STORE = :storeNo";

                    using (var cmd = new OracleCommand(stockQuery, conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("itemCode", OracleDbType.Varchar2) { Value = itemCode });
                        cmd.Parameters.Add(new OracleParameter("trnExdate", OracleDbType.Date) { Value = expiryDate });
                        cmd.Parameters.Add(new OracleParameter("storeNo", OracleDbType.Varchar2) { Value = storeNo });

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                availableQty = reader["MSS_CQTY"] != DBNull.Value ? Convert.ToDecimal(reader["MSS_CQTY"]) : 0;
                                trnCap = reader["MSS_CAP"] != DBNull.Value ? Convert.ToDecimal(reader["MSS_CAP"]) : 0;
                            }
                        }
                    }

                    // فحص الكمية المتاحة
                    if (quantity > availableQty || availableQty == 0)
                    {
                        return Json(new
                        {
                            isValid = false,
                            message = "الكمية المصروفة تساوي صفر أو لا يوجد رصيد يكفي",
                            errorType = "insufficient_stock",
                            availableQty = availableQty,
                            clearFields = false
                        });
                    }

                    // فحص الكرتونة
                    if (trnCap == 0)
                    {
                        return Json(new
                        {
                            isValid = false,
                            message = "لا يوجد كرتونة للمادة",
                            errorType = "no_carton",
                            clearFields = true
                        });
                    }

                    // فحص الكمية مقابل الكرتونة
                    if (quantity < trnCap && trnCap < 9999)
                    {
                        return Json(new
                        {
                            isValid = false,
                            message = "الكمية أقل من الكرتونة المطلوبة",
                            needsConfirmation = true,
                            errorType = "quantity_less_than_carton",
                            trnCap = trnCap,
                            quantity = quantity,
                            clearFields = false
                        });
                    }

                    // حساب عدد الكراتين
                    decimal capCount = 0;
                    string capValue = "0000";

                    if (trnCap < 9999)
                    {
                        capCount = Math.Floor(quantity / trnCap);
                        capValue = capCount.ToString("0000");
                    }
                    else
                    {
                        capCount = 0;
                        capValue = "0000";
                    }

                    // حساب المجموع حسب السوق
                    decimal currentPrice = isAqabaMarket ? itemAqabaPrice : itemSalePrice;
                    decimal totalAmount = quantity * currentPrice;

                    return Json(new
                    {
                        isValid = true,
                        message = "تم التحقق من الكمية بنجاح",
                        capCount = capCount,
                        capValue = capValue,
                        availableQty = availableQty,
                        trnCap = trnCap,
                        totalAmount = totalAmount,
                        clearFields = false
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    isValid = false,
                    message = "خطأ في النظام: " + ex.Message,
                    errorType = "system_error",
                    clearFields = false
                });
            }
        }
        private static decimal GetSafeDecimal(object value)
        {
            if (value == null || value == DBNull.Value)
                return 0;

            if (decimal.TryParse(value.ToString(), out decimal result))
                return result;

            return 0;
        }

        private static DateTime GetSafeDateTime(object value)
        {
            if (value == null || value == DBNull.Value)
                return DateTime.MinValue;

            if (DateTime.TryParse(value.ToString(), out DateTime result))
                return result;

            return DateTime.MinValue;
        }



        [HttpPost]
        [HttpPost]
        public async Task<JsonResult> SaveReceipt([FromBody] SaveReceiptRequest request)
        {
            var items = request.Items;
            var supplierId = request.SupplierId;
            var storeNo = request.StoreNo;
            var marketNo = request.MarketNo;
            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // الحصول على رقم الوصل الجديد
                            string receiptNo = "";
                            var receiptNoQuery = @"
                        SELECT TO_CHAR(SYSDATE,'YY')||'-'||LPAD(:marketNo,4,'0')||'-'||LPAD(SERIAL+1,6,'0') as RECEIPT_NO
                        FROM BRANCHES.RECIPT_SERIALS
                        WHERE MARKET_NO = :marketNo";

                            using (var cmd = new OracleCommand(receiptNoQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add(new OracleParameter("marketNo", marketNo));

                                var result = await cmd.ExecuteScalarAsync();
                                if (result != null)
                                {
                                    receiptNo = result.ToString();
                                }
                                else
                                {
                                    throw new Exception("لم يتم العثور على رقم تسلسلي للسوق");
                                }
                            }

                            // الحصول على R_ID الجديد
                            long rId = 0;
                            var rIdQuery = "SELECT BRANCHES.RECIPT_MASTER_SEQ.nextval FROM dual";

                            using (var cmd = new OracleCommand(rIdQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                var result = await cmd.ExecuteScalarAsync();
                                rId = Convert.ToInt64(result);
                            }

                            // إدراج البيانات في جدول RECIPTS_MASTER
                            var masterInsertQuery = @"
                        INSERT INTO BRANCHES.RECIPTS_MASTER 
                        (RECIPT_NO, SUPPLIER_NO, ENT_DATE, RECIPT_FLAG, NUM_OF_PRINT, PRINT_DATE, R_ID)
                        VALUES 
                        (:receiptNo, :supplierNo, SYSDATE, 0, 0, NULL, :rId)";

                            using (var cmd = new OracleCommand(masterInsertQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add(new OracleParameter("receiptNo", receiptNo));
                                cmd.Parameters.Add(new OracleParameter("supplierNo", supplierId));
                                cmd.Parameters.Add(new OracleParameter("rId", rId));

                                await cmd.ExecuteNonQueryAsync();
                            }

                            // إدراج البيانات في جدول RECIPTS_DTL لكل مادة
                            var detailInsertQuery = @"
                        INSERT INTO BRANCHES.RECIPTS_DTL 
                        (RECIPT_NO, ITEM_CODE, ITEM_QTY, ITEM_SALE_PRICE, ITEM_AQABA_PRICE, R_ID)
                        VALUES 
                        (:receiptNo, :itemCode, :itemQty, :itemSalePrice, :itemAqabaPrice, :rId)";

                            foreach (var item in items)
                            {
                                using (var cmd = new OracleCommand(detailInsertQuery, conn))
                                {
                                    cmd.Transaction = transaction;
                                    cmd.Parameters.Add(new OracleParameter("receiptNo", receiptNo));
                                    cmd.Parameters.Add(new OracleParameter("itemCode", item.ItemCode));
                                    cmd.Parameters.Add(new OracleParameter("itemQty", item.Quantity));
                                    cmd.Parameters.Add(new OracleParameter("itemSalePrice", item.Price));
                                    cmd.Parameters.Add(new OracleParameter("itemAqabaPrice", item.AqabaPrice));
                                    cmd.Parameters.Add(new OracleParameter("rId", rId));

                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }

                            // تحديث رقم التسلسل في جدول RECIPT_SERIALS
                            var updateSerialQuery = @"
                        UPDATE BRANCHES.RECIPT_SERIALS 
                        SET SERIAL = SERIAL + 1 
                        WHERE MARKET_NO = :marketNo";

                            using (var cmd = new OracleCommand(updateSerialQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add(new OracleParameter("marketNo", marketNo));
                                await cmd.ExecuteNonQueryAsync();
                            }

                            // تأكيد المعاملة
                            transaction.Commit();

                            return Json(new
                            {
                                success = true,
                                message = "تم حفظ الوصل بنجاح",
                                receiptNo = receiptNo,
                                rId = rId
                            });
                        }
                        catch (Exception)
                        {
                            // التراجع عن المعاملة في حالة الخطأ
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "خطأ في حفظ الوصل: " + ex.Message
                });
            }
        }
        [HttpPost]
        public IActionResult SearchReceipt(string last4Digits, string marketCode)
        {
            List<ReceiptItem> results = new List<ReceiptItem>();
            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    conn.Open();

                    // تكوين السنة الحالية
                    string currentYear = DateTime.Now.ToString("yy");

                    // التحقق من وجود آخر 4 أرقام
                    bool hasLast4Digits = !string.IsNullOrWhiteSpace(last4Digits);

                    if (hasLast4Digits)
                    {
                        // البحث عن وصل محدد (الكود الأصلي)
                        string fullReceiptNo = $"{currentYear}-{marketCode.PadLeft(4, '0')}-{last4Digits.PadLeft(6, '0')}";

                        // التأكد من وجود الوصل في RECIPTS_MASTER
                        using (var checkCmd = conn.CreateCommand())
                        {
                            checkCmd.CommandText = @"
                        SELECT 1 
                        FROM BRANCHES.RECIPTS_MASTER
                        WHERE RECIPT_NO = :receiptNo
                          AND RECIPT_FLAG <> 2";
                            checkCmd.Parameters.Add(new OracleParameter("receiptNo", OracleDbType.Varchar2) { Value = fullReceiptNo });

                            var exists = checkCmd.ExecuteScalar();
                            if (exists == null)
                            {
                                // لم يتم العثور على الوصل
                                return PartialView("_ReceiptItemsPartial", results);
                            }
                        }

                        // جلب تفاصيل الوصل المحدد من RECIPTS_DTL
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = @"
                        SELECT RECIPT_NO, ITEM_CODE, ITEM_QTY, ITEM_SALE_PRICE, ITEM_AQABA_PRICE
                        FROM BRANCHES.RECIPTS_DTL
                        WHERE RECIPT_NO = :receiptNo";
                            cmd.Parameters.Add(new OracleParameter("receiptNo", OracleDbType.Varchar2) { Value = fullReceiptNo });

                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    results.Add(new ReceiptItem
                                    {
                                        ReciptNo = reader["RECIPT_NO"]?.ToString() ?? "",
                                        ItemCode = reader["ITEM_CODE"]?.ToString() ?? "",
                                        ItemQty = reader["ITEM_QTY"] != DBNull.Value ? Convert.ToInt32(reader["ITEM_QTY"]) : 0,
                                        SalePrice = reader["ITEM_SALE_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_SALE_PRICE"]) : 0,
                                        AqabaPrice = reader["ITEM_AQABA_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_AQABA_PRICE"]) : 0
                                    });
                                }
                            }
                        }
                    }
                    else
                    {
                        // البحث عن جميع الوصولات للسوق المحدد
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = @"
                       SELECT d.RECIPT_NO, d.ITEM_CODE, d.ITEM_QTY, d.ITEM_SALE_PRICE, d.ITEM_AQABA_PRICE
                        FROM BRANCHES.RECIPTS_DTL d
                        INNER JOIN BRANCHES.RECIPTS_MASTER m ON d.RECIPT_NO = m.RECIPT_NO
                        WHERE m.RECIPT_NO LIKE :pattern
                          AND m.RECIPT_FLAG <> 2
                        ORDER BY d.RECIPT_NO DESC
                        FETCH FIRST 100 ROWS ONLY
                        ";

                            string pattern = $"{currentYear}-{marketCode.PadLeft(4, '0')}-%";
                            cmd.Parameters.Add(new OracleParameter("pattern", OracleDbType.Varchar2) { Value = pattern });

                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    results.Add(new ReceiptItem
                                    {
                                        ReciptNo = reader["RECIPT_NO"]?.ToString() ?? "",
                                        ItemCode = reader["ITEM_CODE"]?.ToString() ?? "",
                                        ItemQty = reader["ITEM_QTY"] != DBNull.Value ? Convert.ToInt32(reader["ITEM_QTY"]) : 0,
                                        SalePrice = reader["ITEM_SALE_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_SALE_PRICE"]) : 0,
                                        AqabaPrice = reader["ITEM_AQABA_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_AQABA_PRICE"]) : 0
                                    });
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // يمكنك إضافة معالجة للأخطاء هنا
                // مثل تسجيل الخطأ أو إرجاع رسالة خطأ
            }

            return PartialView("_ReceiptItemsPartial", results);
        }
        [HttpPost]
        public IActionResult UpdateQty(string itemCode, int newQty, string fullReceiptNo)
        {
            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    conn.Open();

                    // التحقق من VOUCHER_DATE أولاً
                    var checkCmd = conn.CreateCommand();
                    checkCmd.CommandText = @"
                SELECT VOUCHER_DATE 
                FROM BRANCHES.RECIPTS_MASTER
                WHERE RECIPT_NO = :fullReceiptNo ";
                    checkCmd.Parameters.Add(new OracleParameter("fullReceiptNo", fullReceiptNo));

                    var voucherDate = checkCmd.ExecuteScalar();

                    if (voucherDate != null && voucherDate != DBNull.Value)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "لا يمكن تعديل هذا الوصل - تم تحويله إلى فاتورة"
                        });
                    }

                    // تحديث الكمية فقط للمادة المطلوبة
                    var updateCmd = conn.CreateCommand();
                    updateCmd.CommandText = @"
                UPDATE BRANCHES.RECIPTS_DTL
                SET ITEM_QTY = :newQty
                WHERE RECIPT_NO = :fullReceiptNo AND ITEM_CODE = :itemCode";
                    updateCmd.Parameters.Add(new OracleParameter("newQty", newQty));
                    updateCmd.Parameters.Add(new OracleParameter("fullReceiptNo", fullReceiptNo));
                    updateCmd.Parameters.Add(new OracleParameter("itemCode", itemCode));

                    int rowsAffected = updateCmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        return Json(new { success = true, message = "تم حفظ الكمية بنجاح" });
                    }
                    else
                    {
                        return Json(new { success = false, message = "لم يتم العثور على السطر لتحديثه" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء حفظ الكمية" });
            }
        }

        // إضافة هذه الـ Actions إلى SupplierController الموجود

        [HttpPost]
        public async Task<IActionResult> PrintReceipt(string receiptNo, string marketCode, string storeNo)
        {
            try
            {
                // إضافة تسجيل للتشخيص
                Console.WriteLine($"PrintReceipt called with: receiptNo={receiptNo}, marketCode={marketCode}, storeNo={storeNo}");

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    // بناء رقم الوصل الكامل مسبقاً
                    string currentYear = DateTime.Now.ToString("yy");
                    string fullReceiptNo = $"{currentYear}-{marketCode.PadLeft(4, '0')}-{receiptNo.PadLeft(6, '0')}";

                    Console.WriteLine($"Full receipt number: {fullReceiptNo}");

                    // استعلام محسن لجلب جميع البيانات المطلوبة
                    var query = @"
SELECT rm.RECIPT_NO, 
       rm.SUPPLIER_NO, 
       rm.ent_DATE, 
       rm.NUM_OF_PRINT,
       c.COMP_NAME,
       ARMYGEN.GETDESC1(120, :marketCode) AS MARKET_NAME,
       ARMYGEN.GETDESC1(100, RD.ITEM_CODE) AS ITEM_NAME, 
       RD.ITEM_CODE,
       RD.ITEM_QTY,
       RD.ITEM_SALE_PRICE,
       RD.ITEM_AQABA_PRICE,
       ROW_NUMBER() OVER (ORDER BY RD.ITEM_CODE) as ROW_NUM
FROM BRANCHES.RECIPTS_MASTER rm
JOIN COMMDIV.COMPANIES c ON rm.SUPPLIER_NO = c.COMP_CODE
JOIN BRANCHES.RECIPTS_DTL RD ON rm.RECIPT_NO = RD.RECIPT_NO
WHERE rm.RECIPT_NO = :fullReceiptNo
AND rm.RECIPT_FLAG <> 2
ORDER BY RD.ITEM_CODE";

                    var printData = new PrintReceiptViewModel();
                    printData.Items = new List<PrintReceiptItem>();
                    decimal totalAmount = 0;
                    bool dataFound = false;
                    int currentPrintCount = 0;

                    using (var cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("marketCode", OracleDbType.Varchar2) { Value = marketCode });
                        cmd.Parameters.Add(new OracleParameter("fullReceiptNo", OracleDbType.Varchar2) { Value = fullReceiptNo });

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                if (!dataFound)
                                {
                                    printData.ReceiptNo = reader["RECIPT_NO"]?.ToString() ?? "";
                                    printData.CompanyName = reader["COMP_NAME"]?.ToString() ?? "";
                                    printData.MarketName = reader["MARKET_NAME"]?.ToString() ?? "";
                                    printData.SupplierNo = reader["SUPPLIER_NO"]?.ToString() ?? "";
                                    printData.ReceiptDate = reader["ent_DATE"] != DBNull.Value ?
                                        Convert.ToDateTime(reader["ent_DATE"]) : DateTime.Now;
                                    printData.PrintDate = DateTime.Now;
                                    printData.DocumentNo = printData.ReceiptNo;
                                    printData.PageNumber = "690";
                                    printData.StoreNo = storeNo;

                                    // الحصول على عدد مرات الطباعة الحالي
                                    currentPrintCount = reader["NUM_OF_PRINT"] != DBNull.Value ?
                                        Convert.ToInt32(reader["NUM_OF_PRINT"]) : 0;

                                    dataFound = true;
                                }

                                var item = new PrintReceiptItem
                                {
                                    ItemCode = reader["ITEM_CODE"]?.ToString() ?? "",
                                    ItemName = reader["ITEM_NAME"]?.ToString() ?? "",
                                    Quantity = reader["ITEM_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_QTY"]) : 0,
                                    SalePrice = reader["ITEM_SALE_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_SALE_PRICE"]) : 0,
                                    AqabaPrice = reader["ITEM_AQABA_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_AQABA_PRICE"]) : 0,
                                    Unit = "1"
                                };

                                item.Total = item.Quantity * item.SalePrice;
                                totalAmount += item.Total;
                                printData.Items.Add(item);
                            }
                        }
                    }

                    if (!dataFound)
                    {
                        Console.WriteLine($"No data found for receipt: {fullReceiptNo}");
                        return PartialView("_ErrorPartial", "لم يتم العثور على وصل بالرقم المحدد");
                    }

                    printData.TotalAmount = totalAmount;

                    // تحديد نوع الرسالة بناءً على عدد مرات الطباعة
                    string alertMessage = "";
                    bool isRepeatPrint = currentPrintCount > 0;

                    // تحديث بيانات الطباعة
                    using (var updateCmd = conn.CreateCommand())
                    {
                        if (currentPrintCount > 0)
                        {
                            updateCmd.CommandText = @"
UPDATE BRANCHES.RECIPTS_MASTER 
SET NUM_OF_PRINT = :newPrintCount, PRINT_DATE = SYSDATE 
WHERE RECIPT_NO = :receiptNo";

                            updateCmd.Parameters.Add(new OracleParameter("newPrintCount", OracleDbType.Int32) { Value = currentPrintCount + 1 });
                            updateCmd.Parameters.Add(new OracleParameter("receiptNo", OracleDbType.Varchar2) { Value = fullReceiptNo });

                            // رسالة مع عدد مرات الطباعة
                            alertMessage = $"تنبيه: تم طباعة هذا الوصل {currentPrintCount + 1} مرة";
                        }
                        else
                        {
                            updateCmd.CommandText = @"
UPDATE BRANCHES.RECIPTS_MASTER 
SET RECIPT_FLAG = 1, NUM_OF_PRINT = 1, PRINT_DATE = SYSDATE 
WHERE RECIPT_NO = :receiptNo";

                            updateCmd.Parameters.Add(new OracleParameter("receiptNo", OracleDbType.Varchar2) { Value = fullReceiptNo });

                            alertMessage = "تم تحضير الوصل للطباعة بنجاح - الطباعة الأولى";
                        }

                        var rowsAffected = await updateCmd.ExecuteNonQueryAsync();
                        Console.WriteLine($"Update rows affected: {rowsAffected}");
                    }

                    // إضافة البيانات للـ ViewBag
                    ViewBag.AlertMessage = alertMessage;
                    ViewBag.IsRepeatPrint = isRepeatPrint;
                    ViewBag.PrintCount = currentPrintCount + 1;

                    // جلب اسم المستخدم الحالي
                    var user = await _userManager.GetUserAsync(User);
                    ViewBag.CurrentUser = user?.UserName ?? "غير معروف";

                    Console.WriteLine($"Returning print view with {printData.Items.Count} items");
                    return PartialView("_PrintReceiptPartial", printData);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"PrintReceipt Exception: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return PartialView("_ErrorPartial", $"خطأ في طباعة الوصل: {ex.Message}");
            }
        }








    }

    // ViewModels
    public class SupplierViewModel
    {
        public int SysMinor { get; set; }
        public string SysDesc { get; set; }
    }

    public class MarketViewModel
    {
        public string StoreCode { get; set; }
        public string MarketName { get; set; }
    }

    public class StoreViewModel
    {
        public string StoreCode { get; set; }
        public string StoreName { get; set; }
    }

    public class ItemViewModel
    {
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public string AgreementDesc { get; set; }
        public string AgreementNo { get; set; }
        public decimal TrnBqty { get; set; }
        public decimal ItemSalePrice { get; set; }
        public string TrnStore { get; set; }
        public DateTime TrnExdate { get; set; }
        public decimal TrnCap { get; set; }
        public string TrnSupplier { get; set; }
        public string MssStop { get; set; }
        public decimal ItemAqabaPrice { get; set; }
        public DateTime ReqEndate { get; set; }
        public string MohDate { get; set; }
        public decimal Jnn { get; set; }
        public string ItemType { get; set; }
    }

    public class ItemsViewModel
    {
        public List<ItemViewModel> Items { get; set; }
        public int SupplierId { get; set; }
        public string StoreNo { get; set; }
        public string MarketNo { get; set; }
    }

    public class MainViewModel
    {
        public List<SupplierViewModel> Suppliers { get; set; }
        public List<MarketViewModel> Markets { get; set; }
        public List<StoreViewModel> Stores { get; set; }
    }
    public class ItemData
    {
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public decimal Quantity { get; set; }
        public decimal Price { get; set; }        // ITEM_SALE_PRICE
        public decimal AqabaPrice { get; set; }   // ITEM_AQABA_PRICE
        public decimal Total { get; set; }
        public class SaveReceiptRequest
        {
            public List<ItemData> Items { get; set; }
            public int SupplierId { get; set; }
            public string StoreNo { get; set; }
            public string MarketNo { get; set; }
        }

    }
    public class PrintReceiptViewModel
    {
        public string ReceiptNo { get; set; }
        public string CompanyName { get; set; }
        public string MarketName { get; set; }
        public string SupplierNo { get; set; }
        public string DocumentNo { get; set; }
        public string PageNumber { get; set; }
        public DateTime ReceiptDate { get; set; }
        public DateTime PrintDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string StoreNo { get; set; } // إضافة رقم المستودع
        public int PrintCount { get; set; } // إضافة عدد مرات الطباعة
        public bool IsRepeatPrint { get; set; } // إضافة حالة الطباعة المتكررة
        public List<PrintReceiptItem> Items { get; set; } = new List<PrintReceiptItem>();
    }

    public class PrintReceiptItem
    {
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public decimal Quantity { get; set; }
        public string Unit { get; set; } = "1";
        public decimal SalePrice { get; set; }
        public decimal AqabaPrice { get; set; }
        public decimal Total { get; set; }
    }

}