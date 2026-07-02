namespace MCE_Electronic_Orders.Controllers
{
    using ClosedXML.Excel;
    using Microsoft.AspNetCore.Authorization;
    using MCE_Electronic_Orders.Auth;
    using MCE_Electronic_Orders.Helpers;
    using MCE_Electronic_Orders.Helpers;
    using MCE_Electronic_Orders.Models;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.Extensions.Configuration;
    using Newtonsoft.Json;
    using Oracle.ManagedDataAccess.Client;
    using Oracle.ManagedDataAccess.Types;
    using Microsoft.Extensions.Logging;
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using System.Xml.Linq;
    using static MCE_Electronic_Orders.Controllers.ItemData;

    [Authorize(Roles = "store_dispensing,AdminPrintSearch,admin")]
    public class SupplierController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly UserManager<AppUser> _userManager;
        private readonly ILogger<SupplierController> _logger;


        public SupplierController(IConfiguration configuration, UserManager<AppUser> userManager, ILogger<SupplierController> logger)
        {
            _configuration = configuration;
            _userManager = userManager;
            _logger = logger;
        }


        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection");
        }

        private static bool StoreAllowsExpiredAgreements(string storeNo)
        {
            var normalizedStoreNo = (storeNo ?? string.Empty).Trim().TrimStart('0');
            if (string.IsNullOrEmpty(normalizedStoreNo))
            {
                return false;
            }

            return normalizedStoreNo != "17" && normalizedStoreNo != "1000";
        }

        [Authorize(Roles = "store_dispensing,admin")]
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
            bool isAdmin = currentUser.IsPowerUser();

            string digits = Regex.Match(currentUser.Email, @"^\d+(?=@)").Value;
            string res;

            if (currentUser.Email != "admin@admin.com")
            {
                if (!string.IsNullOrEmpty(digits))
                {
                    var parse = Convert.ToInt64(digits);
                    using (var conn = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                    using (var cmd = new OracleCommand("COMMDIV.GetUserBranch", conn))
                    {
                        cmd.Connection = conn;
                        cmd.CommandText = "COMMDIV.GetUserBranch";
                        cmd.CommandType = CommandType.StoredProcedure;

                        // VERY IMPORTANT!!!
                        cmd.BindByName = true;

                        // 1. Return value MUST be added FIRST for Oracle function calls
                        var ret = new OracleParameter("RETURN_VALUE", OracleDbType.Int64)
                        {
                            Direction = ParameterDirection.ReturnValue
                        };
                        cmd.Parameters.Add(ret);

                        // 2. Input parameter
                        cmd.Parameters.Add("V_PPI_SCC_NO", OracleDbType.Int64).Value = parse;

                        await conn.OpenAsync();
                        await cmd.ExecuteNonQueryAsync();

                        res = Convert.ToString(ret.Value);
                    }

                    if (res != "990")
                        if (res != branchId)
                        {
                            return RedirectToAction("Error", "Home", new { message = "رقم السوق غير مطابق للمستخدم" });
                        }
                }
                else
                {
                    return RedirectToAction("Error", "Home", new { message = "يوجد خطأ في اسم المستخدم المدخل" });
                }
            }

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
                ViewBag.IsWarehouseUser = (branchId == "990" || userType == 13); // ✅ تحديد إذا كان المستخدم من المستودعات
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

                    using (var cmd = new OracleCommand("commdiv.GET_SUPPLIER_ITEMS", conn))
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
                                var mssStop = (reader["MSS_STOP"]?.ToString() ?? string.Empty).Trim().ToUpper();

                                if (qty == 0)
                                {
                                    TempData["Warning"] = $"المادة {reader["ITEM_CODE"]} كميتها صفر لا يوجد كمية في المستودع";
                                }
                                else if (mssStop.ToUpper() == "S")
                                {
                                    TempData["Warning"] = $"المادة {reader["ITEM_CODE"]} موقوفة";
                                }

                                // ✅ تصفية المواد الموقوفة من المصدر
                                if (mssStop == "S")
                                {
                                    continue; // تجاهل المادة الموقوفة وعدم إضافتها للقائمة
                                }

                                var trnStore = reader["TRN_STORE"]?.ToString()?.Trim() ?? string.Empty;

                                // ✅ تصفية إضافية: التأكد من أن المادة تخص المستودع المختار فقط
                                Console.WriteLine($"DEBUG STORE FILTER: ITEM={reader["ITEM_CODE"]}, TRN_STORE='{trnStore}', storeNo='{storeNo?.Trim()}'");
                                if (!string.IsNullOrEmpty(storeNo) && trnStore != storeNo.Trim())
                                {
                                    continue;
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
                                    TrnStore = trnStore,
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



        // هذه الميثود لاضافة مادة على الووووووصل

        [HttpPost]
        public async Task<JsonResult> GetItemDetailsForReceipt(string itemCode, string receiptNo, string storeNo, string marketNo)
        {
            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    // 1. جلب رقم الشركة من الوصل الموجود
                    int supplierId = 0;
                    var getSupplierQuery = @"
                SELECT SUPPLIER_NO 
                FROM BRANCHES.RECIPTS_MASTER 
                WHERE RECIPT_NO = :receiptNo";

                    using (var cmd = new OracleCommand(getSupplierQuery, conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("receiptNo", receiptNo));
                        var result = await cmd.ExecuteScalarAsync();

                        if (result == null)
                        {
                            return Json(new { success = false, message = "الوصل غير موجود" });
                        }

                        supplierId = Convert.ToInt32(result);
                    }

                    // 2. استدعاء الـ Stored Procedure بنفس رقم الشركة لجلب كافة السجلات المتاحة
                    var foundItems = new List<object>();
                    using (var cmd = new OracleCommand("COMMDIV.GET_SUPPLIER_ITEMS", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.BindByName = true;

                        // استخدام نفس رقم الشركة من الوصل
                        cmd.Parameters.Add(new OracleParameter("p_supplier_no", OracleDbType.Int32) { Value = supplierId });
                        cmd.Parameters.Add(new OracleParameter("p_store_no", OracleDbType.Varchar2) { Value = storeNo });
                        cmd.Parameters.Add(new OracleParameter("p_market_no", OracleDbType.Varchar2) { Value = marketNo });
                        cmd.Parameters.Add(new OracleParameter("p_cursor", OracleDbType.RefCursor) { Direction = ParameterDirection.Output });

                        await cmd.ExecuteNonQueryAsync();

                        using (var reader = ((OracleRefCursor)cmd.Parameters["p_cursor"].Value).GetDataReader())
                        {
                            while (await reader.ReadAsync())
                            {
                                // البحث عن كافة السجلات التي تطابق رقم المادة (لأغراض التكرار مثل تواريخ الانتهاء)
                                if (reader["ITEM_CODE"]?.ToString() == itemCode)
                                {
                                    var qty = reader["TRN_BQTY"] != DBNull.Value ? Convert.ToDecimal(reader["TRN_BQTY"]) : 0;
                                    var mssStop = (reader["MSS_STOP"]?.ToString() ?? "").Trim().ToUpper();

                                    foundItems.Add(new
                                    {
                                        itemCode = reader["ITEM_CODE"]?.ToString() ?? "",
                                        itemName = reader["ITEM_NAME"]?.ToString() ?? "",
                                        trnBqty = qty,
                                        itemSalePrice = reader["ITEM_SALE_PRICE"] != DBNull.Value ?
                                            Convert.ToDecimal(reader["ITEM_SALE_PRICE"]) : 0,
                                        itemAqabaPrice = reader["ITEM_AQABA_PRICE"] != DBNull.Value ?
                                            Convert.ToDecimal(reader["ITEM_AQABA_PRICE"]) : 0,
                                        trnCap = reader["TRN_CAP"] != DBNull.Value ?
                                            Convert.ToDecimal(reader["TRN_CAP"]) : 0,
                                        trnExdate = reader["TRN_EXDATE"] != DBNull.Value ?
                                            Convert.ToDateTime(reader["TRN_EXDATE"]).ToString("yyyy-MM-dd") : "",
                                        agreementDesc = reader["AGREEMENT_DESC"]?.ToString() ?? "",
                                        itemType = reader["ITEM_TYPE"]?.ToString() ?? "",
                                        mssStop = mssStop,
                                        actualQty = await GetActualQty(conn, reader["ITEM_CODE"]?.ToString())
                                    });
                                }
                            }
                        }
                    }

                    if (foundItems.Any())
                    {
                        // Check if all found items are stopped or have zero qty
                        var validItems = foundItems.Cast<dynamic>().Where(item => {
                            string stop = (item.mssStop ?? "").ToString().Trim().ToUpper();
                            return item.trnBqty > 0 && stop != "S";
                        }).ToList();

                        if (!validItems.Any())
                        {
                            string diagnosticMsg = await GetDiagnosticMessage(conn, itemCode, supplierId, storeNo, marketNo);
                            return Json(new
                            {
                                success = false,
                                message = diagnosticMsg
                            });
                        }

                        return Json(new
                        {
                            success = true,
                            data = foundItems,
                            supplierId = supplierId
                        });
                    }

                    string fallbackMsg = await GetDiagnosticMessage(conn, itemCode, supplierId, storeNo, marketNo);
                    return Json(new
                    {
                        success = false,
                        message = fallbackMsg
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "خطأ: " + ex.Message
                });
            }
        }

        private async Task<string> GetDiagnosticMessage(OracleConnection conn, string itemCode, int supplierId, string storeNo, string marketNo)
        {
            try
            {
                var allowExpiredAgreement = StoreAllowsExpiredAgreements(storeNo);
                string sql = @"
                    SELECT 
                        (SELECT COUNT(*) FROM ARMYGEN.SYSTEMF WHERE SYS_MINOR = :itemCode) AS IS_EXIST_IN_SYSTEM,
                        (SELECT COUNT(*) FROM ARMYINV.REQ_FOLLOW1 rf
                         INNER JOIN ARMYINV.MASTER_REQ mr ON mr.REQ_LINKNO = rf.RF1_LINKNO
                         WHERE rf.RF1_STNO = :itemCode 
                         AND mr.REQ_SUPPLIER = :supplierNo
                         AND (:allowExpiredAgreement = 1 OR trunc(mr.REQ_ENDATE) >= trunc(SYSDATE))) AS IS_LINKED_TO_SUPPLIER,
                        (SELECT COUNT(*) FROM COMMDIV.AGREEMENT_ITEMS ai
                         INNER JOIN COMMDIV.AGREEMENTS ag ON ag.AGRMNT_NO = ai.AGRMNT_NO
                         WHERE ai.ITEM_CODE = :itemCode
                         AND ag.AGRMNT_COMP_CODE = :supplierNo
                         AND ag.STATUS = 1 
                         AND (:allowExpiredAgreement = 1 OR trunc(ag.AGRMNT_END_DATE) >= trunc(SYSDATE))) AS HAS_VALID_AGREEMENT,
                        (SELECT COUNT(*) FROM COMMDIV.ITEMS_MARKET im
                         WHERE im.MARKET_ID = :marketNo
                         AND im.AGR_NO IN (
                            SELECT ai.AGRMNT_NO 
                            FROM COMMDIV.AGREEMENT_ITEMS ai
                            INNER JOIN COMMDIV.AGREEMENTS ag ON ag.AGRMNT_NO = ai.AGRMNT_NO
                            WHERE ai.ITEM_CODE = :itemCode
                            AND ag.AGRMNT_COMP_CODE = :supplierNo
                            AND ag.STATUS = 1 
                         )) AS IS_LINKED_TO_MARKET,
                        (SELECT COUNT(*) FROM JEHADJ.MOH moh
                         WHERE moh.SYS_MINOR = :itemCode
                         AND (:allowExpiredAgreement = 1 OR trunc(moh.J_EXDATE) >= trunc(SYSDATE))
                         AND moh.J_LINLKNO IN (
                            SELECT ai.AGRMNT_NO 
                            FROM COMMDIV.AGREEMENT_ITEMS ai
                            INNER JOIN COMMDIV.AGREEMENTS ag ON ag.AGRMNT_NO = ai.AGRMNT_NO
                            WHERE ai.ITEM_CODE = :itemCode
                            AND ag.AGRMNT_COMP_CODE = :supplierNo
                         )) AS IS_VALID_IN_MOH,
                        (SELECT COUNT(*) FROM ARMYINV.MASTER_STORE ms
                         WHERE ms.MSS_STNO = :itemCode
                         AND ms.MSS_STORE = :storeNo
                         AND NVL(ms.MSS_CQTY, 0) > 0) AS HAS_STOCK_IN_STORE,
                        (SELECT COUNT(*) FROM ARMYINV.MASTER_STORE ms
                         WHERE ms.MSS_STNO = :itemCode
                         AND ms.MSS_STORE = :storeNo
                         AND TRIM(UPPER(ms.MSS_STOP)) = 'S') AS IS_STOPPED_FLAG
                    FROM DUAL";

                using (var cmd = new OracleCommand(sql, conn))
                {
                    cmd.BindByName = true;
                    cmd.Parameters.Add("itemCode", itemCode);
                    cmd.Parameters.Add("supplierNo", supplierId);
                    cmd.Parameters.Add("storeNo", storeNo);
                    cmd.Parameters.Add("marketNo", marketNo);
                    cmd.Parameters.Add("allowExpiredAgreement", OracleDbType.Int32).Value = allowExpiredAgreement ? 1 : 0;

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            bool isExistInSystem = Convert.ToInt32(reader["IS_EXIST_IN_SYSTEM"]) > 0;
                            bool isLinkedToSupplier = Convert.ToInt32(reader["IS_LINKED_TO_SUPPLIER"]) > 0;
                            bool hasValidAgreement = Convert.ToInt32(reader["HAS_VALID_AGREEMENT"]) > 0;
                            bool isLinkedToMarket = Convert.ToInt32(reader["IS_LINKED_TO_MARKET"]) > 0;
                            bool isValidInMoh = Convert.ToInt32(reader["IS_VALID_IN_MOH"]) > 0;
                            bool hasStockInStore = Convert.ToInt32(reader["HAS_STOCK_IN_STORE"]) > 0;
                            bool isStopped = Convert.ToInt32(reader["IS_STOPPED_FLAG"]) > 0;

                            if (!isExistInSystem) return "المادة غير موجودة في النظام";
                            if (!isLinkedToSupplier) return "المادة غير مربوطة بهذا المورد";
                            if (!hasValidAgreement) return "لا يوجد اتفاقية سارية ومفعلة لهذه المادة";
                            if (!isLinkedToMarket) return "غير معرفة على هذه السوق";
                            if (!isValidInMoh) return "هذه المادة غير معاينة";
                            if (isStopped) return "موقوفة";
                            if (!hasStockInStore) return "لا يوجد رصيد لهذه المادة في المستودع المختار";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return "خطأ في التشخيص: " + ex.Message;
            }

            return "المادة غير متاحة لسبب غير معروف";
        }

        private async Task<decimal> GetActualQty(OracleConnection conn, string itemCode)
        {
            if (string.IsNullOrEmpty(itemCode)) return 0;
            try
            {
                using (var cmd = new OracleCommand("BRANCHES.GET_UNVOUCHERED_ITEM_QTY", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.BindByName = true;

                    // Return value (الناتج من الفنكشن)
                    var retParam = new OracleParameter("RETURN_VALUE", OracleDbType.Decimal)
                    {
                        Direction = ParameterDirection.ReturnValue
                    };
                    cmd.Parameters.Add(retParam);

                    // Input parameter
                    cmd.Parameters.Add("p_item_no", OracleDbType.Varchar2).Value = itemCode;

                    await cmd.ExecuteNonQueryAsync();

                    var result = retParam.Value;
                    if (result == null || result == DBNull.Value) return 0;
                    return decimal.TryParse(result.ToString(), out decimal val) ? val : 0;
                }
            }
            catch
            {
                return 0;
            }
        }

        [HttpGet]
        public async Task<JsonResult> DiagnoseItem(string itemCode, int supplierId, string storeNo, string marketNo)
        {
            if (string.IsNullOrEmpty(itemCode))
            {
                return Json(new { success = false, message = "يرجى إدخال رقم المادة" });
            }

            try
            {
                using (var conn = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await conn.OpenAsync();
                    string message = await GetDiagnosticMessage(conn, itemCode, supplierId, storeNo, marketNo);
                    return Json(new { success = true, message = message });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        [HttpGet]
        public async Task<JsonResult> GetItemActualQty(string itemCode)
        {
            if (string.IsNullOrEmpty(itemCode))
            {
                return Json(new { success = false, actualQty = 0 });
            }

            try
            {
                using (var conn = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await conn.OpenAsync();
                    decimal qty = await GetActualQty(conn, itemCode);
                    return Json(new { success = true, actualQty = qty });
                }
            }
            catch
            {
                return Json(new { success = false, actualQty = 0 });
            }
        }

        // Method 2: Add Item to Existing Receipt (محسّنة)
        [HttpPost]
        public async Task<JsonResult> AddItemToExistingReceipt([FromBody] AddItemToReceiptRequest request)
        {
            try
            {
                // ✅ اسم المستخدم الذي يقوم بإضافة المادة
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. التحقق من وجود الوصل والحصول على البيانات الضرورية
                            long rId = 0;
                            int receiptFlag = 0;
                            int supplierNo = 0;
                            string storeNo = "";

                            var checkReceiptQuery = @"
                        SELECT R_ID, RECIPT_FLAG, SUPPLIER_NO, STORE
                        FROM BRANCHES.RECIPTS_MASTER 
                        WHERE RECIPT_NO = :receiptNo";

                            using (var cmd = new OracleCommand(checkReceiptQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add(new OracleParameter("receiptNo", request.ReceiptNo));

                                using (var reader = await cmd.ExecuteReaderAsync())
                                {
                                    if (await reader.ReadAsync())
                                    {
                                        rId = Convert.ToInt64(reader["R_ID"]);
                                        receiptFlag = reader["RECIPT_FLAG"] != DBNull.Value ?
                                            Convert.ToInt32(reader["RECIPT_FLAG"]) : 0;
                                        supplierNo = reader["SUPPLIER_NO"] != DBNull.Value ?
                                            Convert.ToInt32(reader["SUPPLIER_NO"]) : 0;
                                        storeNo = reader["STORE"]?.ToString() ?? "";
                                    }
                                    else
                                    {
                                        throw new Exception("الوصل غير موجود");
                                    }
                                }
                            }

                            // 2. التحقق من حالة الوصل
                            if (receiptFlag == 2)
                            {
                                throw new Exception("لا يمكن إضافة مواد لوصل محول إلى فاتورة");
                            }

                            if (receiptFlag == 3)
                            {
                                throw new Exception("لا يمكن إضافة مواد لوصل ملغي");
                            }

                            // 3. التحقق من عدم وجود المادة مسبقاً
                            var checkItemQuery = @"
                        SELECT COUNT(*) 
                        FROM BRANCHES.RECIPTS_DTL 
                        WHERE RECIPT_NO = :receiptNo 
                        AND ITEM_CODE = :itemCode";

                            using (var cmd = new OracleCommand(checkItemQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add(new OracleParameter("receiptNo", request.ReceiptNo));
                                cmd.Parameters.Add(new OracleParameter("itemCode", request.ItemCode));

                                var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                                if (count > 0)
                                {
                                    throw new Exception("المادة موجودة مسبقاً في هذا الوصل. استخدم التعديل بدلاً من الإضافة");
                                }
                            }

                            // 4. إضافة المادة في RECIPTS_DTL فقط
                            var insertItemQuery = @"
                        INSERT INTO BRANCHES.RECIPTS_DTL 
                        (RECIPT_NO, ITEM_CODE, ITEM_QTY, ITEM_SALE_PRICE, ITEM_AQABA_PRICE, R_ID, MSS_EXDATE)
                        VALUES 
                        (:receiptNo, :itemCode, :itemQty, :itemSalePrice, :itemAqabaPrice, :rId, TO_DATE(:expiryDate, 'YYYY-MM-DD'))";

                            using (var cmd = new OracleCommand(insertItemQuery, conn))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add(new OracleParameter("receiptNo", request.ReceiptNo));
                                cmd.Parameters.Add(new OracleParameter("itemCode", request.ItemCode));
                                cmd.Parameters.Add(new OracleParameter("itemQty", request.Quantity));
                                cmd.Parameters.Add(new OracleParameter("itemSalePrice", request.SalePrice));
                                cmd.Parameters.Add(new OracleParameter("itemAqabaPrice", request.AqabaPrice));
                                cmd.Parameters.Add(new OracleParameter("rId", rId));
                                cmd.Parameters.Add(new OracleParameter("expiryDate", (object)request.ExpiryDate ?? DBNull.Value));

                                await cmd.ExecuteNonQueryAsync();
                            }

                            // ✅ ختم اسم المستخدم الذي أضاف المادة على الهدر (ضمن نفس المعاملة)
                            using (var updUser = new OracleCommand(
                                "UPDATE BRANCHES.RECIPTS_MASTER SET USER_NAME = :userName WHERE RECIPT_NO = :receiptNo AND R_ID = :rId", conn))
                            {
                                updUser.Transaction = transaction;
                                updUser.Parameters.Add(new OracleParameter("userName", OracleDbType.Varchar2)
                                {
                                    Value = currentUser?.UserName ?? (object)DBNull.Value
                                });
                                updUser.Parameters.Add(new OracleParameter("receiptNo", request.ReceiptNo));
                                updUser.Parameters.Add(new OracleParameter("rId", rId));
                                await updUser.ExecuteNonQueryAsync();
                            }

                            transaction.Commit();

                            return Json(new
                            {
                                success = true,
                                message = $"تم إضافة المادة {request.ItemCode} للوصل بنجاح",
                                receiptNo = request.ReceiptNo,
                                itemCode = request.ItemCode,
                                supplierNo = supplierNo
                            });
                        }
                        catch (Exception)
                        {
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
                    message = "خطأ في إضافة المادة: " + ex.Message
                });
            }
        }

        // Model Class
        public class AddItemToReceiptRequest
        {
            public string ReceiptNo { get; set; }
            public string ItemCode { get; set; }
            public decimal Quantity { get; set; }
            public decimal SalePrice { get; set; }
            public decimal AqabaPrice { get; set; }
            public string ExpiryDate { get; set; }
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

            // ✅ إذا كانت القيمة أصلاً DateTime (كما هو الحال مع عمود DATE في Oracle)
            // نأخذها مباشرة بدون تحويلها لنص، لتجنب اختلاف الـ Culture بين الأجهزة
            if (value is DateTime dt)
                return dt;

            // احتياطي: تحليل صريح بثقافة ثابتة (InvariantCulture) لا تعتمد على إعدادات الخادم
            if (DateTime.TryParse(value.ToString(),
                                  System.Globalization.CultureInfo.InvariantCulture,
                                  System.Globalization.DateTimeStyles.None,
                                  out DateTime result))
                return result;

            return DateTime.MinValue;
        }


        [HttpPost]
        public async Task<JsonResult> SaveReceipt([FromBody] SaveReceiptRequest request)
        {
            try
            {
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                int userType = currentUser.USERTYPE;

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    string sql = @"BEGIN 
                        COMMDIV.SP_SAVE_RECEIPT(
                            P_SUPPLIER_NO => :P_SUPPLIER_NO,
                            P_STORE_NO => :P_STORE_NO,
                            P_MARKET_NO => :P_MARKET_NO,
                            P_USER_TYPE => :P_USER_TYPE,
                            P_ITEMS_XML => XMLTYPE(:P_ITEMS_XML),
                            P_RECEIPT_NO => :P_RECEIPT_NO,
                            P_R_ID => :P_R_ID,
                            P_SUCCESS => :P_SUCCESS,
                            P_MESSAGE => :P_ERROR_MSG
                        ); 
                    END;";
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.CommandType = CommandType.Text;
                        cmd.BindByName = true;

                        // تحويل المواد إلى XML
                        var xmlDoc = new XDocument(
                            new XElement("Items",
                                request.Items.Select(item =>
                                    new XElement("Item",
                                        new XElement("ItemCode", item.ItemCode),
                                        new XElement("Quantity", item.Quantity),
                                        new XElement("Price", item.Price),
                                        new XElement("AqabaPrice", item.AqabaPrice),
                                        // ✅ إرسال التاريخ بفورمات ثابت yyyy-MM-dd دائماً
                                        // لتجنب اختلاف الفورمات بين الأجهزة داخل البروسيجر Oracle
                                        new XElement("TrnExdate",
                                            !string.IsNullOrWhiteSpace(item.TrnExdate) &&
                                            DateTime.TryParse(
                                                item.TrnExdate,
                                                System.Globalization.CultureInfo.InvariantCulture,
                                                System.Globalization.DateTimeStyles.None,
                                                out DateTime parsedExdate) &&
                                            parsedExdate > DateTime.MinValue
                                                ? parsedExdate.ToString("yyyy-MM-dd")
                                                : "")
                                    )
                                )
                            )
                        );

                        string itemsXml = xmlDoc.ToString();

                        // Input Parameters
                        cmd.Parameters.Add("P_SUPPLIER_NO", OracleDbType.Int32).Value = request.SupplierId;
                        cmd.Parameters.Add("P_STORE_NO", OracleDbType.Int32).Value = request.StoreNo;
                        cmd.Parameters.Add("P_MARKET_NO", OracleDbType.Int32).Value = request.MarketNo;
                        cmd.Parameters.Add("P_USER_TYPE", OracleDbType.Int32).Value = userType;
                        cmd.Parameters.Add("P_ITEMS_XML", OracleDbType.Clob).Value = itemsXml;
                        // ملاحظة: BRANCHES.SP_SAVE_RECEIPT لا يقبل P_USER_NAME،
                        // لذلك نختم اسم المستخدم عبر UPDATE مباشر بعد النجاح (master يسمح بـ SQL مباشر).

                        // Output Parameters
                        var receiptNoParam = cmd.Parameters.Add("P_RECEIPT_NO", OracleDbType.Varchar2, 50);
                        receiptNoParam.Direction = ParameterDirection.Output;

                        var rIdParam = cmd.Parameters.Add("P_R_ID", OracleDbType.Int64);
                        rIdParam.Direction = ParameterDirection.Output;

                        var successParam = cmd.Parameters.Add("P_SUCCESS", OracleDbType.Int32);
                        successParam.Direction = ParameterDirection.Output;

                        var errorMsgParam = cmd.Parameters.Add("P_ERROR_MSG", OracleDbType.Varchar2, 500);
                        errorMsgParam.Direction = ParameterDirection.Output;

                        await cmd.ExecuteNonQueryAsync();

                        int success = Convert.ToInt32(successParam.Value.ToString());
                        string errorMsg = errorMsgParam.Value.ToString();

                        if (success == 1)
                        {
                            string newReceiptNo = receiptNoParam.Value.ToString();

                            // ✅ تسجيل اسم المستخدم الذي أدخل الوصل على الهدر (UPDATE مباشر بعد النجاح)
                            using (var updUser = new OracleCommand(
                                "UPDATE BRANCHES.RECIPTS_MASTER SET USER_NAME = :userName WHERE RECIPT_NO = :receiptNo", conn))
                            {
                                updUser.Parameters.Add(new OracleParameter("userName", OracleDbType.Varchar2)
                                {
                                    Value = currentUser?.UserName ?? (object)DBNull.Value
                                });
                                updUser.Parameters.Add(new OracleParameter("receiptNo", OracleDbType.Varchar2)
                                {
                                    Value = newReceiptNo
                                });
                                await updUser.ExecuteNonQueryAsync();
                            }

                            return Json(new
                            {
                                success = true,
                                message = errorMsg,
                                receiptNo = newReceiptNo,
                                rId = Convert.ToInt64(rIdParam.Value.ToString())
                            });
                        }
                        else
                        {
                            return Json(new
                            {
                                success = false,
                                message = errorMsg
                            });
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
        public async Task<IActionResult> SearchReceipt(string last4Digits, string marketCode, string selectedYear)
        {
            List<ReceiptItem> results = new List<ReceiptItem>();

            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            int userType = currentUser.USERTYPE;
            bool isMarketUser = userType == 1;
            ViewBag.IsMarketUser = isMarketUser;
            ViewBag.MarketCode = marketCode;

            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    string yearPrefix = !string.IsNullOrEmpty(selectedYear) ? selectedYear.Substring(2, 2) : DateTime.Now.ToString("yy");
                    string currentYear = selectedYear ?? DateTime.Now.Year.ToString();

                    bool hasLast4Digits = !string.IsNullOrWhiteSpace(last4Digits);
                    ViewBag.AllowEditing = hasLast4Digits;

                    using (var cmd = new OracleCommand("COMMDIV.SP_SEARCH_RECEIPTS1", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.BindByName = true;

                        if (hasLast4Digits)
                        {
                            // البحث عن وصل محدد
                            string fullReceiptNo = $"{yearPrefix}-{marketCode.PadLeft(4, '0')}-{last4Digits.PadLeft(6, '0')}";
                            cmd.Parameters.Add("p_receiptNo", OracleDbType.Varchar2).Value = fullReceiptNo;
                            cmd.Parameters.Add("p_pattern", OracleDbType.Varchar2).Value = DBNull.Value;
                        }
                        else
                        {
                            // البحث عن جميع وصولات السوق
                            string pattern = $"{yearPrefix}-{marketCode.PadLeft(4, '0')}-%";
                            cmd.Parameters.Add("p_receiptNo", OracleDbType.Varchar2).Value = DBNull.Value;
                            cmd.Parameters.Add("p_pattern", OracleDbType.Varchar2).Value = pattern;
                        }

                        cmd.Parameters.Add("p_maxRows", OracleDbType.Int32).Value = 20;

                        OracleParameter existsParam = new OracleParameter("p_exists", OracleDbType.Int32);
                        existsParam.Direction = ParameterDirection.Output;
                        cmd.Parameters.Add(existsParam);

                        cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            int exists = Convert.ToInt32(existsParam.Value.ToString());

                            if (hasLast4Digits && exists == 0)
                            {
                                ViewBag.ErrorMessage = "الوصل غير موجود";
                                return PartialView("_ReceiptItemsPartial", results);
                            }

                            while (await reader.ReadAsync())
                            {
                                results.Add(new ReceiptItem
                                {
                                    ReciptNo = reader["RECIPT_NO"]?.ToString() ?? "",
                                    ItemCode = reader["ITEM_CODE"]?.ToString() ?? "",
                                    ItemQty = reader["ITEM_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_QTY"]) : 0,
                                    SalePrice = reader["ITEM_SALE_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_SALE_PRICE"]) : 0,
                                    AqabaPrice = reader["ITEM_AQABA_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEM_AQABA_PRICE"]) : 0,
                                    R_ID = reader["R_ID"]?.ToString() ?? "",
                                    ReciptFlag = reader["RECIPT_FLAG"] != DBNull.Value ? Convert.ToInt32(reader["RECIPT_FLAG"]) : 0,
                                    Notes = reader["NOTES"]?.ToString() ?? "",
                                    StoreNo = reader["STORE"]?.ToString() ?? "",
                                    TrnExdate = reader["MSS_EXDATE"] != DBNull.Value ? 
                                                Convert.ToDateTime(reader["MSS_EXDATE"]).ToString("yyyy-MM-dd") : null
                                });
                            }
                        }
                    }
                }

                // ✅ فحص إذا كان الوصل يحتوي على مستودع 17
                bool hasStore17 = results.Any(r => r.StoreNo == "17");
                ViewBag.HasStore17 = hasStore17;
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "حدث خطأ أثناء البحث: " + ex.Message;
            }

            // ✅ جلب معلومات المستخدم لتحديد إذا كان من المستودعات
            AppUser user = await _userManager.GetUserAsync(HttpContext.User);
            ViewBag.IsWarehouseUser = (user.BRANCHID == "990");

            return PartialView("_ReceiptItemsPartial", results);
        }
        [HttpPost]
        public async Task<JsonResult> DeleteReceipt(string receiptNo, string rid)
        {
            if (string.IsNullOrWhiteSpace(receiptNo))
            {
                return Json(new { success = false, message = "رقم الوصل غير موجود" });
            }

            try
            {
                // ✅ اسم المستخدم الذي يقوم بإلغاء الوصل
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    object ridValue = DBNull.Value;
                    if (!string.IsNullOrWhiteSpace(rid))
                    {
                        if (!decimal.TryParse(rid, out var parsedRid))
                        {
                            return Json(new { success = false, message = "رقم R_ID غير صحيح" });
                        }

                        ridValue = parsedRid;
                    }

                    // أولاً نجيب قيمة RECIPT_FLAG
                    int? vFlag = null;
                    using (var checkCmd = conn.CreateCommand())
                    {
                        checkCmd.BindByName = true;
                        checkCmd.CommandText = @"
                    SELECT RECIPT_FLAG 
                    FROM BRANCHES.RECIPTS_MASTER
                    WHERE RECIPT_NO = :receiptNo
                      AND (:ridCheck IS NULL OR R_ID = :ridValue)";
                        checkCmd.Parameters.Add(new OracleParameter("receiptNo", OracleDbType.Varchar2) { Value = receiptNo });
                        checkCmd.Parameters.Add(new OracleParameter("ridCheck", OracleDbType.Decimal) { Value = ridValue });
                        checkCmd.Parameters.Add(new OracleParameter("ridValue", OracleDbType.Decimal) { Value = ridValue });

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
                            updateCmd.BindByName = true;
                            updateCmd.CommandText = @"
                        UPDATE BRANCHES.RECIPTS_MASTER
                        SET RECIPT_FLAG = 3,
                            NUM_OF_PRINT = 0,
                            PRINT_DATE = NULL,
                            USER_NAME = :userName
                        WHERE RECIPT_NO = :receiptNo
                          AND (:ridCheck IS NULL OR R_ID = :ridValue)
                          AND RECIPT_FLAG = :vFlag";
                            updateCmd.Parameters.Add(new OracleParameter("userName", OracleDbType.Varchar2) { Value = currentUser?.UserName ?? (object)DBNull.Value });
                            updateCmd.Parameters.Add(new OracleParameter("receiptNo", OracleDbType.Varchar2) { Value = receiptNo });
                            updateCmd.Parameters.Add(new OracleParameter("ridCheck", OracleDbType.Decimal) { Value = ridValue });
                            updateCmd.Parameters.Add(new OracleParameter("ridValue", OracleDbType.Decimal) { Value = ridValue });
                            updateCmd.Parameters.Add(new OracleParameter("vFlag", OracleDbType.Int32) { Value = vFlag });

                            int rows = await updateCmd.ExecuteNonQueryAsync();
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
        public async Task<IActionResult> UpdateQty(string itemCode, int newQty, string fullReceiptNo, string storeNo, string expiryDate)
        {
            try
            {
                // ✅ اسم المستخدم الذي يقوم بتعديل الكمية
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    using (var cmd = new OracleCommand("COMMDIV.SP_UPDATE_RECEIPT_ITEM_QTY", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.BindByName = true; // ✅ ضروري لضمان مطابقة المتغيرات بالأسماء وليس الترتيب

                        // المعاملات الداخلة
                        cmd.Parameters.Add("p_itemCode", OracleDbType.Varchar2).Value = itemCode ?? (object)DBNull.Value;
                        cmd.Parameters.Add("p_newQty", OracleDbType.Varchar2).Value = newQty.ToString(); // ✅ تحويل لنص ليطابق الـ Procedure
                        cmd.Parameters.Add("p_fullReceiptNo", OracleDbType.Varchar2).Value = fullReceiptNo ?? (object)DBNull.Value;
                        cmd.Parameters.Add("p_storeNo", OracleDbType.Varchar2).Value = storeNo ?? (object)DBNull.Value;
                        cmd.Parameters.Add("p_expiryDate", OracleDbType.Varchar2).Value = expiryDate ?? (object)DBNull.Value;
                        cmd.Parameters.Add("p_userName", OracleDbType.Varchar2).Value =
                            currentUser?.UserName ?? (object)DBNull.Value;

                        // المعاملات الخارجة
                        OracleParameter successParam = new OracleParameter("p_success", OracleDbType.Decimal);
                        successParam.Direction = ParameterDirection.Output;
                        cmd.Parameters.Add(successParam);

                        OracleParameter messageParam = new OracleParameter("p_message", OracleDbType.Varchar2, 2000); // زيادة السعة
                        messageParam.Direction = ParameterDirection.Output;
                        cmd.Parameters.Add(messageParam);

                        OracleParameter availableQtyParam = new OracleParameter("p_availableQty", OracleDbType.Decimal);
                        availableQtyParam.Direction = ParameterDirection.Output;
                        cmd.Parameters.Add(availableQtyParam);

                        // تنفيذ الـ Procedure
                        await cmd.ExecuteNonQueryAsync();

                        // قراءة النتائج
                        int success = Convert.ToInt32(successParam.Value.ToString());
                        string message = messageParam.Value.ToString();
                        int availableQty = availableQtyParam.Value != DBNull.Value ?
                                           Convert.ToInt32(availableQtyParam.Value.ToString()) : 0;

                        return Json(new
                        {
                            success = success == 1,
                            message = message,
                            availableQty = availableQty
                        });
                    }
                }
            }
            catch (OracleException oracleEx)
            {
                return Json(new
                {
                    success = false,
                    message = "خطأ في قاعدة البيانات: " + oracleEx.Message
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "حدث خطأ أثناء حفظ الكمية: " + ex.Message
                });
            }
        }
        // إضافة هذه الـ Actions إلى SupplierController الموجود

        [HttpPost]
        public async Task<IActionResult> PrintReceipt(string receiptNo, string marketCode, string storeNo, string selectedYear)
        {
            try
            {
                // إضافة تسجيل للتشخيص
                Console.WriteLine($"PrintReceipt called with: receiptNo={receiptNo}, marketCode={marketCode}, storeNo={storeNo}");

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    // بناء رقم الوصل الكامل مسبقاً
                    string yearPrefix = !string.IsNullOrEmpty(selectedYear) ? selectedYear.Substring(2, 2) : DateTime.Now.ToString("yy");
                    string fullReceiptNo = $"{yearPrefix}-{marketCode.PadLeft(4, '0')}-{receiptNo.PadLeft(6, '0')}";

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
                    ViewBag.UserType = user?.USERTYPE ?? 0;
                    ViewBag.UserBranchId = user?.BRANCHID;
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
                // ============================================
                // 1. التحقق من المستخدم
                // ============================================
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);

                if (currentUser == null)
                {
                    return Json(new { success = false, message = "الرجاء تسجيل الدخول" });
                }

                int userType = currentUser.USERTYPE;
                bool isMarketUser = userType == 1;
                string userId = currentUser.UserName ?? "SYSTEM";
                string branchId = currentUser.BRANCHID; // ✅ جلب BRANCHID

                // ✅ السماح لـ USERTYPE = 1 (أسواق) و 3 (أدمن) والمستودعات (BRANCHID = 990)
                if (currentUser.USERTYPE != 1 && currentUser.USERTYPE != 3 && branchId != "990")
                {
                    return Json(new { success = false, message = "هذه العملية متاحة للأسواق والإدارة والمستودعات فقط" });
                }

                // ============================================
                // 2. التحقق من المدخلات الأساسية
                // ============================================
                if (string.IsNullOrEmpty(receiptNo) ||
                    string.IsNullOrEmpty(marketCode) ||
                    string.IsNullOrEmpty(storeNo))
                {
                    return Json(new { success = false, message = "بيانات الوصل غير مكتملة" });
                }

                // ============================================
                // 3. استخراج رقم السوق من رقم الوصل والتحقق
                // ============================================
                string extractedMarketFromReceipt = "";
                if (!string.IsNullOrEmpty(receiptNo))
                {
                    string[] parts = receiptNo.Split('-');
                    if (parts.Length >= 2)
                    {
                        extractedMarketFromReceipt = parts[1].TrimStart('0');
                    }
                    else
                    {
                        return Json(new { success = false, message = "⚠️ صيغة رقم الوصل غير صحيحة" });
                    }
                }

                if (marketCode != extractedMarketFromReceipt)
                {
                    return Json(new
                    {
                        success = false,
                        message = $"⚠️ خطأ أمني: رقم السوق المُرسل ({marketCode}) لا يطابق رقم السوق في الوصل ({extractedMarketFromReceipt})"
                    });
                }

                // ============================================
                // 4. التحقق من بيانات الوصل في قاعدة البيانات
                // ============================================
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    string validateQuery = @"
    SELECT STORE, RECIPT_FLAG, RECIPT_NO
    FROM BRANCHES.RECIPTS_MASTER
    WHERE RECIPT_NO = :receiptNo
    AND ROWNUM = 1";

                    using (var validateCmd = new OracleCommand(validateQuery, conn))
                    {
                        validateCmd.Parameters.Add("receiptNo", OracleDbType.Varchar2).Value = receiptNo;

                        using (var reader = await validateCmd.ExecuteReaderAsync())
                        {
                            if (!await reader.ReadAsync())
                            {
                                return Json(new { success = false, message = "الوصل غير موجود في قاعدة البيانات" });
                            }

                            string dbStoreNo = reader["STORE"]?.ToString();
                            int reciptFlag = Convert.ToInt32(reader["RECIPT_FLAG"]);
                            string dbReceiptNo = reader["RECIPT_NO"]?.ToString();

                            if (reciptFlag != 1)
                            {
                                string flagMessage = reciptFlag == 2 ? "الوصل محول إلى فاتورة مسبقاً" : "الوصل ملغي";
                                return Json(new { success = false, message = flagMessage });
                            }

                            if (storeNo != dbStoreNo)
                            {
                                return Json(new
                                {
                                    success = false,
                                    message = $"⚠️ خطأ أمني: المستودع المُرسل ({storeNo}) لا يطابق المستودع الأصلي ({dbStoreNo})"
                                });
                            }

                            if (receiptNo != dbReceiptNo)
                            {
                                return Json(new
                                {
                                    success = false,
                                    message = "⚠️ خطأ أمني: رقم الوصل غير متطابق"
                                });
                            }

                            string dbExtractedMarket = "";
                            if (!string.IsNullOrEmpty(dbReceiptNo))
                            {
                                string[] dbParts = dbReceiptNo.Split('-');
                                if (dbParts.Length >= 2)
                                {
                                    dbExtractedMarket = dbParts[1].TrimStart('0');

                                    if (marketCode != dbExtractedMarket)
                                    {
                                        return Json(new
                                        {
                                            success = false,
                                            message = $"⚠️ خطأ أمني: رقم السوق ({marketCode}) لا يطابق السوق في قاعدة البيانات ({dbExtractedMarket})"
                                        });
                                    }
                                }
                            }
                        }
                    }

                    // ============================================
                    // 4.5. فحص الأسعار قبل التحويل 🆕
                    // ============================================
                    // نحدد الأعمدة والمستودع حسب السوق
                    bool isAqabaMarket = marketCode == "507";
                    string priceColumn = isAqabaMarket ? "rd.ITEM_AQABA_PRICE" : "rd.ITEM_SALE_PRICE";
                    string masterStoreCondition = isAqabaMarket ? "33" : "rm.STORE";

                    string priceCheckQuery = $@"
SELECT 
    rd.ITEM_CODE,
    {priceColumn} AS RECEIPT_PRICE,
    ms.MSS_PRICE AS MASTER_PRICE,
    ms.MSS_STORE AS MASTER_STORE,
    rm.STORE AS RECEIPT_STORE
FROM BRANCHES.RECIPTS_DTL rd
INNER JOIN BRANCHES.RECIPTS_MASTER rm 
    ON rd.RECIPT_NO = rm.RECIPT_NO
LEFT JOIN ARMYINV.MASTER_STORE ms 
    ON rd.ITEM_CODE = ms.MSS_STNO
    AND ms.MSS_STORE = {masterStoreCondition}
WHERE rd.RECIPT_NO = :receiptNo
AND ({priceColumn} != ms.MSS_PRICE OR ms.MSS_PRICE IS NULL)";

                    using (var priceCheckCmd = new OracleCommand(priceCheckQuery, conn))
                    {
                        priceCheckCmd.Parameters.Add("receiptNo", OracleDbType.Varchar2).Value = receiptNo;

                        using (var priceReader = await priceCheckCmd.ExecuteReaderAsync())
                        {
                            var priceErrors = new List<string>();

                            while (await priceReader.ReadAsync())
                            {
                                string itemCode = priceReader["ITEM_CODE"]?.ToString();
                                decimal receiptPrice = Convert.ToDecimal(priceReader["RECEIPT_PRICE"]);

                                if (priceReader["MASTER_PRICE"] == DBNull.Value)
                                {
                                    priceErrors.Add($"المادة رقم ({itemCode}) غير موجودة في جدول الأسعار الرئيسي");
                                }
                                else
                                {
                                    decimal masterPrice = Convert.ToDecimal(priceReader["MASTER_PRICE"]);
                                    priceErrors.Add($"المادة رقم ({itemCode}): سعر الوصل {receiptPrice} لا يطابق السعر الرئيسي {masterPrice}");
                                }
                            }

                            if (priceErrors.Count > 0)
                            {
                                string errorMessage = "⚠️ خطأ في الأسعار:\n" + string.Join("\n", priceErrors);
                                return Json(new
                                {
                                    success = false,
                                    message = errorMessage
                                });
                            }
                        }
                    }
                    // ============================================ 
                    // 5. فحص توفر الكميات مسبقاً عبر البروسيجر
                    // ============================================
                    using (var checkCmd = new OracleCommand("commdiv.SP_CHECK_RECEIPT_QUANTITY", conn))
                    {
                        checkCmd.CommandType = CommandType.StoredProcedure;
                        checkCmd.Parameters.Add("p_receipt_no", OracleDbType.Varchar2).Value = receiptNo;
                        
                        var pCheckSuccess = checkCmd.Parameters.Add("o_success", OracleDbType.Int32);
                        pCheckSuccess.Direction = ParameterDirection.Output;

                        var pCheckMessage = checkCmd.Parameters.Add("o_message", OracleDbType.Varchar2, 4000);
                        pCheckMessage.Direction = ParameterDirection.Output;

                        await checkCmd.ExecuteNonQueryAsync();

                        int checkSuccess = Convert.ToInt32(pCheckSuccess.Value.ToString());
                        string checkMessage = pCheckMessage.Value?.ToString() ?? "";

                        if (checkSuccess == 0)
                        {
                            return Json(new { success = false, message = checkMessage });
                        }
                    }

                    // ============================================
                    // 6. استدعاء البروسيجر الأساسي للتحويل
                    // ============================================
                    using (var cmd = new OracleCommand("SP_SAVE_AND_CONVERT_RECEIPT", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Input Parameters
                        cmd.Parameters.Add("p_receipt_no", OracleDbType.Varchar2).Value = receiptNo;
                        cmd.Parameters.Add("p_market_code", OracleDbType.Varchar2).Value = marketCode;
                        cmd.Parameters.Add("p_store_no", OracleDbType.Varchar2).Value = storeNo;
                        cmd.Parameters.Add("p_expiry_dates", OracleDbType.Clob).Value = expiryDates ?? "";
                        cmd.Parameters.Add("p_user_id", OracleDbType.Varchar2).Value = userId;

                        // Output Parameters
                        var pSuccess = cmd.Parameters.Add("o_success", OracleDbType.Int32);
                        pSuccess.Direction = ParameterDirection.Output;

                        var pMessage = cmd.Parameters.Add("o_message", OracleDbType.Varchar2, 500);
                        pMessage.Direction = ParameterDirection.Output;

                        var pVoucher = cmd.Parameters.Add("o_voucher", OracleDbType.Varchar2, 50);
                        pVoucher.Direction = ParameterDirection.Output;

                        var pSer = cmd.Parameters.Add("o_ser", OracleDbType.Int32);
                        pSer.Direction = ParameterDirection.Output;

                        await cmd.ExecuteNonQueryAsync();

                        // ============================================
                        // 6. قراءة النتائج + إنشاء Token مشفر
                        // ============================================
                        int success = Convert.ToInt32(pSuccess.Value.ToString());
                        string message = pMessage.Value?.ToString() ?? "";
                        string voucher = pVoucher.Value?.ToString() ?? "";
                        string ser = pSer.Value?.ToString() ?? "";

                        if (success == 1)
                        {
                            // ✅ إنشاء Token مشفر صالح لمدة 5 دقائق
                            string encryptedToken = EncryptionHelper.CreatePrintToken(voucher, marketCode, validMinutes: 5);

                            // 🔒 رابط الطباعة يحتوي فقط على التوكن
                            string printUrl = $"/Supplier/PrintInvoice?token={encryptedToken}";

                            return Json(new
                            {
                                success = true,
                                message = message,
                                printUrl = printUrl,
                                voucher = voucher,
                                ser = ser
                            });
                        }
                        else
                        {
                            return Json(new
                            {
                                success = false,
                                message = message
                            });
                        }
                    }
                }
            }
            catch (OracleException oex)
            {
                return Json(new { success = false, message = $"خطأ في قاعدة البيانات: {oex.Message}" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }


        /// <summary>
        /// 🔑 صفحة البحث والطباعة للأدمن
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "AdminPrintSearch,admin")]
        public async Task<IActionResult> AdminPrintSearch()
        {
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);

            if (currentUser == null)
                return RedirectToAction("Login", "Account");

            //if (currentUser.USERTYPE != 1 && currentUser.USERTYPE != 3)
            //    return Content("<h2 style='color:red; text-align:center; margin-top:50px;'>⚠️ هذه الصفحة متاحة للمسؤولين والأسواق فقط</h2>");

            ViewBag.UserType = currentUser.USERTYPE;
            ViewBag.BranchId = currentUser.BRANCHID;
            
            // 🗓️ إرسال إعدادات أيام البحث للواجهة
            ViewBag.MaxOldInvoiceDays = _configuration.GetValue<int>("ApiSettings:Logging:InvoiceSettings:MaxOldInvoiceDays");
            ViewBag.MaxWarehouseInvoiceDays = _configuration.GetValue<int>("ApiSettings:Logging:InvoiceSettings:MaxWarehouseInvoiceDays");

            return View();
        }




        [HttpPost]
        [Authorize(Roles = "AdminPrintSearch,admin")]
        public async Task<IActionResult> AdminSearchInvoices(string voucher, string marketCode, string dateFrom, string dateTo)
        {
            try
            {
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);

                if (currentUser == null || (currentUser.USERTYPE != 1 && currentUser.USERTYPE != 3 && currentUser.BRANCHID != "990"))
                {
                    return Json(new { success = false, message = "غير مصرح لك بهذه العملية" });
                }

                bool isWarehouseUser = currentUser.BRANCHID == "990";
                bool isAdmin = currentUser.USERTYPE == 3;

                // 🗓️ تحديد عدد أيام البحث المسموحة من الملف (appsettings.json)
                int maxOldDays = isAdmin ? 
                    _configuration.GetValue<int>("ApiSettings:Logging:InvoiceSettings:MaxOldInvoiceDays") : 
                    _configuration.GetValue<int>("ApiSettings:Logging:InvoiceSettings:MaxWarehouseInvoiceDays");
                
                // إذا كان المستخدم مستودع، نتحقق من نطاق التاريخ المدخل
                if (isWarehouseUser && !string.IsNullOrEmpty(dateFrom))
                {
                    if (DateTime.TryParse(dateFrom, out DateTime dtFrom))
                    {
                        if (dtFrom.Date < DateTime.Today.AddDays(-maxOldDays))
                        {
                            return Json(new { success = false, message = $"⚠️ للمستودعات، لا يمكن البحث عن فواتير أقدم من {maxOldDays} أيام" });
                        }
                    }
                }

                // أي يوزر 1 يجب أن يستخدم سوقه فقط (إلا إذا كان مستودع 990)
                if (currentUser.USERTYPE == 1 && !isWarehouseUser)
                {
                    marketCode = currentUser.BRANCHID;
                }

                var invoices = new List<object>();
                bool invoiceFound = false;
                bool hasOldInvoice = false;
                string oldInvoiceDate = "";
                string oldInvoiceVoucher = "";
                bool isVoucherSearch = !string.IsNullOrEmpty(voucher);

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    using (var cmd = new OracleCommand("SP_SEARCH_INVOICES", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("P_VOUCHER", OracleDbType.Varchar2).Value =
                            string.IsNullOrEmpty(voucher) ? (object)DBNull.Value : voucher;

                        bool showAllMarkets = (isAdmin || isWarehouseUser) && marketCode?.ToUpper() == "ALL";

                        cmd.Parameters.Add("P_MARKET_CODE", OracleDbType.Varchar2).Value =
                            showAllMarkets ? (object)DBNull.Value : marketCode;

                        // إذا كان البحث برقم فاتورة محدد، لا نحدد التاريخ للبروسيجر
                        // لكي نستطيع إيجاد الفاتورة حتى لو كانت بتاريخ سابق
                        if (isVoucherSearch)
                        {
                            cmd.Parameters.Add("P_DATE_FROM", OracleDbType.Varchar2).Value = DBNull.Value;
                            cmd.Parameters.Add("P_DATE_TO", OracleDbType.Varchar2).Value = DBNull.Value;
                        }
                        else
                        {
                            // إذا كان البحث بالتاريخ أو السوق، نستخدم التواريخ المحددة
                            cmd.Parameters.Add("P_DATE_FROM", OracleDbType.Varchar2).Value =
                                string.IsNullOrEmpty(dateFrom) ? (object)DBNull.Value : dateFrom;

                            cmd.Parameters.Add("P_DATE_TO", OracleDbType.Varchar2).Value =
                                string.IsNullOrEmpty(dateTo) ? (object)DBNull.Value : dateTo;
                        }

                        cmd.Parameters.Add("P_SHOW_ALL", OracleDbType.Int32).Value =
                            showAllMarkets ? 1 : 0;

                        var resultParam = new OracleParameter("P_RESULT", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        cmd.Parameters.Add(resultParam);

                        await cmd.ExecuteNonQueryAsync();

                        using (var reader = ((OracleRefCursor)resultParam.Value).GetDataReader())
                        {
                            while (await reader.ReadAsync())
                            {
                                invoiceFound = true;

                                DateTime invoiceDate = reader["HIS_ENTER_DATE"] != DBNull.Value
                                    ? Convert.ToDateTime(reader["HIS_ENTER_DATE"])
                                    : DateTime.MinValue;

                                string currentVoucher = reader["HIS_VOUCHER"]?.ToString() ?? "";

                                // 🔐 للأسواق (USERTYPE=1): فقط فواتير اليوم
                                bool isMarketUserCheck = currentUser.USERTYPE == 1 && currentUser.BRANCHID != "990";
                                DateTime cutoffDate = isMarketUserCheck ? DateTime.Today : DateTime.Today.AddDays(-maxOldDays);

                                if (isVoucherSearch && invoiceDate.Date < cutoffDate)
                                {
                                    hasOldInvoice = true;
                                    oldInvoiceDate = invoiceDate.ToString("yyyy-MM-dd");
                                    oldInvoiceVoucher = currentVoucher;
                                    continue;
                                }


                                // إضافة الفاتورة إذا كانت بتاريخ اليوم
                                invoices.Add(new
                                {
                                    voucher = currentVoucher,
                                    marketCode = reader["HIS_UNIT"]?.ToString() ?? "",
                                    marketName = reader["MARKET_NAME"]?.ToString() ?? "",
                                    companyName = reader["COMP_NAME"]?.ToString() ?? "",
                                    date = invoiceDate != DateTime.MinValue
                                        ? invoiceDate.ToString("yyyy-MM-dd HH:mm")
                                        : "",
                                    totalAmount = reader["TOTAL_AMOUNT"] != DBNull.Value
                                        ? Convert.ToDecimal(reader["TOTAL_AMOUNT"]).ToString("N2")
                                        : "0.00",
                                    itemsCount = reader["ITEMS_COUNT"] != DBNull.Value
                                        ? Convert.ToInt32(reader["ITEMS_COUNT"])
                                        : 0,
                                    invoiceType = reader["INVOICE_TYPE"]?.ToString() ?? ""
                                });
                            }
                        }
                    }
                }

                // الحالة 1: البحث بواسطة رقم فاتورة محدد
                if (isVoucherSearch)
                {
                    // الفاتورة موجودة لكن بتاريخ سابق
                    if (hasOldInvoice)
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"⚠️ رقم الفاتورة ({oldInvoiceVoucher}) التي تبحث عنها بتاريخ سابق ({oldInvoiceDate}) - لا يمكن طباعتها مجدداً",
                            isOldInvoice = true,
                            invoiceDate = oldInvoiceDate,
                            voucherNumber = oldInvoiceVoucher
                        });
                    }

                    // الفاتورة غير موجودة أصلاً
                    if (!invoiceFound)
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"❌ الفاتورة رقم ({voucher}) غير موجودة",
                            isNotFound = true
                        });
                    }

                    // الفاتورة موجودة وبتاريخ اليوم - كل شيء طبيعي
                    if (invoices.Count > 0)
                    {
                        return Json(new
                        {
                            success = true,
                            data = invoices
                        });
                    }
                }

                // الحالة 2: البحث بواسطة التواريخ أو السوق (بدون رقم فاتورة محدد)
                if (!invoiceFound)
                {
                    return Json(new { success = false, message = "لا توجد نتائج للبحث" });
                }

                if (invoices.Count == 0)
                {
                    return Json(new { success = false, message = "لا توجد فواتير بتاريخ اليوم" });
                }

                return Json(new
                {
                    success = true,
                    data = invoices
                });
            }
            catch (OracleException oex)
            {
                return Json(new { success = false, message = $"خطأ في قاعدة البيانات: {oex.Message}" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ: {ex.Message}" });
            }
        }

        [HttpPost]
        [Authorize(Roles = "AdminPrintSearch,admin")]
        public async Task<IActionResult> AdminDirectPrint(string voucher, string marketCode)
        {
            try
            {
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);

                // ✅ تحقق من السماح فقط للأنواع 1 و 3
                if (currentUser == null || (currentUser.USERTYPE != 1 && currentUser.USERTYPE != 3 && currentUser.BRANCHID != "990"))
                {
                    return Json(new { success = false, message = "غير مصرح لك بهذه العملية" });
                }

                bool isWarehouseUser = currentUser.BRANCHID == "990";

                // ✅ لو المستخدم من نوع 1، استخدم سوقه الإجباري فقط (إلا إذا كان مستودع 990)
                if (currentUser.USERTYPE == 1 && !isWarehouseUser)
                {
                    marketCode = currentUser.BRANCHID;
                }

                // ✅ تحقق من البيانات المطلوبة
                if (string.IsNullOrEmpty(voucher))
                {
                    return Json(new { success = false, message = "رقم الفاتورة مطلوب" });
                }

                // ✅ للأدمن فقط: السوق اختياري، ولكن في الـ Token لازم قيمة
                if (string.IsNullOrEmpty(marketCode))
                {
                    // إذا الإدمن لم يختار سوق، خليه يطبع جميع الأسواق
                    // أو نرسل رسالة توضيح — هنا نسمح لجميع الأسواق بإرسال قيمة مميزة:
                    marketCode = "ALL";
                }

                // 🔐 للأسواق (USERTYPE=1): التحقق من أن الفاتورة بتاريخ اليوم فقط
                bool isActualAdmin = (currentUser.USERTYPE == 3); // كلمة "أدمن" فقط لنوع 3

                if (currentUser.USERTYPE == 1 && !isWarehouseUser)
                {
                    using (var conn = new OracleConnection(GetConnectionString()))
                    {
                        await conn.OpenAsync();
                        string dateCheckQuery = @"
                            SELECT TRUNC(MIN(HIS_ENTER_DATE)) AS INV_DATE
                            FROM ARMYINV.HIST_TRAN
                            WHERE HIS_VOUCHER = :p_voucher
                              AND HIS_UNIT = :p_market";

                        using (var dateCmd = new OracleCommand(dateCheckQuery, conn))
                        {
                            dateCmd.Parameters.Add("p_voucher", OracleDbType.Varchar2).Value = voucher;
                            dateCmd.Parameters.Add("p_market", OracleDbType.Varchar2).Value = marketCode;

                            var result = await dateCmd.ExecuteScalarAsync();

                            if (result == null || result == DBNull.Value)
                            {
                                return Json(new { success = false, message = $"❌ الفاتورة رقم ({voucher}) غير موجودة" });
                            }

                            DateTime invoiceDate = Convert.ToDateTime(result);
                            if (invoiceDate.Date != DateTime.Today)
                            {
                                return Json(new
                                {
                                    success = false,
                                    message = $"⚠️ هذه فاتورة قديمة بتاريخ ({invoiceDate:yyyy-MM-dd}) - لا يمكن إعادة طباعتها. يُسمح فقط بطباعة فواتير اليوم."
                                });
                            }
                        }
                    }
                }

                // 🔑 إنشاء Token مع تمييز أنه أدمن أو لا
                string adminToken = EncryptionHelper.CreateAdminPrintToken(voucher, marketCode, isActualAdmin);

                string printUrl = $"/Supplier/PrintInvoice?token={adminToken}";

                return Json(new
                {
                    success = true,
                    printUrl = printUrl,
                    message = "تم إنشاء رابط الطباعة"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ: {ex.Message}" });
            }
        }







        [HttpGet]
        public async Task<IActionResult> PrintInvoice(string token)
        {
            try
            {
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                string userName = currentUser?.UserName ?? "SYSTEM";

                if (string.IsNullOrEmpty(token))
                {
                    return Content(@"
                <div style='text-align:center; margin-top:50px; font-family:Arial;'>
                    <h2 style='color:#dc3545;'>⚠️ رابط غير صالح</h2>
                    <p style='color:#666;'>Token مفقود</p>
                </div>
            ");
                }

                // فك تشفير والتحقق من Token
                var (isValid, voucher, marketCode, isAdmin) = EncryptionHelper.ValidatePrintToken(token);

                if (!isValid || string.IsNullOrEmpty(voucher) || string.IsNullOrEmpty(marketCode))
                {
                    return Content(@"
                <div style='text-align:center; margin-top:50px; font-family:Arial;'>
                    <h2 style='color:#dc3545;'>⚠️ رابط منتهي الصلاحية أو غير صالح</h2>
                    <p style='color:#666; font-size:16px;'>
                        هذا الرابط منتهي الصلاحية أو تم التلاعب به
                    </p>
                    <button onclick='window.close()' style='
                        background:#007bff; color:white; border:none; 
                        padding:10px 30px; font-size:16px; cursor:pointer; 
                        border-radius:5px; margin-top:20px;'>
                        إغلاق
                    </button>
                </div>
            ");
                }

                string adminBadge = isAdmin ?
                    "<div style='background:#28a745; color:white; padding:10px; text-align:center; font-weight:bold;'>" +
                    "🔑 طباعة بصلاحية الأدمن - رابط دائم" +
                    "</div>" : "";

                var invoiceData = new InvoiceViewModel();
                invoiceData.Items = new List<InvoiceItemViewModel>();
                invoiceData.PrintedBy = userName + (isAdmin ? " (أدمن)" : "");

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    // 📊 أولاً: زيادة عداد الطباعة وجلب العدد الحالي
                    int printCount = await IncrementPrintCounter(conn, voucher, marketCode, isAdmin);
                    invoiceData.PrintCount = printCount;

                    // جلب بيانات الفاتورة
                    string query = @"
                 SELECT 
     HT.HIS_VOUCHER,
     HT.HIS_UNIT,
     HT.HIS_STORE,
     HT.HIS_PHONE,
     HT.HIS_SRL,
     HT.HIS_SERIAL,
     HT.HIS_DOCID,
     HT.HIS_SUPPLIER,
     HT.HIS_STNO,
     HT.HIS_QTY,
     HT.HIS_PRICE,
     ht.HIS_COST,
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
     ) as INVOICE_TYPE
 FROM ARMYINV.HIST_TRAN HT
 LEFT JOIN COMMDIV.COMPANIES C ON to_char(HT.HIS_SUPPLIER) = to_char(C.COMP_CODE)
 LEFT JOIN COMMDIV.MARKETS M ON HT.HIS_UNIT = M.STORE_CODE
 LEFT JOIN COMMDIV.ITEMS I ON HT.HIS_STNO = I.ITEM_CODE
 WHERE HT.HIS_VOUCHER = :p_voucher";

                    if (marketCode != "ALL" || !isAdmin)
                    {
                        query += " AND HT.HIS_UNIT = :p_marketCode";
                    }

                    query += " ORDER BY HT.HIS_SRL";

                    using (var cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add("p_voucher", OracleDbType.Varchar2).Value = voucher;

                        if (marketCode != "ALL" || !isAdmin)
                        {
                            cmd.Parameters.Add("p_marketCode", OracleDbType.Varchar2).Value = marketCode;
                        }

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
                                    invoiceData.InvoiceDate = reader["HIS_ENTER_DATE"] != DBNull.Value
                                        ? Convert.ToDateTime(reader["HIS_ENTER_DATE"])
                                        : DateTime.Now;
                                    invoiceData.StoreSerial = reader["HIS_SERIAL"]?.ToString() ?? "";
                                }

                                var item = new InvoiceItemViewModel
                                {
                                    RowNumber = rowNumber,
                                    ItemCode = reader["HIS_STNO"]?.ToString() ?? "",
                                    ItemName = reader["ITEM_NAME"]?.ToString() ?? "",
                                    Quantity = reader["HIS_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["HIS_QTY"]) : 0,
                                    UnitPrice = reader["HIS_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["HIS_PRICE"]) : 0,
                                    AqabaPrice = reader["HIS_COST"] != DBNull.Value ? Convert.ToDecimal(reader["HIS_COST"]) : 0,
                                    TotalPrice = (marketCode == "507"
                  ? ((reader["HIS_COST"] != DBNull.Value ? Convert.ToDecimal(reader["HIS_COST"]) : 0) * (reader["HIS_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["HIS_QTY"]) : 0))
                  : (reader["HIS_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["HIS_PRICE"]) : 0) * (reader["HIS_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["HIS_QTY"]) : 0))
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
                        return Content("<h2 style='color:red; text-align:center; margin-top:50px;'>⚠️ لا توجد بيانات للفاتورة</h2>");
                    }

                    ViewBag.AdminBadge = adminBadge;
                    ViewBag.UserBranchId = currentUser?.BRANCHID;
                    return View("_PrintInvoiceNormal", invoiceData);
                }
            }
            catch (Exception ex)
            {
                return Content($"<h2 style='color:red; text-align:center; margin-top:50px;'>❌ خطأ: {ex.Message}</h2>");
            }
        }


        private async Task<int> IncrementPrintCounter(OracleConnection conn, string voucher, string marketCode, bool isAdmin)
        {
            try
            {
                string updateQuery = @"
            UPDATE ARMYINV.HIST_MASTER 
            SET HIS_FLAG = NVL(HIS_FLAG, 0) + 1
            WHERE HIS_VOUCHER = :p_voucher";

                if (marketCode != "ALL" || !isAdmin)
                {
                    updateQuery += " AND HIS_UNIT = :p_marketCode";
                }

                using (var updateCmd = new OracleCommand(updateQuery, conn))
                {
                    updateCmd.Parameters.Add("p_voucher", OracleDbType.Varchar2).Value = voucher;

                    if (marketCode != "ALL" || !isAdmin)
                    {
                        updateCmd.Parameters.Add("p_marketCode", OracleDbType.Varchar2).Value = marketCode;
                    }

                    await updateCmd.ExecuteNonQueryAsync();
                }

                // جلب العدد الحالي بعد الزيادة
                string selectQuery = @"
            SELECT NVL(HIS_FLAG, 0) as PRINT_COUNT
            FROM ARMYINV.HIST_MASTER 
            WHERE HIS_VOUCHER = :p_voucher";

                if (marketCode != "ALL" || !isAdmin)
                {
                    selectQuery += " AND HIS_UNIT = :p_marketCode";
                }

                using (var selectCmd = new OracleCommand(selectQuery, conn))
                {
                    selectCmd.Parameters.Add("p_voucher", OracleDbType.Varchar2).Value = voucher;

                    if (marketCode != "ALL" || !isAdmin)
                    {
                        selectCmd.Parameters.Add("p_marketCode", OracleDbType.Varchar2).Value = marketCode;
                    }

                    var result = await selectCmd.ExecuteScalarAsync();
                    return result != null ? Convert.ToInt32(result) : 1;
                }
            }
            catch (Exception ex)
            {
                // في حالة الخطأ، نرجع 0
                return 0;
            }
        }

        // 🔒 دالة مساعدة لاستخراج رقم الوصل من رقم الفاتورة
        private string ExtractReceiptNoFromVoucher(string voucher, string marketCode)
        {
            // مثال: voucher = 2521303110
            // يجب معرفة العلاقة بين voucher و RECIPT_NO
            // إذا كان voucher يحتوي على السنة + السوق + رقم متسلسل
            // نحتاج بناء RECIPT_NO بالصيغة: YY-0MMM-NNNNNN

            try
            {
                if (string.IsNullOrEmpty(voucher) || voucher.Length < 10)
                    return "";

                string year = voucher.Substring(0, 2); // 25
                string market = marketCode.PadLeft(4, '0'); // 0213
                string serial = voucher.Substring(voucher.Length - 6); // آخر 6 أرقام

                return $"{year}-{market}-{serial}";
            }
            catch
            {
                return "";
            }
        }



        [HttpGet]
        [Authorize(Roles = "store_dispensing,admin")]
        public async Task<IActionResult> InvoiceReport()
        {
            var currentUser = await _userManager.GetUserAsync(HttpContext.User);
            if (currentUser.USERTYPE == 3 || currentUser.USERTYPE == 4) // Admin or Type 4
            {
                var marketHelper = new MarketHelper(GetConnectionString(), _logger);
                ViewBag.Markets = await marketHelper.GetMarketsAsync();
                ViewBag.IsAdmin = true;
                ViewBag.IsWarehouse = false;
            }
            else if (currentUser.USERTYPE == 13) // Warehouse
            {
                 var storeHelper = new StoreHelper(GetConnectionString(), _logger);
                 ViewBag.Stores = await storeHelper.GetStoresAsync();
                 ViewBag.IsAdmin = false;
                 ViewBag.IsWarehouse = true;
            }
            else
            {
                ViewBag.IsAdmin = false;
                ViewBag.IsWarehouse = false;
            }
            return View();
        }






        [HttpPost]
        public async Task<JsonResult> DeleteReceiptItem(string itemCode, string receiptNo)
        {
            try
            {
                // ✅ اسم المستخدم الذي يقوم بحذف المادة
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);

                string connectionString = GetConnectionString();
                using (OracleConnection conn = new OracleConnection(connectionString))
                {
                    await conn.OpenAsync();

                    using (OracleCommand cmd = new OracleCommand("commdiv.SP_DELETE_RECEIPT_ITEM", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.BindByName = true; // ✅ مطابقة المعاملات بالأسماء بعد إضافة p_userName

                        // إضافة المعاملات الداخلة
                        cmd.Parameters.Add("p_itemCode", OracleDbType.Varchar2).Value = itemCode;
                        cmd.Parameters.Add("p_receiptNo", OracleDbType.Varchar2).Value = receiptNo;

                        // إضافة المعاملات الخارجة
                        OracleParameter rowsAffectedParam = new OracleParameter("p_rowsAffected", OracleDbType.Int32);
                        rowsAffectedParam.Direction = ParameterDirection.Output;
                        cmd.Parameters.Add(rowsAffectedParam);

                        OracleParameter successParam = new OracleParameter("p_success", OracleDbType.Int32);
                        successParam.Direction = ParameterDirection.Output;
                        cmd.Parameters.Add(successParam);

                        OracleParameter messageParam = new OracleParameter("p_message", OracleDbType.Varchar2, 500);
                        messageParam.Direction = ParameterDirection.Output;
                        cmd.Parameters.Add(messageParam);

                        // ✅ اسم المستخدم
                        cmd.Parameters.Add("p_userName", OracleDbType.Varchar2).Value =
                            currentUser?.UserName ?? (object)DBNull.Value;

                        // تنفيذ الـ Procedure
                        await cmd.ExecuteNonQueryAsync();

                        // قراءة النتائج
                        int success = Convert.ToInt32(successParam.Value.ToString());
                        string message = messageParam.Value.ToString();
                        int rowsAffected = Convert.ToInt32(rowsAffectedParam.Value.ToString());

                        return Json(new
                        {
                            success = success == 1,
                            message = message,
                            rowsAffected = rowsAffected
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ في الاتصال: {ex.Message}" });
            }
        }


        [HttpPost]
        [Authorize(Roles = "store_dispensing,admin")]
        public async Task<IActionResult> InvoiceReport(string voucher, DateTime? fromDate, DateTime? toDate, string marketCode, string storeNo)
        {
            List<InvoiceReportViewModel> results = new List<InvoiceReportViewModel>();
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            string branchId = currentUser.BRANCHID; 

            // ADMIN Logic: Use selected market if USERTYPE is 3
            bool isAdmin = (currentUser.USERTYPE == 3 || currentUser.USERTYPE == 4);
            bool isWarehouse = (currentUser.USERTYPE == 13);

            if (isAdmin)
            {
                // Reload markets list for the view
                var marketHelper = new MarketHelper(GetConnectionString(), _logger);
                ViewBag.Markets = await marketHelper.GetMarketsAsync();
                ViewBag.IsAdmin = true;
                ViewBag.IsWarehouse = false;
                ViewBag.SelectedMarket = marketCode;

                if (!string.IsNullOrEmpty(marketCode))
                {
                    branchId = marketCode;
                }
            }
            else if (isWarehouse)
            {
                 var storeHelper = new StoreHelper(GetConnectionString(), _logger);
                 ViewBag.Stores = await storeHelper.GetStoresAsync();
                 ViewBag.IsAdmin = false;
                 ViewBag.IsWarehouse = true;
                 ViewBag.SelectedStore = storeNo;
                 
                 // Warehouse users don't filter by Market (Unit), so pass null
                 branchId = null;
            }
            else
            {
                ViewBag.IsAdmin = false;
                 ViewBag.IsWarehouse = false;
            }

            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand("COMMDIV.SP_INVOICE_REPORT", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Parameters
                        cmd.Parameters.Add("p_marketCode", OracleDbType.Varchar2).Value = (object)branchId ?? DBNull.Value;
                        cmd.Parameters.Add("p_voucher", OracleDbType.Varchar2).Value = (object)voucher ?? DBNull.Value;
                        cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = (object)fromDate ?? DBNull.Value;
                        cmd.Parameters.Add("p_toDate", OracleDbType.Date).Value = (object)toDate ?? DBNull.Value;
                        cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                        
                        // New Parameter for Warehouse Store Selection
                        if (isWarehouse && !string.IsNullOrEmpty(storeNo))
                        {
                            cmd.Parameters.Add("p_store", OracleDbType.Varchar2).Value = storeNo;
                        }
                        else
                        {
                            cmd.Parameters.Add("p_store", OracleDbType.Varchar2).Value = DBNull.Value;
                        }

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                results.Add(new InvoiceReportViewModel
                                {
                                    // بيانات الفاتورة من البروسيجر - الترتيب الصحيح
                                    Voucher = reader.IsDBNull(0) ? null : reader.GetString(0),        // HIS_VOUCHER
                                    CompanyName = reader.IsDBNull(1) ? null : reader.GetString(1),    // COMP_NAME
                                    MarketName = reader.IsDBNull(2) ? null : reader.GetString(2),     // MARKET_NAME
                                    EnterDate = reader.IsDBNull(3) ? null : reader.GetDateTime(3),    // HIS_ENTER_DATE
                                    TotalPrice = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4),       // TOTAL_PRICE
                                    StoreSerial = reader.IsDBNull(5) ? null : reader.GetValue(5).ToString(), // HIS_SERIAL
                                    InvoiceType = reader.IsDBNull(6) ? null : reader.GetString(6),    // INVOICE_TYPE
                                    StoreNo = reader.IsDBNull(7) ? null : reader.GetString(7),        // HIS_STORE
                                    ReceiptNo = reader.IsDBNull(8) ? null : reader.GetString(8)       // RECEIPT_NO
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
            }

            // الترتيب حسب التاريخ والوقت (الأحدث أولاً)
            results = results.OrderByDescending(r => r.EnterDate).ToList();

            return View(results);
        }

        public async Task<IActionResult> GetInvoiceItems(string voucher)
        {
            List<InvoiceReportViewModel> items = new List<InvoiceReportViewModel>();
            try
            {
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                string branchId = currentUser.BRANCHID;

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    using (var cmd = new OracleCommand("commdiv.SP_GET_INVOICE_ITEMS", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // إضافة المعاملات
                        cmd.Parameters.Add("p_marketCode", OracleDbType.Varchar2).Value = branchId;
                        cmd.Parameters.Add("p_voucher", OracleDbType.Varchar2).Value = voucher;
                        cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                items.Add(new InvoiceReportViewModel
                                {
                                    ItemCode = reader["ItemCode"]?.ToString(),
                                    ItemName = reader["ItemName"]?.ToString(),
                                    Qty = reader["Qty"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Qty"]),
                                    Price = reader["Price"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Price"]),
                                    TotalPrice = reader["TotalPrice"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["TotalPrice"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content($"<div class='alert alert-danger'>خطأ: {ex.Message}</div>");
            }

            return PartialView("_InvoiceItemsPartial", items);
        }


        public async Task<IActionResult> ExportToExcel(bool withItems = false, string voucher = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            List<InvoiceReportViewModel> invoices = new List<InvoiceReportViewModel>();
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            string branchId = currentUser.BRANCHID;

            using (var conn = new OracleConnection(GetConnectionString()))
            {
                await conn.OpenAsync();

                string query = @"
SELECT 
    HT.HIS_VOUCHER,
    MAX(C.COMP_NAME) AS COMP_NAME,
    MAX(M.MARKET_NAME) AS MARKET_NAME,
    MAX(HT.HIS_ENTER_DATE) AS HIS_ENTER_DATE,
    SUM(HT.HIS_TOT_PRICE) AS TOTAL_PRICE,
    MAX(
        DECODE(HT.HIS_DOCID,
            'G1A', 'فاتورة صرف',
            'G1G', 'فاتورة صرف وهمي',
            'F1', 'مرتجع',
            'H1', 'فاتورة تدوير',
            'H2', 'تدوير أسواق',
            'H3', 'تدوير مستودعات',
            'فاتورة'
        )
    ) AS INVOICE_TYPE
FROM ARMYINV.HIST_TRAN HT
LEFT JOIN COMMDIV.COMPANIES C ON TO_CHAR(HT.HIS_SUPPLIER) = TO_CHAR(C.COMP_CODE)
LEFT JOIN COMMDIV.MARKETS M ON TO_CHAR(HT.HIS_UNIT) = TO_CHAR(M.STORE_CODE)
WHERE HT.HIS_UNIT = :p_marketCode";

                if (!string.IsNullOrEmpty(voucher))
                    query += " AND HT.HIS_VOUCHER = :p_voucher";
                else if (fromDate.HasValue && toDate.HasValue)
                    query += " AND TRUNC(HT.HIS_ENTER_DATE) BETWEEN :d1 AND :d2";

                query += " GROUP BY HT.HIS_VOUCHER ORDER BY HT.HIS_VOUCHER";

                using (var cmd = new OracleCommand(query, conn))
                {
                    cmd.Parameters.Add("p_marketCode", branchId);
                    if (!string.IsNullOrEmpty(voucher)) cmd.Parameters.Add("p_voucher", voucher);
                    if (fromDate.HasValue && toDate.HasValue)
                    {
                        cmd.Parameters.Add("d1", fromDate.Value);
                        cmd.Parameters.Add("d2", toDate.Value);
                    }

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            invoices.Add(new InvoiceReportViewModel
                            {
                                Voucher = reader["HIS_VOUCHER"]?.ToString(),
                                CompanyName = reader["COMP_NAME"]?.ToString(),
                                MarketName = reader["MARKET_NAME"]?.ToString(),
                                EnterDate = reader["HIS_ENTER_DATE"] == DBNull.Value ? null : Convert.ToDateTime(reader["HIS_ENTER_DATE"]),
                                TotalPrice = reader["TOTAL_PRICE"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["TOTAL_PRICE"]),
                                InvoiceType = reader["INVOICE_TYPE"]?.ToString()
                            });
                        }
                    }
                }

                // تحميل المواد إذا اختار المستخدم
                Dictionary<string, List<InvoiceReportViewModel>> invoiceItemsDict = new Dictionary<string, List<InvoiceReportViewModel>>();
                if (withItems)
                {
                    foreach (var inv in invoices)
                    {
                        string itemQuery = @"
SELECT HIS_STNO AS ItemCode,
       I.SHORT_NAME AS ItemName,
       HIS_QTY AS Qty,
       HIS_PRICE AS Price,
       HIS_TOT_PRICE AS TotalPrice
FROM ARMYINV.HIST_TRAN HT
LEFT JOIN COMMDIV.ITEMS I ON TO_CHAR(HT.HIS_STNO) = TO_CHAR(I.ITEM_CODE)
WHERE HT.HIS_UNIT = :p_marketCode
  AND HT.HIS_VOUCHER = :p_voucher
ORDER BY HT.HIS_SRL";

                        using (var cmd = new OracleCommand(itemQuery, conn))
                        {
                            cmd.Parameters.Add("p_marketCode", branchId);
                            cmd.Parameters.Add("p_voucher", inv.Voucher);

                            List<InvoiceReportViewModel> items = new List<InvoiceReportViewModel>();
                            using (var reader = await cmd.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    items.Add(new InvoiceReportViewModel
                                    {
                                        ItemCode = reader["ItemCode"]?.ToString(),
                                        ItemName = reader["ItemName"]?.ToString(),
                                        Qty = reader["Qty"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Qty"]),
                                        Price = reader["Price"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Price"]),
                                        TotalPrice = reader["TotalPrice"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["TotalPrice"])
                                    });
                                }
                            }
                            invoiceItemsDict.Add(inv.Voucher, items);
                        }
                    }
                }

                // إنشاء Excel
                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("تقرير الفواتير");
                    ws.Style.Font.FontName = "Tahoma"; // يدعم العربية
                    ws.RightToLeft = true;

                    int row = 1;
                    ws.Cell(row, 1).Value = "رقم الفاتورة";
                    ws.Cell(row, 2).Value = "اسم الشركة";
                    ws.Cell(row, 3).Value = "السوق";
                    ws.Cell(row, 4).Value = "تاريخ الإدخال";
                    ws.Cell(row, 5).Value = "الإجمالي";
                    ws.Cell(row, 6).Value = "نوع الفاتورة";

                    // تنسيق العنوان
                    var headerRange = ws.Range(row, 1, row, 6);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(79, 129, 189);
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    headerRange.Style.Alignment.WrapText = true;

                    row++;

                    foreach (var inv in invoices)
                    {
                        ws.Cell(row, 1).Value = inv.Voucher;
                        ws.Cell(row, 2).Value = inv.CompanyName;
                        ws.Cell(row, 3).Value = inv.MarketName;
                        ws.Cell(row, 4).Value = inv.EnterDate?.ToString("dd/MM/yyyy");
                        ws.Cell(row, 5).Value = inv.TotalPrice;
                        ws.Cell(row, 6).Value = inv.InvoiceType;
                        row++;

                        if (withItems && invoiceItemsDict.ContainsKey(inv.Voucher))
                        {
                            ws.Cell(row, 2).Value = "رقم المادة";
                            ws.Cell(row, 3).Value = "اسم المادة";
                            ws.Cell(row, 4).Value = "الكمية";
                            ws.Cell(row, 5).Value = "السعر";
                            ws.Cell(row, 6).Value = "الإجمالي";
                            row++;

                            foreach (var item in invoiceItemsDict[inv.Voucher])
                            {
                                ws.Cell(row, 2).Value = item.ItemCode;
                                ws.Cell(row, 3).Value = item.ItemName;
                                ws.Cell(row, 4).Value = item.Qty;
                                ws.Cell(row, 5).Value = item.Price;
                                ws.Cell(row, 6).Value = item.TotalPrice;
                                row++;
                            }
                        }
                    }

                    ws.Columns().AdjustToContents();

                    using (var stream = new MemoryStream())
                    {
                        wb.SaveAs(stream);
                        stream.Position = 0;

                        return File(stream.ToArray(),
                                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                                    "InvoiceReport.xlsx");
                    }
                }
            }
        }



        [HttpGet]
        public async Task<IActionResult> CheckItemStatus(string itemCode, string storeNo, string dateStr)
        {
            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand("SELECT MSS_STOP FROM ARMYINV.MASTER_STORE WHERE MSS_STNO = :code AND MSS_STORE = :store AND TRUNC(MSS_EXDATE) = TRUNC(:edate)", conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("code", itemCode));
                        cmd.Parameters.Add(new OracleParameter("store", storeNo));
                        
                        // معالجة التاريخ
                        DateTime? edate = null;
                        if (DateTime.TryParse(dateStr, out DateTime parsedDate))
                        {
                             edate = parsedDate;
                        }
                        cmd.Parameters.Add(new OracleParameter("edate", OracleDbType.Date) { Value = edate });

                        var result = await cmd.ExecuteScalarAsync();
                        string stopStatus = result?.ToString()?.Trim()?.ToUpper() ?? "";

                        return Json(new { isStopped = (stopStatus == "S"), message = stopStatus == "S" ? "هذه المادة موقوفة" : "" });
                    }
                }
            }
            catch (Exception ex)
            {
                // في حالة الخطأ، نفترض أنها ليست موقوفة حتى لا نعطل العمل، ولكن نسجل الخطأ
                Console.WriteLine("Error in CheckItemStatus: " + ex.Message);
                return Json(new { isStopped = false, message = "Error: " + ex.Message });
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
        public decimal ActualQty { get; set; }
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
        public string TrnExdate { get; set; }     // ✅ تاريخ الانتهاء المختار من الـ Popup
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
