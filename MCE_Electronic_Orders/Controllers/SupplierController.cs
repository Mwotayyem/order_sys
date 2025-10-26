namespace MCE_Electronic_Orders.Controllers
{
    using MCE_Electronic_Orders.Auth;
    using MCE_Electronic_Orders.Models;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.Extensions.Configuration;
    using Oracle.ManagedDataAccess.Client;
    using Oracle.ManagedDataAccess.Types;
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

            // ✅ جلب المستخدم الحالي
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            string branchId = currentUser.BRANCHID;
            int userType = currentUser.USERTYPE; // عمود USERTYPE من AspNetUsers

            bool isMarketUser = userType == 1;
            bool isAdmin = !isMarketUser;

            // ✅ الشرط التجريبي (غيّر إلى 1==2 لتجربة الرفض)
            if (1 == 1)
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    // ========================== الشركات ==========================
                    string supplierQuery;
                    if (isAdmin)
                    {
                        supplierQuery = @"
                    SELECT DISTINCT COMP_CODE SYS_MINOR, COMP_NAME SYS_DESC
                    FROM COMMDIV.AGREEMENTS, COMMDIV.AGREEMENT_ITEMS, COMMDIV.ITEMS, COMMDIV.COMPANIES
                    WHERE AGREEMENTS.AGRMNT_NO = AGREEMENT_ITEMS.AGRMNT_NO
                    AND AGREEMENT_ITEMS.ITEM_CODE = ITEMS.ITEM_CODE
                    AND AGREEMENTS.AGRMNT_COMP_CODE = COMPANIES.COMP_CODE
                    AND AGREEMENTS.STATUS = 1
                    GROUP BY COMP_CODE, COMP_NAME, AGRMNT_END_DATE";
                    }
                    else
                    {
                        supplierQuery = @"
                    SELECT DISTINCT COMP_CODE SYS_MINOR, COMP_NAME SYS_DESC
                    FROM COMMDIV.AGREEMENTS, COMMDIV.AGREEMENT_ITEMS, COMMDIV.ITEMS, COMMDIV.COMPANIES
                    WHERE AGREEMENTS.AGRMNT_NO = AGREEMENT_ITEMS.AGRMNT_NO
                    AND AGREEMENT_ITEMS.ITEM_CODE = ITEMS.ITEM_CODE
                    AND AGREEMENTS.AGRMNT_COMP_CODE = COMPANIES.COMP_CODE
                    AND AGREEMENTS.STATUS = 1
                    AND AGREEMENTS.AMANAT_FLAG = 1
                    GROUP BY COMP_CODE, COMP_NAME, AGRMNT_END_DATE";
                    }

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

                    // ========================== الأسواق ==========================
                    string marketQuery;
                    if (isAdmin)
                    {
                        marketQuery = @"
                    SELECT STORE_CODE, MARKET_NAME
                    FROM ALL_MCE.TBL_MARKETS@warehouse
                    WHERE region_id IS NOT NULL AND ACTIVE_FLAG = 1
                    ORDER BY MARKET_NAME";
                    }
                    else
                    {
                        marketQuery = @"
                    SELECT STORE_CODE, MARKET_NAME
                    FROM ALL_MCE.TBL_MARKETS@warehouse
                    WHERE region_id IS NOT NULL AND ACTIVE_FLAG = 1
                    AND STORE_CODE = :BranchId
                    ORDER BY MARKET_NAME";
                    }

                    using (var cmd = new OracleCommand(marketQuery, conn))
                    {
                        if (!isAdmin)
                            cmd.Parameters.Add(new OracleParameter("BranchId", branchId));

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
                    }

                    // ========================== المستودعات ==========================
                    if (isAdmin)
                    {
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
                    else
                    {
                        // مستخدم السوق، المستودع ثابت
                        stores.Add(new StoreViewModel { StoreCode = "17", StoreName = "17" });
                    }
                }

                var model = new MainViewModel
                {
                    Suppliers = suppliers,
                    Markets = markets,
                    Stores = stores
                };

                ViewBag.IsMarketUser = isMarketUser;
                return View(model);
            }
            else
            {
                // 🚫 المستخدم لا يملك صلاحية الوصول
                TempData["AccessDenied"] = "لا يمكن الوصول إلى هذه الصفحة";

                // ✅ إعادة التوجيه لصفحة أخرى (مثلاً الرئيسية)
                return RedirectToAction("AccessDenied", "Home");
            }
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

                    using (var cmd = new OracleCommand("GET_SUPPLIER_ITEMS", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.BindByName = true;

                        // Input Parameters
                        cmd.Parameters.Add(new OracleParameter("p_supplier_no", OracleDbType.Int32) { Value = supplierId });
                        cmd.Parameters.Add(new OracleParameter("p_store_no", OracleDbType.Varchar2) { Value = storeNo });
                        cmd.Parameters.Add(new OracleParameter("p_market_no", OracleDbType.Varchar2) { Value = marketNo });

                        // Output Parameter (Cursor)
                        cmd.Parameters.Add(new OracleParameter("p_cursor", OracleDbType.RefCursor) { Direction = ParameterDirection.Output });

                        Console.WriteLine("Executing stored procedure...");
                        await cmd.ExecuteNonQueryAsync();

                        // Get the cursor from output parameter
                        using (var reader = ((OracleRefCursor)cmd.Parameters["p_cursor"].Value).GetDataReader())
                        {
                            Console.WriteLine("Reading results from cursor...");
                            while (await reader.ReadAsync())
                            {
                                var qty = GetSafeDecimal(reader["TRN_BQTY"]);
                                var mssStop = reader["MSS_STOP"]?.ToString() ?? string.Empty;

                                if (qty == 0)
                                {
                                    TempData["Warning"] = $"المادة {reader["ITEM_CODE"]} كميتها صفر لا يوجد كمية في المستودع";
                                }
                                else if (mssStop.ToUpper() == "S")
                                {
                                    TempData["Warning"] = $"المادة {reader["ITEM_CODE"]} موقوفة";
                                }

                                items.Add(new ItemViewModel
                                {
                                    ItemCode = reader["ITEM_CODE"]?.ToString() ?? string.Empty,
                                    ItemName = reader["ITEM_NAME"]?.ToString() ?? string.Empty,
                                    AgreementDesc = reader["AGREEMENT_DESC"]?.ToString() ?? string.Empty,
                                    AgreementNo = reader["AGRMNT_NO"]?.ToString() ?? string.Empty,
                                    TrnBqty = qty,
                                    ItemSalePrice = GetSafeDecimal(reader["ITEM_SALE_PRICE"]),
                                    TrnCap = GetSafeDecimal(reader["TRN_CAP"]),
                                    ItemAqabaPrice = GetSafeDecimal(reader["ITEM_AQABA_PRICE"]),
                                    Jnn = GetSafeDecimal(reader["JNN"]),
                                    TrnStore = reader["TRN_STORE"]?.ToString() ?? string.Empty,
                                    TrnExdate = GetSafeDateTime(reader["TRN_EXDATE"]),
                                    ReqEndate = GetSafeDateTime(reader["REQ_ENDATE"]),
                                    TrnSupplier = reader["TRN_SUPPLIER"]?.ToString() ?? string.Empty,
                                    MssStop = mssStop,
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
                            // إدراج البيانات في جدول RECIPTS_MASTER
                            var masterInsertQuery = @"
INSERT INTO BRANCHES.RECIPTS_MASTER  
(RECIPT_NO, SUPPLIER_NO, ENT_DATE, RECIPT_FLAG, NUM_OF_PRINT, PRINT_DATE, R_ID, NOTES, STORE)
VALUES 
(:receiptNo, :supplierNo, SYSDATE, 0, 0, NULL, :rId, :notes, :store)";

                            using (var cmd = new OracleCommand(masterInsertQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add(new OracleParameter("receiptNo", receiptNo));
                                cmd.Parameters.Add(new OracleParameter("supplierNo", supplierId));
                                cmd.Parameters.Add(new OracleParameter("rId", rId));
                                cmd.Parameters.Add(new OracleParameter("notes", "تم طباعته بالمستودعات"));
                                cmd.Parameters.Add(new OracleParameter("store", request.StoreNo)); // هنا نمرر المستودع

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
        public async Task<IActionResult> SearchReceipt(string last4Digits, string marketCode)
        {
            List<ReceiptItem> results = new List<ReceiptItem>();

            // ✅ جلب نوع المستخدم
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            int userType = currentUser.USERTYPE;
            bool isMarketUser = userType == 1;
            ViewBag.IsMarketUser = isMarketUser;
            ViewBag.MarketCode = marketCode;

            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    conn.Open();

                    string currentYear = DateTime.Now.ToString("yy");
                    bool hasLast4Digits = !string.IsNullOrWhiteSpace(last4Digits);
                    ViewBag.AllowEditing = hasLast4Digits;

                    if (hasLast4Digits)
                    {
                        // البحث عن وصل محدد
                        string fullReceiptNo = $"{currentYear}-{marketCode.PadLeft(4, '0')}-{last4Digits.PadLeft(6, '0')}";

                        // التأكد من وجود الوصل في RECIPTS_MASTER
                        using (var checkCmd = conn.CreateCommand())
                        {
                            checkCmd.CommandText = @"
                        SELECT 1 
                        FROM BRANCHES.RECIPTS_MASTER
                        WHERE RECIPT_NO = :receiptNo";
                            checkCmd.Parameters.Add(new OracleParameter("receiptNo", OracleDbType.Varchar2) { Value = fullReceiptNo });

                            var exists = checkCmd.ExecuteScalar();
                            if (exists == null)
                            {
                                ViewBag.ErrorMessage = "الوصل غير موجود";
                                return PartialView("_ReceiptItemsPartial", results);
                            }
                        }

                        // جلب تفاصيل الوصل (بدون TRN_EXDATE)
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = @"
                        SELECT d.RECIPT_NO, d.ITEM_CODE, d.ITEM_QTY, d.ITEM_SALE_PRICE, d.ITEM_AQABA_PRICE, 
                               d.R_ID, m.RECIPT_FLAG, m.NOTES, m.STORE
                        FROM BRANCHES.RECIPTS_DTL d
                        INNER JOIN BRANCHES.RECIPTS_MASTER m ON d.RECIPT_NO = m.RECIPT_NO
                        WHERE d.RECIPT_NO = :receiptNo";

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
                                        AqabaPrice = reader["ITEM_AQABA_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_AQABA_PRICE"]) : 0,
                                        R_ID = reader["R_ID"]?.ToString() ?? "",
                                        ReciptFlag = reader["RECIPT_FLAG"] != DBNull.Value ? Convert.ToInt32(reader["RECIPT_FLAG"]) : 0,
                                        Notes = reader["NOTES"]?.ToString() ?? "",
                                        StoreNo = reader["STORE"]?.ToString() ?? "",
                                        TrnExdate = null // سيتم إدخاله يدوياً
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
                        SELECT d.RECIPT_NO, d.ITEM_CODE, d.ITEM_QTY, d.ITEM_SALE_PRICE, d.ITEM_AQABA_PRICE, 
                               d.R_ID, m.RECIPT_FLAG, m.NOTES, m.STORE
                        FROM BRANCHES.RECIPTS_DTL d
                        INNER JOIN BRANCHES.RECIPTS_MASTER m ON d.RECIPT_NO = m.RECIPT_NO
                        WHERE m.RECIPT_NO LIKE :pattern
                        ORDER BY d.RECIPT_NO DESC
                        FETCH FIRST 20 ROWS ONLY";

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
                                        AqabaPrice = reader["ITEM_AQABA_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_AQABA_PRICE"]) : 0,
                                        R_ID = reader["R_ID"]?.ToString() ?? "",
                                        ReciptFlag = reader["RECIPT_FLAG"] != DBNull.Value ? Convert.ToInt32(reader["RECIPT_FLAG"]) : 0,
                                        Notes = reader["NOTES"]?.ToString() ?? "",
                                        StoreNo = reader["STORE"]?.ToString() ?? "",
                                        TrnExdate = null // سيتم إدخاله يدوياً
                                    });
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "حدث خطأ أثناء البحث: " + ex.Message;
            }

            return PartialView("_ReceiptItemsPartial", results);
        }
        [HttpPost]
        public JsonResult DeleteReceipt(string receiptNo, string rid)
        {
            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    conn.Open();

                    // أولاً نجيب قيمة RECIPT_FLAG
                    int? vFlag = null;
                    using (var checkCmd = conn.CreateCommand())
                    {
                        checkCmd.CommandText = @"
                    SELECT RECIPT_FLAG 
                    FROM BRANCHES.RECIPTS_MASTER
                    WHERE R_ID = :rid
                      AND RECIPT_NO = :receiptNo";
                        checkCmd.Parameters.Add(new OracleParameter("rid", OracleDbType.Varchar2) { Value = rid });
                        checkCmd.Parameters.Add(new OracleParameter("receiptNo", OracleDbType.Varchar2) { Value = receiptNo });

                        var result = checkCmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                            vFlag = Convert.ToInt32(result);
                    }

                    if (vFlag == null)
                    {
                        return Json(new { success = false, message = "الوصل غير موجود أو ملغي مسبقاً" });
                    }

                    if (vFlag == 0 || vFlag == 1)
                    {
                        using (var updateCmd = conn.CreateCommand())
                        {
                            updateCmd.CommandText = @"
                        UPDATE BRANCHES.RECIPTS_MASTER
                        SET RECIPT_FLAG = 3,
                            NUM_OF_PRINT = 0,
                            PRINT_DATE = NULL
                        WHERE R_ID = :rid
                          AND RECIPT_NO = :receiptNo
                          AND RECIPT_FLAG = :vFlag";
                            updateCmd.Parameters.Add(new OracleParameter("rid", OracleDbType.Varchar2) { Value = rid });
                            updateCmd.Parameters.Add(new OracleParameter("receiptNo", OracleDbType.Varchar2) { Value = receiptNo });
                            updateCmd.Parameters.Add(new OracleParameter("vFlag", OracleDbType.Int32) { Value = vFlag });

                            int rows = updateCmd.ExecuteNonQuery();
                            if (rows > 0)
                            {
                                return Json(new { success = true, message = "تم إلغاء الوصل بنجاح" });
                            }
                            else
                            {
                                return Json(new { success = false, message = "لم يتم تحديث الوصل" });
                            }
                        }
                    }
                    else if (vFlag == 2)
                    {
                        return Json(new { success = false, message = "تم تحويل الوصل إلى فاتورة" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "خطأ أثناء حذف الوصل: " + ex.Message });
            }

            return Json(new { success = false, message = "حدث خطأ غير متوقع" });
        }


        [HttpPost]
        public IActionResult UpdateQty(string itemCode, int newQty, string fullReceiptNo, string storeNo)
        {
            try
            {
                // التحقق من وجود البيانات المطلوبة
                if (string.IsNullOrWhiteSpace(itemCode) || string.IsNullOrWhiteSpace(fullReceiptNo) || string.IsNullOrWhiteSpace(storeNo))
                {
                    return Json(new
                    {
                        success = false,
                        message = "البيانات المطلوبة غير مكتملة"
                    });
                }

                // التحقق من صحة الكمية الجديدة - يجب أن تكون رقم صحيح موجب
                if (newQty <= 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "الكمية يجب أن تكون رقماً صحيحاً أكبر من صفر"
                    });
                }

           
               

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    conn.Open();

                    // التحقق من وجود الوصل أولاً
                    using (var existsCmd = conn.CreateCommand())
                    {
                        existsCmd.CommandText = @"
                    SELECT RECIPT_FLAG, VOUCHER_DATE 
                    FROM BRANCHES.RECIPTS_MASTER
                    WHERE RECIPT_NO = :fullReceiptNo";
                        existsCmd.Parameters.Add(new OracleParameter("fullReceiptNo", OracleDbType.Varchar2, fullReceiptNo, ParameterDirection.Input));

                        using (var reader = existsCmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return Json(new
                                {
                                    success = false,
                                    message = "الوصل غير موجود"
                                });
                            }

                            // التحقق من حالة الوصل
                            var reciptFlag = reader["RECIPT_FLAG"] != DBNull.Value ? Convert.ToInt32(reader["RECIPT_FLAG"]) : 0;
                            var voucherDate = reader["VOUCHER_DATE"];

                            if (voucherDate != null && voucherDate != DBNull.Value)
                            {
                                return Json(new
                                {
                                    success = false,
                                    message = "لا يمكن تعديل هذا الوصل - تم تحويله إلى فاتورة"
                                });
                            }

                            if (reciptFlag == 3)
                            {
                                return Json(new
                                {
                                    success = false,
                                    message = "لا يمكن تعديل وصل ملغي"
                                });
                            }

                            if (reciptFlag != 1)
                            {
                                return Json(new
                                {
                                    success = false,
                                    message = "لا يمكن تعديل هذا الوصل - الحالة غير صحيحة"
                                });
                            }
                        }
                    }

                    // التحقق من وجود المادة في الوصل والحصول على الكمية الحالية
                    int currentQty = 0;
                    using (var itemExistsCmd = conn.CreateCommand())
                    {
                        itemExistsCmd.CommandText = @"
                    SELECT ITEM_QTY 
                    FROM BRANCHES.RECIPTS_DTL
                    WHERE RECIPT_NO = :fullReceiptNo AND ITEM_CODE = :itemCode";
                        itemExistsCmd.Parameters.Add(new OracleParameter("fullReceiptNo", OracleDbType.Varchar2, fullReceiptNo, ParameterDirection.Input));
                        itemExistsCmd.Parameters.Add(new OracleParameter("itemCode", OracleDbType.Varchar2, itemCode, ParameterDirection.Input));

                        var result = itemExistsCmd.ExecuteScalar();
                        if (result == null)
                        {
                            return Json(new
                            {
                                success = false,
                                message = "المادة غير موجودة في هذا الوصل"
                            });
                        }
                        currentQty = Convert.ToInt32(result);
                    }

                    // التحقق من الكمية المتاحة في المستودع
                    using (var stockCmd = conn.CreateCommand())
                    {
                        stockCmd.CommandText = @"
                    SELECT MSS_CQTY
                    FROM ARMYINV.MASTER_STORE
                    WHERE MSS_STNO = :itemCode
                      AND MSS_STORE = :storeNo";
                        stockCmd.Parameters.Add(new OracleParameter("itemCode", OracleDbType.Varchar2, itemCode, ParameterDirection.Input));
                        stockCmd.Parameters.Add(new OracleParameter("storeNo", OracleDbType.Varchar2, storeNo, ParameterDirection.Input));

                        var availableQtyResult = stockCmd.ExecuteScalar();

                        if (availableQtyResult == null || availableQtyResult == DBNull.Value)
                        {
                            return Json(new
                            {
                                success = false,
                                message = "لا توجد بيانات للمادة في المستودع المحدد"
                            });
                        }

                        int availableQty = Convert.ToInt32(availableQtyResult);

                        // حساب الفرق بين الكمية الجديدة والحالية
                        int qtyDifference = newQty - availableQty;

                        // التحقق من توفر الكمية المطلوبة
                        if (availableQty <newQty)
                        {
                            return Json(new
                            {
                                success = false,
                                message = $"الكمية المتاحة في المستودع: {availableQty}، والكمية المطلوبة إضافية: {qtyDifference}"
                            });
                        }
                    }

                    // تحديث الكمية
                    using (var updateCmd = conn.CreateCommand())
                    {
                        updateCmd.CommandText = @"
                    UPDATE BRANCHES.RECIPTS_DTL
                    SET ITEM_QTY = :newQty
                    WHERE RECIPT_NO = :fullReceiptNo AND ITEM_CODE = :itemCode
                       ";


                        updateCmd.Parameters.Add(new OracleParameter("newQty", OracleDbType.Int32, newQty, ParameterDirection.Input));
                        updateCmd.Parameters.Add(new OracleParameter("fullReceiptNo", OracleDbType.Varchar2, fullReceiptNo, ParameterDirection.Input));
                        updateCmd.Parameters.Add(new OracleParameter("itemCode", OracleDbType.Varchar2, itemCode, ParameterDirection.Input));

                        int rowsAffected = updateCmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            return Json(new { success = true, message = "تم حفظ الكمية بنجاح" });
                        }
                        else
                        {
                            return Json(new { success = false, message = "فشل في تحديث الكمية" });
                        }
                    }
                }
            }
            catch (OracleException oracleEx)
            {
                // يمكن إضافة logging هنا
                return Json(new { success = false, message = "خطأ في قاعدة البيانات: " + oracleEx.Message });
            }
            catch (Exception ex)
            {
                // يمكن إضافة logging هنا
                return Json(new { success = false, message = "حدث خطأ أثناء حفظ الكمية: " + ex.Message });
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
       rm.STORE,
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
AND rm.RECIPT_FLAG not in(2,3)
ORDER BY RD.ITEM_CODE";

                    var printData = new PrintReceiptViewModel();
                    printData.Items = new List<PrintReceiptItem>();
                    decimal totalAmount = 0;
                    bool dataFound = false;
                    int currentPrintCount = 0;
                    string MarketName = "";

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
                                    printData.StoreNo = reader["STORE"]?.ToString() ?? "";


                                    MarketName = printData.MarketName;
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
                                    SalePrice = marketCode == "507"
                ? (reader["ITEM_AQABA_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_AQABA_PRICE"]) : 0)
                : (reader["ITEM_SALE_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_SALE_PRICE"]) : 0),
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
                    if (MarketName.Contains("عقبه") || MarketName.Contains("عقبة"))
                    {
                        return PartialView("_PrintReceiptPartialAqaba", printData);
                    }
                    else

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

        [HttpPost]
        public async Task<IActionResult> SaveAndPrintInvoice(string receiptNo, string marketCode, string storeNo, string expiryDates)
        {
            try
            {
                // التحقق من المستخدم
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                int userType = currentUser.USERTYPE;
                bool isMarketUser = userType == 1;
                string userId = currentUser.UserName ?? "SYSTEM";

                if (!isMarketUser)
                {
                    return Json(new { success = false, message = "هذه العملية متاحة فقط لمستخدمي الأسواق" });
                }

                if (string.IsNullOrEmpty(receiptNo) || string.IsNullOrEmpty(marketCode) || string.IsNullOrEmpty(storeNo))
                {
                    return Json(new { success = false, message = "بيانات الوصل غير مكتملة" });
                }

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. التحقق من حالة الوصل
                            string checkQuery = @"
                        SELECT RECIPT_FLAG, SUPPLIER_NO
                        FROM BRANCHES.RECIPTS_MASTER 
                        WHERE RECIPT_NO = :p_receiptNo";

                            int reciptFlag = 0;
                            string supplierNo = "";

                            using (var cmd = new OracleCommand(checkQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add("p_receiptNo", OracleDbType.Varchar2).Value = receiptNo;

                                using (var reader = await cmd.ExecuteReaderAsync())
                                {
                                    if (await reader.ReadAsync())
                                    {
                                        reciptFlag = reader["RECIPT_FLAG"] != DBNull.Value ? Convert.ToInt32(reader["RECIPT_FLAG"]) : 0;
                                        supplierNo = reader["SUPPLIER_NO"]?.ToString() ?? "";
                                    }
                                    else
                                    {
                                        return Json(new { success = false, message = "الوصل غير موجود" });
                                    }
                                }
                            }

                            if (reciptFlag != 1)
                            {
                                return Json(new { success = false, message = "الوصل غير نشط أو تم تحويله مسبقاً" });
                            }

                            // 2. جلب مواد الوصل من RECIPTS_DTL
                            string getItemsQuery = @"
                        SELECT ITEM_CODE, ITEM_QTY, ITEM_SALE_PRICE, ITEM_AQABA_PRICE
                        FROM BRANCHES.RECIPTS_DTL
                        WHERE RECIPT_NO = :p_receiptNo";

                            List<(string itemCode, decimal qty, decimal salePrice, decimal aqabaPrice)> items = new List<(string, decimal, decimal, decimal)>();

                            using (var cmd = new OracleCommand(getItemsQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add("p_receiptNo", OracleDbType.Varchar2).Value = receiptNo;

                                using (var reader = await cmd.ExecuteReaderAsync())
                                {
                                    while (await reader.ReadAsync())
                                    {
                                        items.Add((
                                            reader["ITEM_CODE"]?.ToString() ?? "",
                                            reader["ITEM_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_QTY"]) : 0,
                                            reader["ITEM_SALE_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_SALE_PRICE"]) : 0,
                                            reader["ITEM_AQABA_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_AQABA_PRICE"]) : 0
                                        ));
                                    }
                                }
                            }

                            if (items.Count == 0)
                            {
                                return Json(new { success = false, message = "الوصل فارغ - لا توجد مواد" });
                            }

                            // 3. تحليل تواريخ الانتهاء
                            Dictionary<string, string> expiryDatesDict = new Dictionary<string, string>();
                            if (!string.IsNullOrEmpty(expiryDates))
                            {
                                try
                                {
                                    expiryDatesDict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(expiryDates);
                                }
                                catch { }
                            }

                            // التحقق من وجود تاريخ انتهاء لكل مادة
                            foreach (var item in items)
                            {
                                if (!expiryDatesDict.ContainsKey(item.itemCode) || string.IsNullOrEmpty(expiryDatesDict[item.itemCode]))
                                {
                                    return Json(new { success = false, message = $"الرجاء تحديد تاريخ انتهاء المادة {item.itemCode}" });
                                }
                            }

                            // 4. الحصول على رقم الفاتورة الجديد (VOUCHER2)
                            string voucher2 = "";
                            string getVoucherQuery = @"
                        SELECT SER_V2SERIAL 
                        FROM ARMYTRAN.SERIAL_TRAN 
                        WHERE SER_UNIT = :p_marketCode";

                            using (var cmd = new OracleCommand(getVoucherQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add("p_marketCode", OracleDbType.Varchar2).Value = marketCode;
                                var result = await cmd.ExecuteScalarAsync();
                                voucher2 = result?.ToString() ?? "";
                            }

                            if (string.IsNullOrEmpty(voucher2))
                            {
                                return Json(new { success = false, message = "خطأ في الحصول على رقم الفاتورة" });
                            }

                            // 5. تحديث SERIAL_TRAN
                            string updateSerialTranQuery = @"
                        UPDATE ARMYTRAN.SERIAL_TRAN 
                        SET SER_V2SERIAL = TO_NUMBER(SER_V2SERIAL) + 1 
                        WHERE SER_UNIT = :p_marketCode";

                            using (var cmd = new OracleCommand(updateSerialTranQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add("p_marketCode", OracleDbType.Varchar2).Value = marketCode;
                                await cmd.ExecuteNonQueryAsync();
                            }

                            // 6. الحصول على SARF_SERIAL
                            string storeSer = "";
                            string getStoreSerialQuery = @"
                        SELECT SARF_SERIAL 
                        FROM ARMYTRAN.SERIAL_STORE 
                        WHERE SER_STORE = :p_storeNo";

                            using (var cmd = new OracleCommand(getStoreSerialQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add("p_storeNo", OracleDbType.Varchar2).Value = storeNo;
                                var result = await cmd.ExecuteScalarAsync();
                                storeSer = result?.ToString() ?? "";
                            }

                            // 7. تحديث SERIAL_STORE
                            string updateSerialStoreQuery = @"
                        UPDATE ARMYTRAN.SERIAL_STORE 
                        SET SARF_SERIAL = TO_NUMBER(SARF_SERIAL) + 1 
                        WHERE SER_STORE = :p_storeNo";

                            using (var cmd = new OracleCommand(updateSerialStoreQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add("p_storeNo", OracleDbType.Varchar2).Value = storeNo;
                                await cmd.ExecuteNonQueryAsync();
                            }

                            // 8. معالجة كل مادة
                            foreach (var item in items)
                            {
                                // الحصول على تاريخ الانتهاء
                                string expiryDateStr = expiryDatesDict.ContainsKey(item.itemCode) ? expiryDatesDict[item.itemCode] : null;
                                DateTime? expiryDate = null;
                                if (!string.IsNullOrEmpty(expiryDateStr))
                                {
                                    expiryDate = DateTime.Parse(expiryDateStr);
                                }

                                // الحصول على TRN_SRL من Sequence
                                string trnSrl = "";
                                string getTrnSrlQuery = @"SELECT ARMYTRAN.TRN_SEQ.NEXTVAL FROM DUAL";

                                using (var cmd = new OracleCommand(getTrnSrlQuery, conn))
                                {
                                    cmd.Transaction = transaction;
                                    var result = await cmd.ExecuteScalarAsync();
                                    trnSrl = result?.ToString() ?? "";
                                }

                                if (string.IsNullOrEmpty(trnSrl))
                                {
                                    throw new Exception("فشل في الحصول على الرقم التسلسلي TRN_SRL");
                                }

                                // 8.1 تحديث MASTER_STORE (تخفيض الكمية)
                                string updateMasterStoreQuery = @"
                            UPDATE ARMYINV.MASTER_STORE 
                            SET MSS_QTY = NVL(MSS_QTY, 0) - :p_qty 
                            WHERE MSS_STNO = :p_itemCode 
                            AND MSS_STORE = :p_storeNo";

                                using (var cmd = new OracleCommand(updateMasterStoreQuery, conn))
                                {
                                    cmd.Transaction = transaction;
                                    cmd.Parameters.Add("p_qty", OracleDbType.Decimal).Value = item.qty;
                                    cmd.Parameters.Add("p_itemCode", OracleDbType.Varchar2).Value = item.itemCode;
                                    cmd.Parameters.Add("p_storeNo", OracleDbType.Varchar2).Value = storeNo;
                                    await cmd.ExecuteNonQueryAsync();
                                }

                                // 8.2 إدراج في HIST_TRAN
                                string insertHistTranQuery = @"
                            INSERT INTO ARMYINV.HIST_TRAN (
                                HIS_DOCID, HIS_STNO, HIS_BARCODE, HIS_LINKNO, HIS_SERIAL,
                                HIS_VOUCHER, HIS_SUFFIX, HIS_SUPPLIER, HIS_PHONE, HIS_STDATE,
                                HIS_ENDATE, HIS_EXDATE, HIS_TYPE, HIS_BQTY, HIS_QTY,
                                HIS_UI, HIS_UP, HIS_CAP, HIS_PROD, HIS_KIND,
                                HIS_COST, HIS_PRICE, HIS_TOT_PRICE, HIS_ORDER, HIS_ORDERDATE,
                                HIS_STORE, HIS_UNIT, HIS_STAT, HIS_NOTES, HIS_USERID,
                                HIS_TIME, HIS_TTYNO, HIS_ENTER_DATE, HIS_FLAG, HIS_ERC, HIS_SRL
                            ) VALUES (
                                :p_docId, :p_stno, :p_barcode, :p_linkno, :p_serial,
                                :p_voucher, :p_suffix, :p_supplier, :p_phone, :p_stdate,
                                :p_endate, :p_exdate, :p_type, :p_bqty, :p_qty,
                                :p_ui, :p_up, :p_cap, :p_prod, :p_kind,
                                :p_cost, :p_price, :p_totPrice, :p_order, :p_orderDate,
                                :p_store, :p_unit, :p_stat, :p_notes, :p_userId,
                                :p_time, :p_ttyno, SYSDATE, :p_flag, :p_erc, :p_srl
                            )";

                                using (var cmd = new OracleCommand(insertHistTranQuery, conn))
                                {
                                    cmd.Transaction = transaction;
                                    cmd.BindByName = true;

                                    cmd.Parameters.Add(new OracleParameter("p_docId", OracleDbType.Varchar2) { Value = "G1G" });
                                    cmd.Parameters.Add(new OracleParameter("p_stno", OracleDbType.Varchar2) { Value = item.itemCode });
                                    cmd.Parameters.Add(new OracleParameter("p_barcode", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_linkno", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_serial", OracleDbType.Varchar2) { Value = storeSer });
                                    cmd.Parameters.Add(new OracleParameter("p_voucher", OracleDbType.Varchar2) { Value = voucher2 });
                                    cmd.Parameters.Add(new OracleParameter("p_suffix", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_supplier", OracleDbType.Varchar2) { Value = supplierNo });
                                    string phoneValue = $"وصل شركة رقم {receiptNo}";
                                    cmd.Parameters.Add(new OracleParameter("p_phone", OracleDbType.Varchar2) { Value = phoneValue });
                                    cmd.Parameters.Add(new OracleParameter("p_stdate", OracleDbType.Date) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_endate", OracleDbType.Date) { Value = (object)DBNull.Value });

                                    // HIS_EXDATE - تاريخ الانتهاء
                                    if (expiryDate.HasValue)
                                    {
                                        cmd.Parameters.Add(new OracleParameter("p_exdate", OracleDbType.Date) { Value = expiryDate.Value });
                                    }
                                    else
                                    {
                                        cmd.Parameters.Add(new OracleParameter("p_exdate", OracleDbType.Date) { Value = (object)DBNull.Value });
                                    }

                                    cmd.Parameters.Add(new OracleParameter("p_type", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_bqty", OracleDbType.Decimal) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_qty", OracleDbType.Decimal) { Value = item.qty });
                                    cmd.Parameters.Add(new OracleParameter("p_ui", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_up", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_cap", OracleDbType.Decimal) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_prod", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_kind", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_cost", OracleDbType.Decimal) { Value = item.aqabaPrice });
                                    cmd.Parameters.Add(new OracleParameter("p_price", OracleDbType.Decimal) { Value = item.salePrice });
                                    cmd.Parameters.Add(new OracleParameter("p_totPrice", OracleDbType.Decimal) { Value = item.qty * item.salePrice });
                                    cmd.Parameters.Add(new OracleParameter("p_order", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_orderDate", OracleDbType.Date) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_store", OracleDbType.Varchar2) { Value = storeNo });
                                    cmd.Parameters.Add(new OracleParameter("p_unit", OracleDbType.Varchar2) { Value = marketCode });
                                    cmd.Parameters.Add(new OracleParameter("p_stat", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_notes", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_userId", OracleDbType.Varchar2) { Value = userId });
                                    cmd.Parameters.Add(new OracleParameter("p_time", OracleDbType.Varchar2) { Value = DateTime.Now.ToString("HHmmss") });
                                    cmd.Parameters.Add(new OracleParameter("p_ttyno", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_flag", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_erc", OracleDbType.Varchar2) { Value = (object)DBNull.Value });
                                    cmd.Parameters.Add(new OracleParameter("p_srl", OracleDbType.Varchar2) { Value = trnSrl });

                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }

                            // 9. تحديث حالة الوصل في RECIPTS_MASTER
                            string updateReceiptMasterQuery = @"
                        UPDATE BRANCHES.RECIPTS_MASTER 
                        SET RECIPT_FLAG = 2, 
                            VOUCHER_DATE = SYSDATE,
                            NUM_OF_PRINT = NVL(NUM_OF_PRINT, 0) + 1
                        WHERE RECIPT_NO = :p_receiptNo 
                        AND RECIPT_FLAG = 1";

                            using (var cmd = new OracleCommand(updateReceiptMasterQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add("p_receiptNo", OracleDbType.Varchar2).Value = receiptNo;
                                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                                if (rowsAffected == 0)
                                {
                                    throw new Exception("فشل في تحديث حالة الوصل");
                                }
                            }

                            // Commit Transaction
                            transaction.Commit();

                            // ✅ تحديد رابط الطباعة - استخدام voucher2 دائماً
                            string printUrl = $"/Supplier/PrintInvoice?voucher={voucher2}&marketCode={marketCode}&reportType=NORMAL";

                            return Json(new
                            {
                                success = true,
                                message = "تم حفظ وتحويل الوصل إلى فاتورة بنجاح",
                                printUrl = printUrl,
                                voucher = voucher2
                            });
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ: " + ex.Message });
            }
        }


        [HttpGet]
        public async Task<IActionResult> PrintInvoice(string voucher, string marketCode, string reportType)
        {
            try
            {
                // ✅ جلب المستخدم الحالي
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                string userName = currentUser?.UserName ?? "SYSTEM";
                string branchId = currentUser?.BRANCHID ?? "";

                var invoiceData = new InvoiceViewModel();
                invoiceData.Items = new List<InvoiceItemViewModel>();
                invoiceData.PrintedBy = userName; // ✅ اسم المستخدم الذي طبع

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    // استعلام محسّن لجلب بيانات الفاتورة
                    string query = @"
                SELECT 
                    HT.HIS_VOUCHER,
                    HT.HIS_UNIT,
                    HT.HIS_STORE,
                    HT.HIS_PHONE,
                    HT.HIS_SRL,
                    HT.HIS_DOCID,
                    HT.HIS_SUPPLIER,
                    HT.HIS_STNO,
                    HT.HIS_QTY,
                    HT.HIS_PRICE,
                    HT.HIS_TOT_PRICE,
                    HT.HIS_ENTER_DATE,
                    C.COMP_NAME,
                    M.MARKET_NAME,
                    I.SHORT_NAME as ITEM_NAME,
                    DECODE(HT.HIS_DOCID,
                        'G1A', 'فاتورة صرف',
                        'G1G', 'فاتورة صرف وهمي',
                        'F1', 'مرتجع',
                        'H1', 'فاتورة تدوير',
                        'H2', 'فاتورة تدوير اسواق',
                        'H3', 'فاتورة تدوير مستودعات',
                        'فاتورة'
                    ) as INVOICE_TYPE,
                    DECODE(SUBSTR(HT.HIS_DOCID, 1, 2),
                        'G1', 'صرف',
                        'F1', 'مرتجع',
                        'H1', 'تدوير من 17',
                        'H2', 'تدوير من 17',
                        'H3', 'تدوير مستودعات',
                        'صرف'
                    ) as INVOICE_CATEGORY
                FROM ARMYINV.HIST_TRAN HT
                LEFT JOIN COMMDIV.COMPANIES C ON HT.HIS_SUPPLIER = C.COMP_CODE
                LEFT JOIN COMMDIV.MARKETS M ON HT.HIS_UNIT = M.STORE_CODE
                LEFT JOIN COMMDIV.ITEMS I ON HT.HIS_STNO = I.ITEM_CODE
                WHERE HT.HIS_VOUCHER = :p_voucher
                AND HT.HIS_UNIT = :p_marketCode
                ORDER BY HT.HIS_SRL";

                    using (var cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add("p_voucher", OracleDbType.Varchar2).Value = voucher;
                        cmd.Parameters.Add("p_marketCode", OracleDbType.Varchar2).Value = marketCode;

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            int rowNumber = 1;
                            decimal totalAmount = 0;

                            while (await reader.ReadAsync())
                            {
                                if (rowNumber == 1)
                                {
                                    invoiceData.InvoiceNo = reader["HIS_VOUCHER"]?.ToString() ?? "";
                                    invoiceData.MarketCode = reader["HIS_UNIT"]?.ToString() ?? "";
                                    invoiceData.MarketName = reader["MARKET_NAME"]?.ToString() ?? "";
                                    invoiceData.StoreNo = reader["HIS_STORE"]?.ToString() ?? "";
                                    invoiceData.Phone = reader["HIS_PHONE"]?.ToString() ?? "";
                                    invoiceData.SerialNo = reader["HIS_SRL"]?.ToString() ?? "";
                                    invoiceData.CompanyName = reader["COMP_NAME"]?.ToString() ?? "";
                                    invoiceData.InvoiceType = reader["INVOICE_TYPE"]?.ToString() ?? "";
                                    invoiceData.InvoiceCategory = reader["INVOICE_CATEGORY"]?.ToString() ?? "";
                                    invoiceData.InvoiceDate = reader["HIS_ENTER_DATE"] != DBNull.Value
                                        ? Convert.ToDateTime(reader["HIS_ENTER_DATE"])
                                        : DateTime.Now;
                                }

                                var item = new InvoiceItemViewModel
                                {
                                    RowNumber = rowNumber,
                                    ItemCode = reader["HIS_STNO"]?.ToString() ?? "",
                                    ItemName = reader["ITEM_NAME"]?.ToString() ?? "",
                                    Quantity = reader["HIS_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["HIS_QTY"]) : 0,
                                    UnitPrice = reader["HIS_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["HIS_PRICE"]) : 0,
                                    TotalPrice = reader["HIS_TOT_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["HIS_TOT_PRICE"]) : 0
                                };

                                totalAmount += item.TotalPrice;
                                invoiceData.Items.Add(item);
                                rowNumber++;
                            }

                            invoiceData.TotalAmount = totalAmount;
                        }
                    }

                    if (invoiceData.Items.Count == 0)
                    {
                        return Content("لا توجد بيانات للفاتورة المطلوبة");
                    }
                }

                return View("_PrintInvoiceNormal", invoiceData);
            }
            catch (Exception ex)
            {
                return Content($"خطأ في طباعة الفاتورة: {ex.Message}");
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