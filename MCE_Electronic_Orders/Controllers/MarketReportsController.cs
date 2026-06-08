using ClosedXML.Excel;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json.Linq;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class MarketReportsController : Controller
    {
        private string _connectionString;
        private readonly string _connCommdiv;
        private readonly UserManager<AppUser> _userManager;

        public MarketReportsController(IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection1");
            _connCommdiv = configuration.GetConnectionString("DefaultConnection");
            _userManager = userManager;
        }

        private string GetMarketIpAddress(string storeCode)
        {
            var sessionIp = HttpContext.Session.GetString("SelectedMarketIp");
            if (!string.IsNullOrEmpty(sessionIp)) return sessionIp;

            try
            {
                if (string.IsNullOrEmpty(storeCode))
                    return null;

                string sql = @"
                    SELECT IP_ADDRESS 
                    FROM COMMDIV.MARKETS 
                    WHERE STORE_CODE = :storeCode 
                    AND ACTIVE_FLAG = 1
                    AND ROWNUM = 1";

                using var conn = new OracleConnection(_connCommdiv);
                conn.Open();
                using var cmd = new OracleCommand(sql, conn);
                cmd.Parameters.Add("storeCode", OracleDbType.Varchar2).Value = storeCode;

                object result = cmd.ExecuteScalar();
                return result?.ToString();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting market IP: {ex.Message}");
                return null;
            }
        }

        private string BuildDynamicConnectionString(string ipAddress)
        {
            return $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={ipAddress})(PORT=1521)))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;";
        }

        public async Task<IActionResult> ItemsBalanceInventory(string itemCode, decimal? qty1, decimal? qty2, bool isSearch = false)
        {
            var model = new ItemsBalanceInventoryViewModel();
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            string branchId = user.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);
            if (!string.IsNullOrEmpty(marketIp))
            {
                _connectionString = BuildDynamicConnectionString(marketIp);
            }

            model.ItemCode = itemCode;
            model.Qty1 = qty1;
            model.Qty2 = qty2;

            if (isSearch)
            {
                try
                {
                    string branchCode = GetBranchCode(user.BRANCHID);
                    string decodedBranchCode = DecodeBranchCode(branchCode);
                    model.ReportData = GetReportData(decodedBranchCode, itemCode, qty1, qty2);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"حدث خطأ أثناء جلب بيانات تقرير رصيد الأصناف: {ex.Message}");
                }
            }

            return View(model);
        }

        private DataTable GetReportData(string branchCode, string itemCode, decimal? qty1, decimal? qty2)
        {
            DataTable dt = new DataTable();

            try
            {
                StringBuilder sql = new StringBuilder();

                sql.Append(@"
            SELECT 
                i.ITM_CODE,
                i.ITM_NAME,
                b.BRA_DESCR,
                siu.IU_STORE,
                SUM(siu.IU_ITEMQTY) AS IU_ITEMQTY,
                MAX(ibi.IB_ITEM_PRICE) AS IB_ITEM_PRICE
            FROM ORION.IN_STORES_ITEMS_UNITS siu
            INNER JOIN ORION.IN_ITEMS i 
                ON siu.IU_ITEM = i.ITM_CODE
            INNER JOIN ORION.SYS_BRANCH b
                ON siu.IU_STORE = b.BRA_CODE
            INNER JOIN ORION.IN_BRANCH_ITEMS ibi
                ON i.ITM_CODE = ibi.IB_ITEM
            WHERE 1 = 1
        ");

                // فلترة المادة
                if (!string.IsNullOrEmpty(itemCode))
                {
                    sql.Append(" AND i.ITM_CODE = :ItemCode ");
                }

                sql.Append(@"
            GROUP BY 
                i.ITM_CODE,
                i.ITM_NAME,
                b.BRA_DESCR,
                siu.IU_STORE
        ");

                decimal q1 = qty1 ?? 0;
                decimal q2 = qty2 ?? 0;

                if (q1 > q2 && q2 != 0)
                {
                    (q1, q2) = (q2, q1);
                }

                sql.Append(" HAVING ");

                if (q1 != 0 && q2 != 0)
                    sql.Append(" SUM(siu.IU_ITEMQTY) BETWEEN :Q1 AND :Q2 ");
                else if (q1 != 0)
                    sql.Append(" SUM(siu.IU_ITEMQTY) = :Q1 ");
                else if (q2 != 0)
                    sql.Append(" SUM(siu.IU_ITEMQTY) = :Q2 ");
                else
                    sql.Append(" SUM(siu.IU_ITEMQTY) <> 0 ");

                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(sql.ToString(), conn))
                {
                    cmd.BindByName = true;

                    if (!string.IsNullOrEmpty(itemCode))
                    {
                        cmd.Parameters.Add("ItemCode", OracleDbType.Varchar2).Value = itemCode;
                    }

                    if (q1 != 0)
                        cmd.Parameters.Add("Q1", OracleDbType.Decimal).Value = q1;

                    if (q2 != 0)
                        cmd.Parameters.Add("Q2", OracleDbType.Decimal).Value = q2;

                    using (var da = new OracleDataAdapter(cmd))
                    {
                        conn.Open();
                        da.Fill(dt);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error executing report query: " + ex.Message);
                throw;
            }

            return dt;
        }
        private List<SelectListItem> GetSelectedItemsList(string connectionString, List<string> selectedCodes)
        {
            var list = new List<SelectListItem>();
            if (selectedCodes == null || selectedCodes.Count == 0) return list;

            try
            {
                string codes = string.Join("','", selectedCodes.Select(c => c.Replace("'", "")));
                string sql = $"SELECT ITEMNO, ITEMNAME FROM ORION.ITEMSDATA WHERE ITEMNO IN ('{codes}')";
                using (var conn = new OracleConnection(connectionString))
                using (var cmd = new OracleCommand(sql, conn))
                {
                    conn.Open();
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            list.Add(new SelectListItem
                            {
                                Value = dr["ITEMNO"].ToString(),
                                Text = $"{dr["ITEMNO"]} - {dr["ITEMNAME"]}",
                                Selected = true
                            });
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        [HttpGet]
        [HttpGet]
        public async Task<IActionResult> SearchItemsForPeriod(string q)
        {
            var list = new List<object>();

            if (string.IsNullOrEmpty(q))
                return Json(list);

            try
            {
                var user = await _userManager.GetUserAsync(HttpContext.User);
                string branchId = user.BRANCHID;

                string marketIp = GetMarketIpAddress(branchId);
                string branchConn = _connectionString;

                if (!string.IsNullOrEmpty(marketIp))
                    branchConn = BuildDynamicConnectionString(marketIp);

                using (var conn = new OracleConnection(branchConn))
                {
                    conn.Open();

                    // 1. Search by Item Code or Name (ALL RESULTS)
                    string sqlItems = @"
                SELECT ITEMNO, ITEMNAME 
                FROM ORION.ITEMSDATA 
                WHERE ITEMNO LIKE :q 
                   OR ITEMNAME LIKE :q";

                    using (var cmd = new OracleCommand(sqlItems, conn))
                    {
                        cmd.BindByName = true;
                        cmd.Parameters.Add("q", $"%{q}%");

                        using (var dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                list.Add(new
                                {
                                    value = dr["ITEMNO"].ToString(),
                                    text = $"{dr["ITEMNO"]} - {dr["ITEMNAME"]}",
                                    type = "item"
                                });
                            }
                        }
                    }

                    // 2. Search by Agreement Number
                    string sqlAgreements = @"
                SELECT DISTINCT I.ITM_CODE, I.ITM_NAME 
                FROM ORION.IN_ITEMS_AGGREMANT AG
                JOIN ORION.IN_ITEMS I ON AG.AGG_ITEMNO = I.ITM_CODE
                JOIN ORION.IN_BRANCH_ITEMS B ON AG.AGG_ITEMNO = B.IB_ITEM
                JOIN ORION.IN_ITEMS_UPC UP ON B.IB_ITEM = UP.IB_ITEM
                WHERE AG.AGG_AGRMNT_NO = :q
                  AND AG.AGG_ENDATE >= SYSDATE
                  AND AG.AGG_STATUS = 1";

                    using (var cmd = new OracleCommand(sqlAgreements, conn))
                    {
                        cmd.BindByName = true;
                        cmd.Parameters.Add("q", q);

                        using (var dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                string code = dr["ITM_CODE"].ToString();

                                // avoid duplicates
                                if (!list.Any(x => ((dynamic)x).value == code))
                                {
                                    list.Add(new
                                    {
                                        value = code,
                                        text = $"{code} - {dr["ITM_NAME"]} (اتفاقية)",
                                        type = "agreement"
                                    });
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in SearchItemsForPeriod: {ex.Message}");
                return BadRequest(ex.Message);
            }

            return Json(list);
        }
        private string GetBranchName(string branchId)
        {
            try
            {
                if (string.IsNullOrEmpty(branchId)) return "";
                if (!int.TryParse(branchId, out int br)) return "";

                string sql = "SELECT BRA_DESCR FROM ORION.SYS_BRANCH WHERE BRA_NUMBER = :br AND ROWNUM = 1";
                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(sql, conn))
                {
                    cmd.Parameters.Add("br", OracleDbType.Int32).Value = br;
                    conn.Open();
                    var result = cmd.ExecuteScalar();
                    return result != null ? result.ToString() : "";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting branch name: {ex.Message}");
                return "";
            }
        }
        [HttpGet]
        public async Task<IActionResult> ItemsSalesPeriod(
     DateTime? startDate,
     DateTime? endDate,
     List<string> itemCode,
     decimal? qty1,
     decimal? qty2,
     int? topN,
     string sortOrder,
     bool isSearch = false)
        {
            var model = new ItemsSalesPeriodViewModel();
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            string branchId = user.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);
            if (!string.IsNullOrEmpty(marketIp))
                _connectionString = BuildDynamicConnectionString(marketIp);

            model.BranchName = GetBranchName(branchId);

            if (!startDate.HasValue) startDate = DateTime.Today;
            if (!endDate.HasValue) endDate = DateTime.Today;

            model.StartDate = startDate.Value;
            model.EndDate = endDate.Value;
            model.ItemCode = itemCode ?? new List<string>();
            model.Qty1 = qty1;
            model.Qty2 = qty2;
            model.TopN = topN;
            model.SortOrder = sortOrder ?? "desc";

            model.ItemsList = model.ItemCode.Count > 0
                ? GetSelectedItemsList(_connectionString, model.ItemCode)
                : new List<SelectListItem>();

            if (isSearch)
            {
                try
                {
                    model.ReportData = GetItemsSalesPeriodData(
                        startDate.Value,
                        endDate.Value,
                        model.ItemCode,
                        qty1,
                        qty2,
                        topN,
                        model.SortOrder
                    );
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"حدث خطأ: {ex.Message}");
                }
            }

            return View(model);
        }

        // ✅ POST يستقبل الداتا ويعالجها مباشرةً بدون Redirect (لتفادي حد طول الـ URL عند 1000+ مادة)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("ItemsSalesPeriod")]
        public async Task<IActionResult> ItemsSalesPeriodPost(
            DateTime? startDate,
            DateTime? endDate,
            List<string> itemCode,
            decimal? qty1,
            decimal? qty2,
            int? topN,
            string sortOrder)
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            string branchId = user.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);
            if (!string.IsNullOrEmpty(marketIp))
                _connectionString = BuildDynamicConnectionString(marketIp);

            if (!startDate.HasValue) startDate = DateTime.Today;
            if (!endDate.HasValue) endDate = DateTime.Today;

            var model = new ItemsSalesPeriodViewModel();
            model.BranchName = GetBranchName(branchId);
            model.StartDate = startDate.Value;
            model.EndDate = endDate.Value;
            model.ItemCode = itemCode ?? new List<string>();
            model.Qty1 = qty1;
            model.Qty2 = qty2;
            model.TopN = topN;
            model.SortOrder = sortOrder ?? "desc";

            model.ItemsList = model.ItemCode.Count > 0
                ? GetSelectedItemsList(_connectionString, model.ItemCode)
                : new List<SelectListItem>();

            try
            {
                model.ReportData = GetItemsSalesPeriodData(
                    startDate.Value,
                    endDate.Value,
                    model.ItemCode,
                    qty1,
                    qty2,
                    topN,
                    model.SortOrder
                );
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"حدث خطأ: {ex.Message}");
            }

            return View("ItemsSalesPeriod", model);
        }

        private DataTable GetItemsSalesPeriodData(
            DateTime startDate,
            DateTime endDate,
            List<string> itemCodes,
            decimal? qty1,
            decimal? qty2,
            int? topN,
            string sortOrder)
        {
            var dt = new DataTable();

            if (itemCodes == null || itemCodes.Count == 0)
            {
                return ExecuteGetItemsSalesPeriodProcedure(startDate, endDate, null, qty1, qty2, topN, sortOrder);
            }

            // Chunk the items to avoid long database strings/limits (Oracle CLOB parameter limits or network packet limits)
            const int chunkSize = 900;
            var chunks = new List<List<string>>();
            for (int i = 0; i < itemCodes.Count; i += chunkSize)
            {
                chunks.Add(itemCodes.GetRange(i, Math.Min(chunkSize, itemCodes.Count - i)));
            }

            foreach (var chunk in chunks)
            {
                string chunkStr = string.Join(",", chunk);
                // We pass null for topN in procedure calls, and sort & topN globally in memory afterwards
                var chunkDt = ExecuteGetItemsSalesPeriodProcedure(startDate, endDate, chunkStr, qty1, qty2, null, sortOrder);
                if (dt.Columns.Count == 0)
                {
                    dt = chunkDt.Clone();
                }
                dt.Merge(chunkDt);
            }

            // Global sort in C# on merged results
            string order = !string.IsNullOrEmpty(sortOrder) ? sortOrder.ToUpper() : "DESC";
            dt.DefaultView.Sort = "ITEMQTY " + order;
            dt = dt.DefaultView.ToTable();

            // Global Top N filter on merged results
            if (topN.HasValue && topN.Value > 0 && dt.Rows.Count > topN.Value)
            {
                var topDt = dt.Clone();
                for (int i = 0; i < topN.Value; i++)
                {
                    topDt.ImportRow(dt.Rows[i]);
                }
                dt = topDt;
            }

            return dt;
        }

        private DataTable ExecuteGetItemsSalesPeriodProcedure(
            DateTime startDate,
            DateTime endDate,
            string itemCode,
            decimal? qty1,
            decimal? qty2,
            int? topN,
            string sortOrder)
        {
            var dt = new DataTable();
            try
            {
                using var conn = new OracleConnection(_connectionString);
                using var cmd = new OracleCommand("ORION.GET_ITEMS_SALES_PERIOD", conn)
                {
                    CommandType = CommandType.StoredProcedure,
                    CommandTimeout = 120,
                    BindByName = true
                };

                cmd.Parameters.Add("p_start_date", OracleDbType.Date).Value =
                    startDate.Date;

                cmd.Parameters.Add("p_end_date", OracleDbType.Date).Value =
                    endDate.Date;

                var itemParam = cmd.Parameters.Add("p_item_code", OracleDbType.Clob);
                itemParam.Value = !string.IsNullOrEmpty(itemCode)
                    ? (object)itemCode
                    : DBNull.Value;

                cmd.Parameters.Add("p_qty1", OracleDbType.Decimal).Value =
                    qty1.HasValue ? (object)qty1.Value : DBNull.Value;

                cmd.Parameters.Add("p_qty2", OracleDbType.Decimal).Value =
                    qty2.HasValue ? (object)qty2.Value : DBNull.Value;

                cmd.Parameters.Add("p_top_n", OracleDbType.Int32).Value =
                    topN.HasValue ? (object)topN.Value : DBNull.Value;

                cmd.Parameters.Add("p_sort_order", OracleDbType.Varchar2).Value =
                    !string.IsNullOrEmpty(sortOrder)
                        ? (object)sortOrder.ToUpper()
                        : (object)"DESC";

                var cursorParam = cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor);
                cursorParam.Direction = ParameterDirection.Output;

                conn.Open();
                using var da = new OracleDataAdapter(cmd);
                da.Fill(dt);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in ExecuteGetItemsSalesPeriodProcedure: {ex.Message}");
                throw;
            }
            return dt;
        }



        public async Task<IActionResult> ItemsQtyTranQuery(
            List<string> selectedStores,
            string itemCode,
            DateTime? startDate,
            DateTime? endDate,
            bool dateFilterEnabled = false,
            bool isSearch = false)
        {
            var model = new ItemsQtyTranQueryViewModel();
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            string branchId = user.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);
            if (!string.IsNullOrEmpty(marketIp))
            {
                _connectionString = BuildDynamicConnectionString(marketIp);
            }

            // Get stores list
            string branchCode = GetBranchCode(user.BRANCHID);
            model.Stores = GetStoresList(branchCode);

            // Restore selections
            model.SelectedStores = selectedStores ?? new List<string>();
            model.ItemCode = itemCode;
            model.StartDate = startDate;
            model.EndDate = endDate;
            model.DateFilterEnabled = dateFilterEnabled;

            if (isSearch)
            {
                try
                {
                    // Query all voucher types and merge results
                    DataTable mergedData = new DataTable();

                    // Define voucher types with their signs
                    var voucherTypes = new[]
                    {
                        ("016", "+"),
                        ("008", "+"),
                        ("007", "-"),
                        ("013", "-"),
                        ("012", "-"),
                        ("015", "-"),
                        ("017", "+")
                    };

                    foreach (var (type, sign) in voucherTypes)
                    {
                        var dt = GetItemsQtyTranQueryData(type, sign, selectedStores, itemCode, startDate, endDate, dateFilterEnabled);
                        if (mergedData.Columns.Count == 0)
                        {
                            mergedData = dt.Clone();
                        }
                        mergedData.Merge(dt);
                    }

                    model.ReportData = mergedData;
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"حدث خطأ أثناء جلب تفاصيل حركات الأصناف: {ex.Message}");
                }
            }

            return View(model);
        }

        private List<SelectListItem> GetStoresList(string branchCode)
        {
            var list = new List<SelectListItem>();
            try
            {
                // Get Level 3 branches (stores) under the user's branch
                string sql = $@"
                    SELECT lev3.Bra_Descr, lev3.Bra_Code 
                    FROM ORION.SYS_Branch Lev1, ORION.SYS_Branch Lev2, ORION.SYS_Branch Lev3 
                    WHERE lev1.bra_Number = {branchCode}
                    AND lev2.Bra_Parent = lev1.Bra_Code 
                    AND lev3.Bra_Parent = lev2.Bra_Code 
                    AND Lev3.Bra_Level = 3 
                    ORDER BY lev3.Bra_Code";

                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(sql, conn))
                {
                    conn.Open();
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            list.Add(new SelectListItem
                            {
                                Text = dr["Bra_Descr"].ToString(),
                                Value = dr["Bra_Code"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching stores: {ex.Message}");
            }
            return list;
        }

        private DataTable GetItemsQtyTranQueryData(
            string voucherType,
            string sign,
            List<string> selectedStores,
            string itemCode,
            DateTime? startDate,
            DateTime? endDate,
            bool dateFilterEnabled)
        {
            DataTable dt = new DataTable();
            try
            {
                StringBuilder sql = new StringBuilder();
                sql.Append($@"
                    SELECT 
                        IN_VCHDTL_TRANS.VDTT_TYPE,
                        ROUND(NVL(IN_VCHDTL_TRANS.VDTT_YEAR, 0), 4) AS VDTT_YEAR,
                        IN_VCHDTL_TRANS.VDTT_NUMBER,
                        ROUND(NVL(IN_VCHDTL_TRANS.VDTT_BRANCHNO, 0), 3) AS VDTT_BRANCHNO,
                        ROUND(NVL(IN_VCHDTL_TRANS.VDTT_Serial, 0), 3) AS VDTT_Serial,
                        {sign} ROUND(NVL(IN_VCHDTL_TRANS.VDTT_QTY, 0), 3) AS VDTT_QTY,
                        IN_VCHDTL_TRANS.VDTT_ITMCODE,
                        IN_VCHDTL_TRANS.VDTT_STORE,
                        IN_VCHDTL_TRANS.VDTT_STORE_TO,
                        IN_VCHHDR_TRANS.VCHT_INVOICE_DATE,
                        Sys_Branch.Bra_Descr AS StoreName,
                        Sys_Branch_To.Bra_Descr AS StoreNameTo
                    FROM ORION.IN_VCHHDR_TRANS, ORION.IN_VCHDTL_TRANS, ORION.IN_ITEMS, ORION.Sys_Branch, ORION.Sys_Branch Sys_Branch_To
                    WHERE 
                        IN_ITEMS.ITM_CODE = IN_VCHDTL_TRANS.VDTT_ITMCODE
                        AND IN_VCHHDR_TRANS.VCHT_TYPE = IN_VCHDTL_TRANS.VDTT_TYPE
                        AND IN_VCHHDR_TRANS.VCHT_YEAR = IN_VCHDTL_TRANS.VDTT_YEAR
                        AND IN_VCHHDR_TRANS.VCHT_SERIAL = IN_VCHDTL_TRANS.VDTT_NUMBER
                        AND IN_VCHHDR_TRANS.VCHT_BRANCHNO = IN_VCHDTL_TRANS.VDTT_BRANCHNO
                        AND IN_VCHHDR_TRANS.VCHT_STATUS = 2
                        AND IN_VCHDTL_TRANS.VDTT_TYPE = '{voucherType}'
                        AND Sys_Branch.Bra_Code = IN_VCHDTL_TRANS.VDTT_STORE
                        AND Sys_Branch_To.Bra_Code = IN_VCHDTL_TRANS.VDTT_STORE_TO
                ");

                // Store filter
                if (selectedStores != null && selectedStores.Count > 0)
                {
                    string storesList = string.Join("','", selectedStores.Select(s => s.Replace("'", "")));
                    sql.Append($" AND IN_VCHDTL_TRANS.VDTT_STORE IN ('{storesList}')");
                }

                // Item code filter
                if (!string.IsNullOrEmpty(itemCode))
                {
                    sql.Append(" AND IN_ITEMS.ITM_CODE = :ItemCode");
                }

                // Date filter
                if (dateFilterEnabled && startDate.HasValue && endDate.HasValue)
                {
                    sql.Append(" AND IN_VCHHDR_TRANS.VCHT_INVOICE_DATE BETWEEN :StartDate AND :EndDate");
                }

                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(sql.ToString(), conn))
                {
                    conn.Open();

                    if (!string.IsNullOrEmpty(itemCode))
                        cmd.Parameters.Add("ItemCode", itemCode);

                    if (dateFilterEnabled && startDate.HasValue && endDate.HasValue)
                    {
                        cmd.Parameters.Add("StartDate", startDate.Value.Date);
                        cmd.Parameters.Add("EndDate", endDate.Value.Date.AddDays(1).AddSeconds(-1));
                    }

                    using (var da = new OracleDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching ItemsQtyTranQuery for type {voucherType}: {ex.Message}");
                throw;
            }
            return dt;
        }

        public async Task<IActionResult> ItemsOffersItems (
            string offerStatus, // "Active" or "Expired"
            int? year,
            bool detailedView,
            string itemCode,
            string offerSerial,
            DateTime? startDate,
            DateTime? endDate,
            bool dateFilterEnabled = false,
            bool isSearch = false)
        {
            var model = new ItemsOffersItemsViewModel();
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            string branchId = user.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);
            if (!string.IsNullOrEmpty(marketIp))
            {
                _connectionString = BuildDynamicConnectionString(marketIp);
            }

            // Defaults
            if (!year.HasValue) year = DateTime.Now.Year;
            if (string.IsNullOrEmpty(offerStatus)) offerStatus = "Active";

            model.OfferStatus = offerStatus;
            model.Year = year.Value;
            model.DetailedView = detailedView;
            model.ItemCode = itemCode;
            model.OfferSerial = offerSerial;
            model.StartDate = startDate;
            model.EndDate = endDate;
            model.DateFilterEnabled = dateFilterEnabled;

            if (isSearch)
            {
                try
                {
                    model.ReportData = GetItemsOffersItemsData(model);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"حدث خطأ أثناء جلب تقرير أصناف العروض: {ex.Message}");
                }
            }

            return View(model);
        }

        private DataTable GetItemsOffersItemsData(ItemsOffersItemsViewModel model)
        {
            DataTable dt = new DataTable();
            try
            {
                StringBuilder sql = new StringBuilder();

                if (model.DetailedView)
                {
                    // Detailed View: IN_ITEMS_OFFERS + IN_ITEMS
                    sql.Append(@"
                        SELECT A.*, B.ITM_NAME 
                        FROM ORION.IN_ITEMS_OFFERS A 
                        INNER JOIN ORION.IN_ITEMS B ON A.OFF_ITEMNO = B.ITM_CODE 
                        WHERE 1=1 ");
                }
                else
                {
                    // Summary/Normal View: ORION.ITEMSALESOFFERS1 with Row_Number deduplication
                    sql.Append(@"
                        SELECT * FROM ( 
                            SELECT OFF_SERIAL, OFF_STDATE, OFF_ENDATE, OFF_YEAR, ITEMNO, ITEMSHORTNAME, 
                            BARCODE, ITEMQTY, ITEM_SALEPRICE, OFF_ITEMOLDPRICE, OFF_ITEMNEWPRICE, 
                            TOTAL1, VDTT_PRICE_DIFFERENCE, TOTAL2, 
                            ROW_NUMBER() OVER (PARTITION BY OFF_SERIAL, ITEMNO ORDER BY OFF_STDATE DESC) AS RN 
                            FROM ORION.ITEMSALESOFFERS1 
                            WHERE 1=1 ");
                }

                // Offer Status Filter
                if (model.OfferStatus == "Active")
                {
                    sql.Append(" AND OFF_ISACTIVE = 1 ");
                    sql.Append($" AND OFF_YEAR = '{model.Year}' ");
                }
                else if (model.OfferStatus == "Expired")
                {
                    sql.Append(" AND OFF_ENDATE <= SYSDATE ");
                    sql.Append($" AND OFF_YEAR = '{model.Year}' ");
                }

                // Item Code Filter
                if (!string.IsNullOrEmpty(model.ItemCode))
                {
                    if (model.DetailedView)
                        sql.Append(" AND A.OFF_ITEMNO LIKE :ItemCode ");
                    else
                        sql.Append(" AND ITEMNO LIKE :ItemCode ");
                }

                // Offer Serial Filter
                if (!string.IsNullOrEmpty(model.OfferSerial))
                {
                    sql.Append(" AND OFF_SERIAL LIKE :OfferSerial ");
                }

                // Date Filter
                if (model.DateFilterEnabled && model.StartDate.HasValue && model.EndDate.HasValue)
                {
                    string dateField = model.OfferStatus == "Expired" ? "OFF_ENDATE" : "OFF_STDATE";
                    sql.Append($" AND {dateField} BETWEEN :StartDate AND :EndDate");
                }

                // Close Subquery for Summary View
                if (!model.DetailedView)
                {
                    sql.Append(" ) WHERE RN = 1 "); // Filter RN=1 outside
                }

                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(sql.ToString(), conn))
                {
                    conn.Open();

                    if (!string.IsNullOrEmpty(model.ItemCode))
                        cmd.Parameters.Add("ItemCode", model.ItemCode);

                    if (!string.IsNullOrEmpty(model.OfferSerial))
                        cmd.Parameters.Add("OfferSerial", model.OfferSerial);

                    if (model.DateFilterEnabled && model.StartDate.HasValue && model.EndDate.HasValue)
                    {
                        cmd.Parameters.Add("StartDate", model.StartDate.Value.Date);
                        cmd.Parameters.Add("EndDate", model.EndDate.Value.Date.AddDays(1).AddSeconds(-1));
                    }

                    using (var da = new OracleDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching ItemsOffersItems: {ex.Message}");
                throw;
            }
            return dt;
        }

        public async Task<IActionResult> ItemsStopItems(string itemCode, bool isSearch = false)
        {
            var model = new ItemsStopItemsViewModel();
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            string branchId = user.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);
            if (!string.IsNullOrEmpty(marketIp))
            {
                _connectionString = BuildDynamicConnectionString(marketIp);
            }

            model.ItemCode = itemCode;

            if (isSearch)
            {
                try
                {
                    model.ReportData = GetItemsStopItemsData(itemCode);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"حدث خطأ أثناء جلب تقرير الأصناف الموقوفة: {ex.Message}");
                }
            }

            return View(model);
        }

        private DataTable GetItemsStopItemsData(string itemCode)
        {
            DataTable dt = new DataTable();
            try
            {
                StringBuilder sql = new StringBuilder();
                // Query based on ORION.ITEMSDATA legacy logic
                // Using ORION.ITEMSDATA assuming it exists, otherwise fallback to IN_ITEMS
                sql.Append("SELECT * FROM ORION.ITEMSDATA WHERE ITEMSTOP = 1 ");

                if (!string.IsNullOrEmpty(itemCode))
                {
                    sql.Append(" AND ITEMNO LIKE :ItemCode");
                }

                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(sql.ToString(), conn))
                {
                    conn.Open();

                    if (!string.IsNullOrEmpty(itemCode))
                        cmd.Parameters.Add("ItemCode", itemCode);

                    using (var da = new OracleDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching ItemsStopItems: {ex.Message}");
                throw;
            }
            return dt;
        }
        public async Task<IActionResult> ItemsOffers(DateTime? fromDate, DateTime? toDate,
          string offerStartDate = "", string offerEndDate = "", bool isSearch = false)
        {
            var model = new ItemsOffersViewModel();
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            string branchId = user.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);
            if (!string.IsNullOrEmpty(marketIp))
            {
                _connectionString = BuildDynamicConnectionString(marketIp);
            }

            model.FromDate = fromDate ?? DateTime.Today.AddMonths(-1);
            model.ToDate = toDate ?? DateTime.Today;
            model.OfferStartDate = offerStartDate;
            model.OfferEndDate = offerEndDate;

            if (isSearch)
            {
                // التحقق من التواريخ
                if (model.FromDate > model.ToDate)
                {
                    ModelState.AddModelError("", "تاريخ البداية يجب أن يكون أصغر من أو يساوي تاريخ النهاية.");
                    return View(model);
                }

                try
                {
                    string branchCode = GetBranchCode(user.BRANCHID);
                    // FIXED: Split by dot and Trim to handle "100.01" or "100 "
                    string cleanCode = branchCode.Split('.')[0].Trim();
                    int branchNo = 0;

                    // Mapping Display Code -> Internal ID (Explicitly map 100->4)
                    switch (cleanCode)
                    {
                        case "216": branchNo = 2; break;
                        case "202": branchNo = 3; break;
                        case "100": branchNo = 4; break;
                        case "225": branchNo = 7; break;
                        case "132": branchNo = 8; break;
                        default:
                            int.TryParse(cleanCode, out branchNo);
                            break;
                    }

                    // Temp Debug Message (Remove later)
                    // ModelState.AddModelError("", $"DEBUG: Original={branchCode}, Clean={cleanCode}, Mapped={branchNo}");

                    if (branchNo > 0)
                    {
                        model.ReportData = GetOffersReportData(branchNo, model.FromDate, model.ToDate,
                            offerStartDate, offerEndDate);
                    }
                    else
                    {
                        ModelState.AddModelError("", "رقم الفرع غير صالح.");
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "خطأ: " + ex.Message);
                }
            }

            return View(model);
        }

        private DataTable GetOffersReportData(int branchNo, DateTime fromDate, DateTime toDate,
            string offerStartDate, string offerEndDate)
        {
            DataTable dt = new DataTable();

            try
            {
                string fromDateStr = fromDate.ToString("dd/MM/yyyy");
                string toDateStr = toDate.ToString("dd/MM/yyyy");

                // بناء شرط تواريخ العرض
                string offerDateCondition = "";
                if (!string.IsNullOrEmpty(offerStartDate) && !string.IsNullOrEmpty(offerEndDate))
                {
                    offerDateCondition = $" AND OFF_STDATE = TO_DATE('{offerStartDate}', 'DD/MM/YYYY') AND OFF_ENDATE = TO_DATE('{offerEndDate}', 'DD/MM/YYYY')";
                }

                string sql = $@"
SELECT 
   B.BRANCHNO AS BRANCHNO,
    A.OFFRESID AS OFFER_NO,
    SUM(
        CASE 
            WHEN B.RECEIPTTYPE = 1 THEN NVL(A.ITEMQTY,0)          -- مبيعات
            WHEN B.RECEIPTTYPE = 2 THEN -NVL(A.ITEMQTY,0)         -- مرتجعات تطرح
            ELSE 0
        END
    ) AS NetQty,
    SUM(
        CASE 
            WHEN B.RECEIPTTYPE = 1 THEN NVL(A.ITEMQTY,0)*(C.OFF_ITEMOLDPRICE - C.OFF_ITEMNEWPRICE)
            WHEN B.RECEIPTTYPE = 2 THEN -NVL(A.ITEMQTY,0)*(C.OFF_ITEMOLDPRICE - C.OFF_ITEMNEWPRICE)
            ELSE 0
        END
    ) AS Total,
    0 AS ReturnQty,
    0 AS ReturnAmount,
    MAX(C.OFF_STDATE) AS OFFER_START_DATE,
    MAX(C.OFF_ENDATE) AS OFFER_END_DATE,
    TRUNC(MIN(B.CREATED_DATE)) AS FIRST_SALE_DATE,
    TRUNC(MAX(B.CREATED_DATE)) AS LAST_SALE_DATE
FROM 
    ORION.IN_POSRECEIPT B
    INNER JOIN ORION.IN_POSRECEIPTDTL A 
        ON (B.BRANCHNO = A.BRANCHNO 
            AND B.CURYEAR = A.CURYEAR 
            AND B.POSNO = A.POSNO 
            AND B.RECEIPTNO = A.RECEIPTNO)
    INNER JOIN (
        SELECT 
            OFF_SERIAL,
            OFF_ITEMNO,
            OFF_ITEMOLDPRICE,
            OFF_ITEMNEWPRICE,
            OFF_STDATE,
            OFF_ENDATE,
            OFF_YEAR,
            ROW_NUMBER() OVER (PARTITION BY OFF_SERIAL, OFF_ITEMNO, OFF_YEAR ORDER BY SERIAL DESC) AS RN
        FROM ORION.IN_ITEMS_OFFERS
        WHERE 1=1{offerDateCondition}
    ) C 
        ON (A.OFFRESID = C.OFF_SERIAL 
            AND A.ITEMNO = C.OFF_ITEMNO 
            AND C.OFF_YEAR = A.CURYEAR 
            AND C.RN = 1)
WHERE 
    B.POS_STATUS IN (1, 2)
    AND LENGTH(A.ITEMNO) >= 6
    AND A.ITEMPRICE = C.OFF_ITEMNEWPRICE
    AND A.BRANCHNO = :BranchNo
    AND TRUNC(A.CREATED_DATE) BETWEEN 
        TO_DATE(:FromDate, 'DD/MM/YYYY') 
        AND TO_DATE(:ToDate, 'DD/MM/YYYY')
GROUP BY 
   
    B.BRANCHNO,
    A.OFFRESID
ORDER BY 
    B.BRANCHNO,
    A.OFFRESID";

                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(sql, conn))
                {
                    cmd.CommandTimeout = 300; // Increase timeout to 5 minutes
                    cmd.BindByName = true;
                    cmd.Parameters.Add("BranchNo", OracleDbType.Int32).Value = branchNo;
                    cmd.Parameters.Add("FromDate", OracleDbType.Varchar2).Value = fromDateStr;
                    cmd.Parameters.Add("ToDate", OracleDbType.Varchar2).Value = toDateStr;

                    using (var da = new OracleDataAdapter(cmd))
                    {
                        conn.Open();
                        da.Fill(dt);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error executing offers report query: " + ex.Message);
                throw;
            }

            return dt;
        }
        [Authorize(Roles = "aqsat,admin")]
        public async Task<IActionResult> PmtPersonalInfoLog(
            string pmtNatNo,
            string userName,
            DateTime? fromDate,
            DateTime? toDate,
            string actionType,
            bool isSearch = false)
        {
            var model = new PmtPersonalInfoLogViewModel();
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            model.PmtNatNo = pmtNatNo;
            model.UserName = userName;
            model.FromDate = fromDate;
            model.ToDate = toDate;
            model.ActionType = actionType;

            string branchId = user.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);
            if (!string.IsNullOrEmpty(marketIp))
            {
                _connectionString = BuildDynamicConnectionString(marketIp);
            }

            if (isSearch)
            {
                try
                {
                    model.ReportData = GetPmtPersonalInfoLogData(pmtNatNo, userName, fromDate, toDate, actionType);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"حدث خطأ أثناء جلب سجل التغييرات: {ex.Message}");
                }
            }

            return View(model);
        }

        private DataTable GetPmtPersonalInfoLogData(string pmtNatNo, string userName, DateTime? fromDate, DateTime? toDate, string actionType = null)
        {
            DataTable dt = new DataTable();
            Dictionary<string, string> statusCodes = new Dictionary<string, string>();

            try
            {
                // 1. Fetch Status Codes (SC_TYPE = 5)
                try
                {
                    using (var conn = new OracleConnection(_connectionString))
                    using (var cmd = new OracleCommand("SELECT SC_CODE, SC_ADESC FROM ORION.PMT_SYS_CODES WHERE SC_TYPE = 5 AND SC_CODE <> 0 AND ACTIVE_FLAG = 1", conn))
                    {
                        conn.Open();
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string code = reader["SC_CODE"].ToString();
                                string desc = reader["SC_ADESC"].ToString();
                                if (!statusCodes.ContainsKey(code))
                                {
                                    statusCodes.Add(code, desc);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error fetching PMT_SYS_CODES: {ex.Message}");
                }

                // 2. Main Query with User Join
                StringBuilder sql = new StringBuilder();
                sql.Append(@"
                    SELECT 
                        L.*, 
                        U.USR_FULLNAME 
                    FROM ORION.PMT_PERSONAL_INFONEW_LOG L
                    LEFT JOIN ORION.SYS_USERS U ON L.USER_NAME = TO_CHAR(U.USR_NUMBER)
                    WHERE 1=1 ");

                if (!string.IsNullOrEmpty(pmtNatNo))
                    sql.Append(" AND L.PMT_NAT_NO = :PmtNatNo ");

                if (!string.IsNullOrEmpty(userName))
                    sql.Append(" AND (U.USR_FULLNAME LIKE :UserName OR L.USER_NAME LIKE :UserName) ");

                if (fromDate.HasValue)
                    sql.Append(" AND TRUNC(L.ACTION_DATE) >= :FromDate ");

                if (toDate.HasValue)
                    sql.Append(" AND TRUNC(L.ACTION_DATE) <= :ToDate ");

                if (!string.IsNullOrEmpty(actionType))
                    sql.Append(" AND L.ACTION_TYPE = :ActionType ");

                sql.Append(" ORDER BY L.ACTION_DATE DESC");

                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(sql.ToString(), conn))
                {
                    conn.Open();

                    if (!string.IsNullOrEmpty(pmtNatNo))
                        cmd.Parameters.Add("PmtNatNo", pmtNatNo);

                    if (!string.IsNullOrEmpty(userName))
                        cmd.Parameters.Add("UserName", $"%{userName}%");

                    if (fromDate.HasValue)
                        cmd.Parameters.Add("FromDate", fromDate.Value.Date);

                    if (toDate.HasValue)
                        cmd.Parameters.Add("ToDate", toDate.Value.Date);

                    if (!string.IsNullOrEmpty(actionType))
                        cmd.Parameters.Add("ActionType", actionType);

                    using (var da = new OracleDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }

                // Parse JSON and Map Status Codes
                dt.Columns.Add("OLD_MIL_NO", typeof(string));
                dt.Columns.Add("OLD_NAME", typeof(string));
                dt.Columns.Add("NEW_MIL_NO", typeof(string));
                dt.Columns.Add("NEW_NAME", typeof(string));

                // Make specific columns editable if needed, but DataRow is editable by default

                foreach (DataRow row in dt.Rows)
                {
                    // Map Status Codes
                    string oldVal = row["OLD_VALUE"]?.ToString();
                    string newVal = row["NEW_VALUE"]?.ToString();

                    if (!string.IsNullOrEmpty(oldVal) && statusCodes.ContainsKey(oldVal))
                    {
                        row["OLD_VALUE"] = statusCodes[oldVal];
                    }

                    if (!string.IsNullOrEmpty(newVal) && statusCodes.ContainsKey(newVal))
                    {
                        row["NEW_VALUE"] = statusCodes[newVal];
                    }

                    // JSON Parsing
                    try
                    {
                        string oldData = row["OLD_DATA"] == DBNull.Value ? "{}" : row["OLD_DATA"].ToString();
                        if (!string.IsNullOrWhiteSpace(oldData))
                        {
                            var oldObj = JObject.Parse(oldData);
                            row["OLD_MIL_NO"] = oldObj["PMT_MIL_NO"]?.ToString();
                            row["OLD_NAME"] = oldObj["PMT_NAME"]?.ToString();
                        }
                    }
                    catch { /* Ignore parsing errors */ }

                    try
                    {
                        string newData = row["NEW_DATA"] == DBNull.Value ? "{}" : row["NEW_DATA"].ToString();
                        if (!string.IsNullOrWhiteSpace(newData))
                        {
                            var newObj = JObject.Parse(newData);
                            row["NEW_MIL_NO"] = newObj["PMT_MIL_NO"]?.ToString();
                            row["NEW_NAME"] = newObj["PMT_NAME"]?.ToString();
                        }
                    }
                    catch { /* Ignore parsing errors */ }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching PMT Log: {ex.Message}");
                throw;
            }
            return dt;
        }
        [Authorize(Roles = "view_voucher_receipts,admin,INSPECT")]
        public async Task<IActionResult> ShowPriceItem(string itemCode, bool isSearch = false)
        {
            var model = new ShowPriceItemViewModel();
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            model.ItemCode = itemCode;

            // Connect dynamic
            string branchId = user.BRANCHID;
            string marketIp = GetMarketIpAddress(branchId);
            if (!string.IsNullOrEmpty(marketIp))
            {
                _connectionString = BuildDynamicConnectionString(marketIp);
            }

            if (isSearch && !string.IsNullOrEmpty(itemCode))
            {
                try
                {
                    model = GetShowPriceItemData(itemCode, model, _connectionString);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"حدث خطأ أثناء جلب بيانات الصنف: {ex.Message}");
                }
            }

            return View(model);
        }

        private ShowPriceItemViewModel GetShowPriceItemData(string itemCode, ShowPriceItemViewModel model, string connectionString)
        {
            try
            {
                using (var conn = new OracleConnection(connectionString))
                {
                    conn.Open();

                    // 1. Get Item Data
                    string sqlItem = "SELECT * FROM ORION.ITEMSDATA Where ITEMCODE = :p1 or ITEMNO = :p2";
                    using (var cmd = new OracleCommand(sqlItem, conn))
                    {
                        cmd.Parameters.Add("p1", itemCode);
                        cmd.Parameters.Add("p2", itemCode);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                model.ItemName = reader["ITEMNAME"].ToString();
                                model.ItemNo = reader["ITEMNO"].ToString();
                                model.Price = reader["ITEMPRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMPRICE"]) : 0;
                                string stopVal = reader["ITEMSTOP"].ToString();
                                model.IsStopped = (stopVal == "1");
                                model.Found = true;
                            }
                            else
                            {
                                model.Found = false;
                                model.Message = "مادة غير موجودة";
                                return model;
                            }
                        }
                    }

                    // 2. Get Offer Data
                    // Note: VB uses DateTime.Now.Year.
                    string sqlOffer = @"
                        SELECT OFF_SERIAL, OFF_ITEMNEWPRICE, OFF_STDATE, OFF_ENDATE 
                        FROM ORION.IN_ITEMS_OFFERS 
                        Where (OFF_ITEMBARCODE = :p1 or OFF_ITEMNO = :p2) 
                        And OFF_ISACTIVE = 1 
                        And OFF_YEAR = :pYear
                        And SYSDATE Between OFF_STDATE AND OFF_ENDATE";

                    using (var cmd = new OracleCommand(sqlOffer, conn))
                    {
                        cmd.Parameters.Add("p1", itemCode);
                        cmd.Parameters.Add("p2", itemCode);
                        cmd.Parameters.Add("pYear", DateTime.Now.Year);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                model.OfferPrice = reader["OFF_ITEMNEWPRICE"] != DBNull.Value ? Convert.ToDecimal(reader["OFF_ITEMNEWPRICE"]) : 0;
                                model.OfferNo = reader["OFF_SERIAL"].ToString();
                                model.OfferStartDate = Convert.ToDateTime(reader["OFF_STDATE"]);
                                model.OfferEndDate = Convert.ToDateTime(reader["OFF_ENDATE"]);
                                model.HasOffer = true;
                            }
                        }
                    }

                    // 3. Get Agreement Data
                    // Logic: First check current valid agreement
                    string sqlAgg = @"
                        SELECT DISTINCT * FROM ORION.IN_ITEMS_AGGREMANT 
                        Where AGG_ITEMNO = :p1 
                        And SYSDATE BETWEEN AGG_STDATE AND AGG_ENDATE";

                    DataTable dtAgg = new DataTable();
                    using (var cmd = new OracleCommand(sqlAgg, conn))
                    {
                        cmd.Parameters.Add("p1", model.ItemNo); // Use ItemNo from step 1
                        using (var da = new OracleDataAdapter(cmd)) da.Fill(dtAgg);
                    }

                    // If not found, check Grace Period logic
                    if (dtAgg.Rows.Count == 0)
                    {
                        string sqlAggGrace = @"
                            SELECT DISTINCT * FROM ORION.IN_ITEMS_AGGREMANT 
                            Where AGG_ITEMNO = :p1 
                            And SYSDATE BETWEEN AGG_ENDATE AND ADD_MONTHS(AGG_ENDATE, 6)";
                        using (var cmd = new OracleCommand(sqlAggGrace, conn))
                        {
                            cmd.Parameters.Add("p1", model.ItemNo);
                            using (var da = new OracleDataAdapter(cmd)) da.Fill(dtAgg);
                        }
                    }

                    if (dtAgg.Rows.Count > 0)
                    {
                        DataRow row = dtAgg.Rows[0];
                        model.AgreementNo = row["AGG_AGRMNT_NO"].ToString();
                        model.AgreementStartDate = Convert.ToDateTime(row["AGG_STDATE"]);
                        model.AgreementEndDate = Convert.ToDateTime(row["AGG_ENDATE"]);

                        // Get Grace Period Settings
                        // VB: Select AGGREMANTGRACEPERIOD From SYS_SETTINGS
                        int settingsGrace = 0;
                        using (var cmd = new OracleCommand("Select AGGREMANTGRACEPERIOD From ORION.SYS_SETTINGS", conn))
                        {
                            object res = cmd.ExecuteScalar();
                            if (res != null) int.TryParse(res.ToString(), out settingsGrace);
                        }

                        DateTime endPeriod1 = model.AgreementEndDate.Value.AddMonths(settingsGrace);
                        int rowGrace = 0;
                        int.TryParse(row["AGG_GRACEPERIOD"].ToString(), out rowGrace);
                        DateTime endPeriod2 = model.AgreementEndDate.Value.AddMonths(rowGrace);

                        if (DateTime.Now <= endPeriod1)
                        {
                            model.AgreementForDate = endPeriod1;
                            model.AgreementStatus = "الاتفاقية عاملة";
                            model.IsAgreementActive = true;

                            // Get Company Name via DB Link
                            string compCode = row["AGG_COMP_CODE"].ToString();
                            string sqlComp = $"Select COMMDIV.GetCompDesc@Commdiv('{compCode}') From Dual";
                            using (var cmdComp = new OracleCommand(sqlComp, conn))
                            {
                                model.CompanyName = cmdComp.ExecuteScalar()?.ToString();
                            }
                        }
                        else if (DateTime.Now <= endPeriod2)
                        {
                            model.AgreementForDate = endPeriod2;
                            model.AgreementStatus = "الاتفاقية عاملة";
                            model.IsAgreementActive = true;
                            // Assuming Company Name logic applies here too? VB differs slightly but logical to fetch it.
                        }
                        else
                        {
                            model.AgreementStatus = "الاتفاقية غير عاملة";
                            model.IsAgreementActive = false;
                        }

                        model.HasAgreement = true;
                    }
                    else
                    {
                        // Fallback: Get LAST agreement info even if not active
                        string sqlLastAgg = @"
                            SELECT DISTINCT * FROM ORION.IN_ITEMS_AGGREMANT 
                            Where AGG_ITEMNO = :p1 
                            AND AGG_AGRMNT_NO = (SELECT MAX(AGG_AGRMNT_NO) FROM ORION.IN_ITEMS_AGGREMANT WHERE AGG_ITEMNO = :p2)";

                        using (var cmd = new OracleCommand(sqlLastAgg, conn))
                        {
                            cmd.Parameters.Add("p1", model.ItemNo);
                            cmd.Parameters.Add("p2", model.ItemNo);
                            using (var da = new OracleDataAdapter(cmd)) da.Fill(dtAgg);
                        }

                        if (dtAgg.Rows.Count > 0)
                        {
                            DataRow row = dtAgg.Rows[0];
                            model.AgreementNo = row["AGG_AGRMNT_NO"].ToString();
                            model.AgreementStartDate = Convert.ToDateTime(row["AGG_STDATE"]);
                            model.AgreementEndDate = Convert.ToDateTime(row["AGG_ENDATE"]);

                            // Determine EndDate (VB logic: adds 6 months hardcoded in else block?)
                            model.AgreementForDate = model.AgreementEndDate.Value.AddMonths(6);
                            model.AgreementStatus = "الاتفاقية غير عاملة";
                            model.IsAgreementActive = false;

                            // Get Company Name
                            string compCode = row["AGG_COMP_CODE"].ToString();
                            string sqlComp = $"Select COMMDIV.GetCompDesc@Commdiv('{compCode}') From Dual";
                            using (var cmdComp = new OracleCommand(sqlComp, conn))
                            {
                                model.CompanyName = cmdComp.ExecuteScalar()?.ToString();
                            }

                            model.HasAgreement = true;
                        }
                    }

                }
            }
            catch (Exception ex)
            {
                throw;
            }
            return model;
        }

        private string DecodeBranchCode(string branchCode)
        {
            // DECODE logic: 216->2, 202->3, 100->4, 225->7, 132->8
            return branchCode switch
            {
                "216" => "2",
                "202" => "3",
                "100" => "4",
                "225" => "7",
                "132" => "8",
                _ => branchCode
            };
        }

        private string GetBranchCode(string branchId)
        {
            try
            {
                // Select Bra_Code From Sys_BRANCH Where GetBranchNo(Bra_Code)=BranchNumber AND Bra_Main<>0
                string sql = $"SELECT Bra_Code FROM ORION.SYS_BRANCH WHERE ORION.GetBranchNo(Bra_Code) = {branchId} AND Bra_Main <> 0";
                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(sql, conn))
                {
                    conn.Open();
                    var result = cmd.ExecuteScalar();
                    return result != null ? result.ToString() : branchId;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting branch code: {ex.Message}");
                return branchId;
            }


        }

        // ===== تقرير جرد الأصناف (تفصيلي / ملخص) =====
        [HttpPost]
        public async Task<IActionResult> ExportInventoryToExcel(
             DateTime? startDate,
             DateTime? endDate,
             bool dateFilterEnabled,
             string itemCode,
             List<string> selectedSections,
             string reportType,
             string selectedMarket = "")
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            if (!string.IsNullOrEmpty(selectedMarket))
            {
                string ipAddress = GetIpAddressForMarket(selectedMarket);
                if (!string.IsNullOrEmpty(ipAddress))
                    _connectionString = BuildConnectionStringFromIp(ipAddress);
            }
            else
            {
                string branchId = user.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);
                if (!string.IsNullOrEmpty(marketIp))
                    _connectionString = BuildDynamicConnectionString(marketIp);
            }

            string branchCode = GetBranchCode(user.BRANCHID);
            string marketCode = DecodeBranchCode(branchCode);

            if (!string.IsNullOrEmpty(selectedMarket))
                marketCode = selectedMarket;

            DataTable dt = GetItemsInventorySumData(marketCode, startDate, endDate, dateFilterEnabled, itemCode, selectedSections, reportType);

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add("جرد الأصناف");
                ws.RightToLeft = true;

                // ─── العناوين ─────────────────────────────────────
                int colCount = (reportType == "Details") ? 14 : 12;
                ws.Cell(1, 1).Value = "تقرير جرد الأصناف - " + (reportType == "Details" ? "تفصيلي" : "ملخص");
                var titleRange = ws.Range(1, 1, 1, colCount);
                titleRange.Merge();
                titleRange.Style.Font.SetBold().Font.SetFontSize(14).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                titleRange.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#1a3a5c")).Font.SetFontColor(XLColor.White);

                ws.Cell(2, 1).Value = $"الفترة: {startDate:dd/MM/yyyy} - {endDate:dd/MM/yyyy}";
                var periodRange = ws.Range(2, 1, 2, colCount);
                periodRange.Merge();
                periodRange.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center).Fill.SetBackgroundColor(XLColor.FromHtml("#e3f2fd"));

                // ─── الرؤوس ─────────────────────────────────────
                string[] headers = (reportType == "Details")
                    ? new[] { "#", "رقم الجرد", "تاريخ الفتح", "رقم الصنف", "اسم الصنف", "الباركود", "القسم", "الكمية", "السعر", "الإجمالي", "المستخدم", "الحالة", "تاريخ الإغلاق", "رقم الإغلاق" }
                    : new[] { "#", "رقم الجرد", "تاريخ الفتح", "رقم الصنف", "اسم الصنف", "الباركود", "القسم", "الكمية", "السعر", "الإجمالي", "المستخدم", "الحالة" };

                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = ws.Cell(3, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#2196f3")).Font.SetFontColor(XLColor.White);
                    cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center).Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                }

                // ─── البيانات ────────────────────────────────────
                int rowIdx = 4;
                int rowNum = 1;
                foreach (DataRow row in dt.Rows)
                {
                    ws.Cell(rowIdx, 1).Value = rowNum++;
                    ws.Cell(rowIdx, 2).Value = row["INVENTORYID"]?.ToString();
                    ws.Cell(rowIdx, 3).Value = row["OPEN_INV"] != DBNull.Value ? Convert.ToDateTime(row["OPEN_INV"]).ToString("dd/MM/yyyy") : "";
                    ws.Cell(rowIdx, 4).Value = row["ITM_CODE"]?.ToString();
                    ws.Cell(rowIdx, 5).Value = row["ITM_NAME"]?.ToString();
                    ws.Cell(rowIdx, 6).Value = row["BARCODE"]?.ToString();
                    ws.Cell(rowIdx, 7).Value = row["SECTION"]?.ToString();
                    ws.Cell(rowIdx, 8).Value = row["QTY"] != DBNull.Value ? Convert.ToDouble(row["QTY"]) : 0;
                    ws.Cell(rowIdx, 9).Value = row["PRICE"] != DBNull.Value ? Convert.ToDouble(row["PRICE"]) : 0;
                    ws.Cell(rowIdx, 10).Value = row["TOTAL"] != DBNull.Value ? Convert.ToDouble(row["TOTAL"]) : 0;
                    ws.Cell(rowIdx, 11).Value = row["USERNO"]?.ToString();

                    string status = row["INV_STATUS"]?.ToString();
                    ws.Cell(rowIdx, 12).Value = (status == "1" ? "مفتوح" : status == "2" ? "مغلق" : status);

                    if (reportType == "Details")
                    {
                        ws.Cell(rowIdx, 13).Value = row["CLOSE_INV"] != DBNull.Value ? Convert.ToDateTime(row["CLOSE_INV"]).ToString("dd/MM/yyyy") : "";
                        ws.Cell(rowIdx, 14).Value = row["INV_NO"]?.ToString();
                    }

                    ws.Range(rowIdx, 1, rowIdx, headers.Length).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                    rowIdx++;
                }

                // ✅ تحديد عرض الأعمدة يدوياً بدلاً من AdjustToContents()
                // (AdjustToContents تعتمد على System.Drawing غير مدعوم على Linux)
                double[] colWidths = (reportType == "Details")
                    ? new double[] { 6, 14, 16, 14, 35, 18, 18, 12, 12, 14, 14, 12, 16, 14 }
                    : new double[] { 6, 14, 16, 14, 35, 18, 18, 12, 12, 14, 14, 12 };

                for (int c = 0; c < colWidths.Length; c++)
                    ws.Column(c + 1).Width = colWidths[c];

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"InventorySum_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
                }
            }
        }

        // ===== تقرير جرد الأصناف (تفصيلي / ملخص) =====
        public async Task<IActionResult> ItemsInventorySum(
        DateTime? startDate,
        DateTime? endDate,
        bool dateFilterEnabled = false,
        string itemCode = "",
        List<string> selectedSections = null,
        string reportType = "Summary",
        bool isSearch = false,
        string selectedMarket = "")   // ← أضف هذا
        {
            var model = new ItemsInventorySumViewModel();
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null) return RedirectToAction("Login", "Account");

            // ← تعديل: إذا اختار المستخدم سوق من القائمة، استخدم IP تبعه
            if (!string.IsNullOrEmpty(selectedMarket))
            {
                string ipAddress = GetIpAddressForMarket(selectedMarket);
                if (!string.IsNullOrEmpty(ipAddress))
                    _connectionString = BuildConnectionStringFromIp(ipAddress);
            }
            else
            {
                // الطريقة القديمة عبر branchId للمستخدم الحالي
                string branchId = user.BRANCHID;
                string marketIp = GetMarketIpAddress(branchId);
                if (!string.IsNullOrEmpty(marketIp))
                    _connectionString = BuildDynamicConnectionString(marketIp);
            }

            model.StartDate = startDate ?? DateTime.Today;
            model.EndDate = endDate ?? DateTime.Today;
            model.DateFilterEnabled = dateFilterEnabled;
            model.ItemCode = itemCode;
            model.SelectedSections = selectedSections ?? new List<string>();
            model.ReportType = reportType;
            model.SectionsList = GetInventorySections();
            model.SelectedMarket = selectedMarket; // ← أضفها للـ ViewModel

            string branchCode = GetBranchCode(user.BRANCHID);
            string marketCode = DecodeBranchCode(branchCode);

            // إذا اختار سوق من القائمة، استخدم marketId مباشرة
            if (!string.IsNullOrEmpty(selectedMarket))
                marketCode = selectedMarket;

            if (isSearch)
            {
                try
                {
                    model.ReportData = GetItemsInventorySumData(
                        marketCode, startDate, endDate,
                        dateFilterEnabled, itemCode, selectedSections, reportType);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"حدث خطأ أثناء جلب تقرير الجرد: {ex.Message}");
                }
            }

            return View(model);
        }

        private List<SelectListItem> GetInventorySections()
        {
            var list = new List<SelectListItem>();
            try
            {
                string sql = "SELECT SECTIONID, SECTIONNAME FROM SECTIONS ORDER BY SECTIONNAME";
                using (var conn = new OracleConnection(_connCommdiv))
                using (var cmd = new OracleCommand(sql, conn))
                {
                    conn.Open();
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            list.Add(new SelectListItem
                            {
                                Value = dr["SECTIONID"].ToString(),
                                Text = dr["SECTIONNAME"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching sections: {ex.Message}");
            }
            return list;
        }

        private DataTable GetItemsInventorySumData(
               string marketCode,
               DateTime? startDate,
               DateTime? endDate,
               bool dateFilterEnabled,
               string itemCode,
               List<string> selectedSections,
               string reportType)
        {
            DataTable dt = new DataTable();
            try
            {
                StringBuilder sql = new StringBuilder();

                if (reportType == "Details")
                {
                    sql.Append(@"SELECT INVENTORYID, ITM_CODE, ITM_NAME, QTY, PRICE, TOTAL, 
                        CLOSE_INV, INV_NO, INV_STATUS, MANAGER_NAME, BARCODE, 
                        SECTION, SECTION_ID, MARKET, USERNO, ROWID, OPEN_INV 
                 FROM INVENTORY_NEW 
                 WHERE MARKET = :MarketCode");
                }
                else
                {
                    sql.Append(@"SELECT INVENTORYID, OPEN_INV, ITM_CODE, ITM_NAME, 
                        SUM(QTY) QTY, USERNO, PRICE, SUM(TOTAL) TOTAL, 
                        CLOSE_INV, INV_NO, INV_STATUS, MANAGER_NAME, 
                        BARCODE, SECTION, SECTION_ID 
                 FROM INVENTORY_NEW 
                 WHERE MARKET = :MarketCode");
                }

                // فلتر التاريخ
                if (dateFilterEnabled && startDate.HasValue && endDate.HasValue)
                {
                    sql.Append($@" AND OPEN_INV BETWEEN 
                        TO_DATE('{startDate.Value:dd/MM/yyyy} 00:00:00','dd/mm/yyyy HH24:mi:ss') 
                        AND 
                        TO_DATE('{endDate.Value:dd/MM/yyyy} 23:59:59','dd/mm/yyyy HH24:mi:ss')");
                }

                // فلتر رقم الصنف
                if (!string.IsNullOrWhiteSpace(itemCode))
                {
                    sql.Append(" AND ITM_CODE = :ItemCode");
                }

                // فلتر الأقسام
                if (selectedSections != null && selectedSections.Count > 0)
                {
                    string sIds = string.Join("','", selectedSections.Select(s => s.Replace("'", "")));
                    sql.Append($" AND SECTION_ID IN ('{sIds}')");
                }

                // GROUP BY للملخص
                if (reportType == "Summary")
                {
                    sql.Append(@" GROUP BY ITM_CODE, INVENTORYID, OPEN_INV, ITM_NAME, PRICE, 
                          USERNO, CLOSE_INV, INV_NO, INV_STATUS, MANAGER_NAME, 
                          BARCODE, SECTION, SECTION_ID 
                 ORDER BY USERNO");
                }

                using (var conn = new OracleConnection(_connectionString))
                using (var cmd = new OracleCommand(sql.ToString(), conn))
                {
                    cmd.BindByName = true;
                    cmd.Parameters.Add("MarketCode", OracleDbType.Varchar2).Value = marketCode;

                    if (!string.IsNullOrWhiteSpace(itemCode))
                        cmd.Parameters.Add("ItemCode", OracleDbType.Varchar2).Value = itemCode;

                    conn.Open();
                    using (var da = new OracleDataAdapter(cmd))
                        da.Fill(dt);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetItemsInventorySumData: {ex.Message}");
                throw;
            }

            return dt;
        }
        // دالة جلب الأسواق - نفس طريقة ConnToMarket

        [HttpGet]
        public JsonResult GetMarketsJson()
        {
            var markets = new List<object>();

            var marketIdMap = new Dictionary<string, string>
    {
        { "2", "216" },
        { "3", "202" },
        { "4", "100" },
        { "7", "225" },
        { "8", "132" }
    };

            try
            {
                string connString = _connCommdiv;

                using (var conn = new OracleConnection(connString))
                {
                    string[] possibleQueries =
                    {
                "SELECT MARKET_ID AS BRANCHNO, MARKET_NAME AS MARKETNAME, IP_ADDRESS FROM MARKETS WHERE ACTIVE_FLAG = 1 ORDER BY MARKET_NAME",
                "SELECT MARKET_ID AS BRANCHNO, MARKET_NAME AS MARKETNAME, IP_ADDRESS FROM ORION.MARKETS WHERE ACTIVE_FLAG = 1 ORDER BY MARKET_NAME",
                "SELECT MARKET_ID AS BRANCHNO, MARKETNAME, IP_ADDRESS FROM MARKETS WHERE ACTIVE_FLAG = 1 ORDER BY MARKETNAME",
                "SELECT MARKET_ID AS BRANCHNO, MARKETDESC AS MARKETNAME, IP_ADDRESS FROM MARKETS ORDER BY MARKETDESC"
            };

                    conn.Open();

                    foreach (string query in possibleQueries)
                    {
                        try
                        {
                            using (var cmd = new OracleCommand(query, conn))
                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    string originalId = reader["BRANCHNO"].ToString();

                                    string mappedId = marketIdMap.ContainsKey(originalId)
                                        ? marketIdMap[originalId]
                                        : originalId;

                                    markets.Add(new
                                    {
                                        Value = mappedId,
                                        Text = reader["MARKETNAME"].ToString(),
                                        IpAddress = reader["IP_ADDRESS"].ToString()
                                    });
                                }

                                break;
                            }
                        }
                        catch (OracleException)
                        {
                            continue;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }

            return Json(markets);
        }

        // دالة جلب IP_ADDRESS للسوق المحدد
        private string GetIpAddressForMarket(string marketId)
        {
            var reverseMarketIdMap = new Dictionary<string, string>
    {
        { "216", "2" },
        { "202", "3" },
        { "100", "4" },
        { "225", "7" },
        { "132", "8" }
    };

            string searchId = reverseMarketIdMap.ContainsKey(marketId)
                ? reverseMarketIdMap[marketId]
                : marketId;

            try
            {
                string connString = _connCommdiv;

                using (var conn = new OracleConnection(connString))
                {
                    string[] possibleQueries =
                    {
                "SELECT IP_ADDRESS FROM MARKETS WHERE MARKET_ID = :marketId AND ACTIVE_FLAG = 1",
                "SELECT IP_ADDRESS FROM ORION.MARKETS WHERE MARKET_ID = :marketId AND ACTIVE_FLAG = 1"
            };

                    conn.Open();

                    foreach (string query in possibleQueries)
                    {
                        try
                        {
                            using (var cmd = new OracleCommand(query, conn))
                            {
                                cmd.Parameters.Add(new OracleParameter("marketId", searchId));

                                var result = cmd.ExecuteScalar();

                                if (result != null)
                                    return result.ToString();
                            }
                        }
                        catch (OracleException)
                        {
                            continue;
                        }
                    }
                }
            }
            catch
            {
                return null;
            }

            return null;
        }

        // دالة بناء Connection String من IP
        private string BuildConnectionStringFromIp(string ipAddress)
        {
            return $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={ipAddress})(PORT=1521)))" +
                   $"(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=orcl)));" +
                   $"Persist Security Info=True;User Id=orion;Password=orion;";
        }
    }

    public class ItemsBalanceInventoryViewModel
    {
        public string ItemCode { get; set; }
        public decimal? Qty1 { get; set; }
        public decimal? Qty2 { get; set; }
        public DataTable ReportData { get; set; }
    }

    public class ItemsSalesPeriodViewModel
    {
        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime EndDate { get; set; } = DateTime.Today;
        public List<string> ItemCode { get; set; } = new();
        public decimal? Qty1 { get; set; }
        public decimal? Qty2 { get; set; }
        public int? TopN { get; set; }
        public string SortOrder { get; set; } = "desc";
        public List<SelectListItem> ItemsList { get; set; } = new();
        public DataTable ReportData { get; set; }
        public string BranchName { get; set; }
    }

    public class ItemsQtyTranQueryViewModel
    {
        public List<SelectListItem> Stores { get; set; } = new List<SelectListItem>();
        public List<string> SelectedStores { get; set; } = new List<string>();
        public string ItemCode { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool DateFilterEnabled { get; set; }
        public DataTable ReportData { get; set; }
    }

    public class ItemsStopItemsViewModel
    {
        public string ItemCode { get; set; }
        public DataTable ReportData { get; set; }
    }
    public class ItemsOffersViewModel
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string OfferStartDate { get; set; }
        public string OfferEndDate { get; set; }
        public DataTable ReportData { get; set; }
    }
    public class ItemsOffersItemsViewModel
    {
        public string OfferStatus { get; set; } // "Active", "Expired"
        public int Year { get; set; }
        public bool DetailedView { get; set; }
        public string ItemCode { get; set; }
        public string OfferSerial { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool DateFilterEnabled { get; set; }
        public DataTable ReportData { get; set; }
    }
    public class PmtPersonalInfoLogViewModel
    {
        public string PmtNatNo { get; set; }
        public string UserName { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string ActionType { get; set; }
        public DataTable ReportData { get; set; }
    }

    public class ShowPriceItemViewModel
    {
        public string ItemCode { get; set; }
        public bool Found { get; set; }
        public string Message { get; set; }

        public string ItemName { get; set; }
        public string ItemNo { get; set; }
        public decimal Price { get; set; }
        public bool IsStopped { get; set; }

        public bool HasOffer { get; set; }
        public string OfferNo { get; set; }
        public decimal OfferPrice { get; set; }
        public DateTime? OfferStartDate { get; set; }
        public DateTime? OfferEndDate { get; set; }

        public bool HasAgreement { get; set; }
        public string AgreementNo { get; set; }
        public DateTime? AgreementStartDate { get; set; }
        public DateTime? AgreementEndDate { get; set; }
        public DateTime? AgreementForDate { get; set; } // End of grace period/validity
        public string AgreementStatus { get; set; } // "Active" / "Not Active"
        public bool IsAgreementActive { get; set; }
        public string CompanyName { get; set; }
    }
    public class ItemsInventorySumViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool DateFilterEnabled { get; set; }
        public string ItemCode { get; set; }
        public List<string> SelectedSections { get; set; } = new List<string>();
        public List<SelectListItem> SectionsList { get; set; } = new List<SelectListItem>();
        public string ReportType { get; set; } = "Summary"; // "Summary" or "Details"
        public DataTable ReportData { get; set; }
        public string SelectedMarket { get; set; }
    }
}
