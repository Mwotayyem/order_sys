using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Auth;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using Microsoft.AspNetCore.Identity;
using MCE_Electronic_Orders.Helpers;
using System.Text.RegularExpressions;
using System.Data;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin,follow_supply_materials")]
    public class InquiryController : Controller
    {
        private readonly ModelContext _context;
        private readonly IConfiguration _configuration;

        private readonly UserManager<AppUser> _userManager;

        public InquiryController(ModelContext context, IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _context = context;
            _configuration = configuration;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new ItemsInquiryViewModel();

            // ✅ جلب المستخدم الحالي
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            if (currentUser == null) return RedirectToAction("Login", "Account");

            string branchId = currentUser.BRANCHID;
            int userType = currentUser.USERTYPE; 

            bool isMarketUser = userType == 1;
            bool isAdmin = currentUser.IsPowerUser() || User.IsInRole("admin");

            string digits = Regex.Match(currentUser.Email, @"^\d+(?=@)").Value;
            string res = "";

            if (currentUser.Email != "admin@admin.com")
            {
                if (!string.IsNullOrEmpty(digits))
                {
                    var parse = Convert.ToInt64(digits);
                    using (var conn = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                    using (var cmd = new OracleCommand("COMMDIV.GetUserBranch", conn))
                    {
                        cmd.CommandType = System.Data.CommandType.StoredProcedure;
                        cmd.BindByName = true;

                        var ret = new OracleParameter("RETURN_VALUE", OracleDbType.Int64)
                        {
                            Direction = System.Data.ParameterDirection.ReturnValue
                        };
                        cmd.Parameters.Add(ret);
                        cmd.Parameters.Add("V_PPI_SCC_NO", OracleDbType.Int64).Value = parse;

                        await conn.OpenAsync();
                        await cmd.ExecuteNonQueryAsync();

                        res = Convert.ToString(ret.Value);
                    }

                    if (res != "990" && res != branchId)
                    {
                        return RedirectToAction("Error", "Home", new { message = "رقم السوق غير مطابق للمستخدم" });
                    }
                }
                else
                {
                    return RedirectToAction("Error", "Home", new { message = "يوجد خطأ في اسم المستخدم المدخل" });
                }
            }

            using (var conn = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
            {
                await conn.OpenAsync();

                // ========================== الشركات (الموردين) ==========================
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
                        model.Suppliers.Add(new SupplierLookupViewModel
                        {
                            SupplierId = Convert.ToInt32(reader["SYS_MINOR"]),
                            SupplierName = $"{reader["SYS_MINOR"]} - {reader["SYS_DESC"]}"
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
                            model.Markets.Add(new MCE_Electronic_Orders.Models.MarketViewModel
                            {
                                MarketCode = reader["STORE_CODE"].ToString(),
                                MarketName = $"{reader["STORE_CODE"]} - {reader["MARKET_NAME"]}"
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
                            model.Stores.Add(new MCE_Electronic_Orders.Models.StoreLookupViewModel
                            {
                                StoreCode = reader["STORE_CODE"].ToString(),
                                StoreName = reader["STORE_NAME"].ToString() // Just the name/code, since they are the same in this query
                            });
                        }
                    }
                }
                else
                {
                    // مستخدم السوق، المستودع ثابت
                    model.Stores.Add(new MCE_Electronic_Orders.Models.StoreLookupViewModel { StoreCode = "17", StoreName = "17" });
                }
            }

            ViewBag.IsMarketUser = isMarketUser;
            ViewBag.IsWarehouseUser = (branchId == "990");

            return View(model);
        }

        [HttpPost]
        public IActionResult GetItemsData(int? supplierNo, string storeNo, string marketNo)
        {
            List<ItemInquiryResultViewModel> items = new List<ItemInquiryResultViewModel>();

            if (supplierNo == null || string.IsNullOrEmpty(storeNo) || string.IsNullOrEmpty(marketNo))
            {
                return Json(new { success = false, message = "يرجى تعبئة جميع حقول البحث (الشركة، المستودع، السوق)." });
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");

                using (OracleConnection conn = new OracleConnection(connectionString))
                {
                    conn.Open();

                    using (OracleCommand cmd = new OracleCommand("COMMDIV.GET_SUPPLIER_ITEMS", conn))
                    {
                        cmd.CommandType = System.Data.CommandType.StoredProcedure;

                        cmd.Parameters.Add("p_supplier_no", OracleDbType.Int32).Value = supplierNo;
                        cmd.Parameters.Add("p_store_no", OracleDbType.Varchar2).Value = storeNo;
                        cmd.Parameters.Add("p_market_no", OracleDbType.Varchar2).Value = marketNo;
                        cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = System.Data.ParameterDirection.Output;

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var item = new ItemInquiryResultViewModel
                                {
                                    ItemCode = GetSafeString(reader["ITEM_CODE"]),
                                    ItemName = GetSafeString(reader["ITEM_NAME"]),
                                    BarcodeItemNo = GetSafeString(reader["BARCODE_ITEM_NO"]),
                                    AgreementDesc = GetSafeString(reader["AGREEMENT_DESC"]),
                                    AgreementNo = GetSafeString(reader["AGRMNT_NO"]),
                                    TrnBqty = GetSafeDecimal(reader["TRN_BQTY"]),
                                    ItemSalePrice = GetSafeDecimal(reader["ITEM_SALE_PRICE"]),
                                    TrnStore = GetSafeString(reader["TRN_STORE"]),
                                    TrnExdate = GetSafeDateTime(reader["TRN_EXDATE"])?.ToString("dd/MM/yyyy") ?? "",
                                    TrnCap = GetSafeDecimal(reader["TRN_CAP"]),
                                    TrnSupplier = GetSafeString(reader["TRN_SUPPLIER"]),
                                    MssStop = GetSafeString(reader["MSS_STOP"]),
                                    ItemAqabaPrice = GetSafeDecimal(reader["ITEM_AQABA_PRICE"]),
                                    ReqEndate = GetSafeDateTime(reader["REQ_ENDATE"]),
                                    MohDate = GetSafeString(reader["MOH_DATE"]),
                                    Jnn = GetSafeDecimal(reader["JNN"]),
                                    ReqSupplier = GetSafeString(reader["REQ_SUPPLIER"]),
                                    ItemType = GetSafeString(reader["ITEM_TYPE"])
                                };
                                items.Add(item);
                            }
                        }
                    }
                }

                return PartialView("_ItemsTable", items);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء جلب البيانات: " + ex.Message });
            }
        }

        private decimal GetSafeDecimal(object val)
        {
            if (val == null || val == DBNull.Value) return 0;
            decimal.TryParse(val.ToString(), out decimal res);
            return res;
        }

        private string GetSafeString(object val)
        {
            return val?.ToString() ?? "";
        }

        private DateTime? GetSafeDateTime(object val)
        {
            if (val == null || val == DBNull.Value) return null;
            if (DateTime.TryParse(val.ToString(), out DateTime res)) return res;
            return null;
        }
        [HttpPost]
        public async Task<IActionResult> DiagnoseItem(string itemCode, int supplierNo, string storeNo, string marketNo)
        {
            if (string.IsNullOrEmpty(itemCode) || supplierNo == 0 || string.IsNullOrEmpty(storeNo) || string.IsNullOrEmpty(marketNo))
            {
                return Json(new { success = false, message = "يرجى تعبئة جميع الحقول المطلوبة." });
            }

            var model = new ItemDiagnosticViewModel { ItemCode = itemCode };

            try
            {
                using (var conn = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await conn.OpenAsync();

                    string sql = @"
                        SELECT 
                            (SELECT COUNT(*) FROM ARMYGEN.SYSTEMF WHERE SYS_MINOR = :itemCode) AS IS_EXIST_IN_SYSTEM,
                            
                            (SELECT COUNT(*) FROM ARMYINV.REQ_FOLLOW1 rf
                             INNER JOIN ARMYINV.MASTER_REQ mr ON mr.REQ_LINKNO = rf.RF1_LINKNO
                             WHERE rf.RF1_STNO = :itemCode 
                             AND mr.REQ_SUPPLIER = :supplierNo
                             AND trunc(mr.REQ_ENDATE) >= trunc(SYSDATE)) AS IS_LINKED_TO_SUPPLIER,

                            (SELECT COUNT(*) FROM COMMDIV.AGREEMENT_ITEMS ai
                             INNER JOIN COMMDIV.AGREEMENTS ag ON ag.AGRMNT_NO = ai.AGRMNT_NO
                             WHERE ai.ITEM_CODE = :itemCode
                             AND ag.AGRMNT_COMP_CODE = :supplierNo
                             AND ag.STATUS = 1 
                             AND trunc(ag.AGRMNT_END_DATE) >= trunc(SYSDATE)) AS HAS_VALID_AGREEMENT,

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
                             AND trunc(moh.J_EXDATE) >= trunc(SYSDATE)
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
                             AND NVL(ms.MSS_CQTY, 0) >= 0) AS HAS_STOCK_IN_STORE,

                            (SELECT COUNT(*) FROM ARMYINV.MASTER_STORE ms
                             WHERE ms.MSS_STNO = :itemCode
                             AND ms.MSS_STORE = :storeNo
                             AND TRIM(UPPER(ms.MSS_STOP)) = 'S') AS IS_STOPPED_FLAG

                        FROM DUAL";

                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.BindByName = true;
                        cmd.Parameters.Add("itemCode", OracleDbType.Varchar2).Value = itemCode;
                        cmd.Parameters.Add("supplierNo", OracleDbType.Int32).Value = supplierNo;
                        cmd.Parameters.Add("storeNo", OracleDbType.Varchar2).Value = storeNo;
                        cmd.Parameters.Add("marketNo", OracleDbType.Varchar2).Value = marketNo;

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                model.IsExistInSystem = Convert.ToInt32(reader["IS_EXIST_IN_SYSTEM"]) > 0;
                                model.IsLinkedToSupplier = Convert.ToInt32(reader["IS_LINKED_TO_SUPPLIER"]) > 0;
                                model.HasValidAgreement = Convert.ToInt32(reader["HAS_VALID_AGREEMENT"]) > 0;
                                model.IsLinkedToMarket = Convert.ToInt32(reader["IS_LINKED_TO_MARKET"]) > 0;
                                model.IsValidInMoh = Convert.ToInt32(reader["IS_VALID_IN_MOH"]) > 0;
                                model.HasStockInStore = Convert.ToInt32(reader["HAS_STOCK_IN_STORE"]) > 0;
                                model.IsStopped = Convert.ToInt32(reader["IS_STOPPED_FLAG"]) > 0;
                            }
                        }
                    }
                }

                return PartialView("_DiagnosticResult", model);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء التشخيص: " + ex.Message });
            }
        }
    }
}
