using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    public class POSReceiptListController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly UserManager<AppUser> _userManager;

        // This will hold the dynamically resolved connection string
        private string _dynamicConnOrion;
        // This holds the Commdiv connection to look up Markets
        private readonly string _connCommdiv;

        public POSReceiptListController(IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _configuration = configuration;
            _userManager = userManager;

            // Initial default, will be overridden dynamically
            _dynamicConnOrion = _configuration.GetConnectionString("DefaultConnection1");
            _connCommdiv = _configuration.GetConnectionString("DefaultConnection");
        }

        // Helper to resolve connection string based on user's branch IP
        private async Task SetupDynamicConnectionAsync()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(HttpContext.User);
                if (currentUser != null && !string.IsNullOrEmpty(currentUser.BRANCHID))
                {
                    string marketIp = GetMarketIpAddress(currentUser.BRANCHID);
                    if (!string.IsNullOrEmpty(marketIp))
                    {
                        _dynamicConnOrion = BuildDynamicConnectionString(marketIp);
                    }
                }
            }
            catch (Exception ex)
            {
                // Fallback or log if needed, for potentially unauthenticated requests or errors
                System.Diagnostics.Debug.WriteLine($"Error setting up dynamic connection: {ex.Message}");
            }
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
                Console.WriteLine($"❌ خطأ في جلب IP السوق: {ex.Message}");
                return null;
            }
        }

        // 📌 بناء Connection String ديناميكي بناءً على IP
        private string BuildDynamicConnectionString(string ipAddress)
        {
            return $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={ipAddress})(PORT=1521)))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;";
        }

        public async Task<IActionResult> Index()
        {
            await SetupDynamicConnectionAsync();

            ViewBag.StartDate = DateTime.Now;
            ViewBag.EndDate = DateTime.Now;

            ViewBag.POSList = GetPOSListFromReceipt();
            ViewBag.Cashiers = GetCashiersFromReceipt();

            return View(new DataTable());
        }

        private List<SelectListItem> GetPOSListFromReceipt()
        {
            List<SelectListItem> list = new List<SelectListItem>();
            try
            {
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    using (var cmd = new OracleCommand("SELECT DISTINCT POSNO FROM ORION.IN_POSRECEIPT WHERE POSNO IS NOT NULL ORDER BY POSNO", conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                list.Add(new SelectListItem
                                {
                                    Value = reader["POSNO"].ToString(),
                                    Text = reader["POSNO"].ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        private List<SelectListItem> GetCashiersFromReceipt()
        {
            List<SelectListItem> list = new List<SelectListItem>();
            try
            {
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    using (var cmd = new OracleCommand("SELECT DISTINCT CASHIERNAME FROM ORION.IN_POSRECEIPT WHERE CASHIERNAME IS NOT NULL ORDER BY CASHIERNAME", conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                list.Add(new SelectListItem
                                {
                                    Value = reader["CASHIERNAME"].ToString(),
                                    Text = reader["CASHIERNAME"].ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        [HttpPost]
        public async Task<IActionResult> Search(
       DateTime? startDate, DateTime? endDate,
       string receiptNo1, string receiptNo2,
       string netValue1, string netValue2,
       string itemCode, string barcode,
       bool checkNew, bool checkUpdate, bool checkCancel,
       List<int> receiptTypes, List<int> posNos,
       List<string> storeNos, List<string> cashierNames,
       bool hasVisa, bool hasCoupon, bool hasDiscount, bool hasReceivable,
       bool custNormal, bool custTalbat, bool custDept,
       bool typeSale, bool typeReturn)
        {
            await SetupDynamicConnectionAsync();

            if (!startDate.HasValue) startDate = DateTime.Now;
            if (!endDate.HasValue) endDate = DateTime.Now;

            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.POSList = GetPOSListFromReceipt();
            ViewBag.Cashiers = GetCashiersFromReceipt();

            DataTable dt = new DataTable();

            try
            {
                using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();

                    StringBuilder query = new StringBuilder(@"
                SELECT DISTINCT
                    R.CURDATETIME AS RECEIPT_DATE,
                    TO_CHAR(R.CURDATETIME, 'HH24:MI:SS') AS RECEIPT_TIME,
                    R.RECEIPTno,
                    R.POSNO,
                    R.CASHIERNAME,
                    R.NETVALUE,
                    R.POS_STATUS,
                    CASE R.POS_STATUS
                        WHEN 0 THEN 'New'
                        WHEN 1 THEN 'Transfer'
                        WHEN 2 THEN 'Updated'
                        WHEN 3 THEN 'Cancelled'
                        ELSE 'Unknown'
                    END AS STATUS_DESC,
                    R.BranchNo,
                    R.CURYear,
                    R.CLIENT_NAME
                FROM ORION.IN_POSRECEIPT R
                WHERE R.CURDATETIME >= :startDate
                  AND R.CURDATETIME < :endDate
            ");

                    // Receipt No Filter
                    if (!string.IsNullOrEmpty(receiptNo1) && !string.IsNullOrEmpty(receiptNo2))
                        query.Append($" AND (R.RECEIPTno BETWEEN {receiptNo1} AND {receiptNo2})");
                    else if (!string.IsNullOrEmpty(receiptNo1))
                        query.Append($" AND (R.RECEIPTno = {receiptNo1})");

                    // Net Value Filter
                    if (!string.IsNullOrEmpty(netValue1) && !string.IsNullOrEmpty(netValue2))
                        query.Append($" AND (R.NETVALUE BETWEEN {netValue1} AND {netValue2})");

                    // POS Filter
                    if (posNos != null && posNos.Count > 0)
                        query.Append($" AND R.POSNO IN ({string.Join(",", posNos)})");

                    // Cashier Filter
                    if (cashierNames != null && cashierNames.Count > 0)
                    {
                        var formattedCashiers = cashierNames.Select(c => $"'{c.Replace("'", "''")}'");
                        query.Append($" AND R.CASHIERNAME IN ({string.Join(",", formattedCashiers)})");
                    }

                    // Item/Barcode Filter (Subquery)
                    if (!string.IsNullOrEmpty(itemCode) || !string.IsNullOrEmpty(barcode))
                    {
                        query.Append(@"
                    AND (R.CURYear, R.BranchNo, R.POSNO, R.RECEIPTno) IN (
                        SELECT D.CURYear, D.BranchNo, D.POSNO, D.RECEIPTno
                        FROM ORION.IN_POSRECEIPTDTL D
                        WHERE D.CURYear  = R.CURYear
                          AND D.BranchNo = R.BranchNo
                          AND D.POSNO    = R.POSNO
                          AND D.RECEIPTno= R.RECEIPTno");

                        if (!string.IsNullOrEmpty(itemCode))
                            query.Append($" AND D.itemno = '{itemCode}'");

                        if (!string.IsNullOrEmpty(barcode))
                            query.Append($" AND D.BarCode = '{barcode}'");

                        query.Append(")");
                    }

                    // Status Filter
                    List<int> statuses = new List<int>();
                    if (checkNew) statuses.Add(0);
                    if (checkUpdate) statuses.Add(2);
                    if (checkCancel) statuses.Add(3);

                    if (statuses.Count > 0)
                        query.Append($" AND R.POS_STATUS IN ({string.Join(",", statuses)})");

                    // Attributes
                    if (hasVisa) query.Append(" AND R.PAYVALUEVISA <> 0");
                    if (hasCoupon) query.Append(" AND R.PAYVALUECHECKNUMBER = 99");
                    if (hasDiscount) query.Append(" AND R.DISCOUNTVALUE <> 0");
                    if (hasReceivable) query.Append(" AND R.PAYRECEIVABLEVALUE <> 0 AND NVL(R.CUSTTYPE, 1) <> 2");

                    // Customer Type
                    List<int> custTypes = new List<int>();
                    if (custNormal) custTypes.Add(1);
                    if (custTalbat) custTypes.Add(2);
                    if (custDept) custTypes.Add(3);

                    //if (custTypes.Count > 0)
                    //    query.Append($" AND R.CUSTTYPE IN ({string.Join(",", custTypes)})");

                    // Receipt Type (Sale/Return)
                    List<int> rTypes = new List<int>();
                    if (typeSale) rTypes.Add(1);
                    if (typeReturn) rTypes.Add(2);

                    if (rTypes.Count > 0)
                        query.Append($" AND R.RECEIPTTYPE IN ({string.Join(",", rTypes)})");

                    query.Append(" ORDER BY R.CURDATETIME DESC");

                    using (OracleCommand cmd = new OracleCommand(query.ToString(), conn))
                    {
                        // ✅ الحل: startDate = بداية اليوم، endDate = بداية اليوم التالي
                        cmd.Parameters.Add("startDate", OracleDbType.TimeStamp).Value = startDate.Value.Date;
                        cmd.Parameters.Add("endDate", OracleDbType.TimeStamp).Value = endDate.Value.Date.AddDays(1);

                        using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
            }

            return View("Index", dt);
        }

        public async Task<IActionResult> PrintSlip(int branchNo, int year, int posNo, int receiptNo)
        {
            await SetupDynamicConnectionAsync();

            DataSet ds = new DataSet();
            try
            {
                using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();

                    // Header
                    string headerSql = @"SELECT * FROM ORION.IN_POSRECEIPT 
                                         WHERE BranchNo=:br AND CURYear=:yr AND POSNO=:pos AND RECEIPTno=:rcp";
                    using (OracleCommand cmd = new OracleCommand(headerSql, conn))
                    {
                        cmd.Parameters.Add("br", branchNo);
                        cmd.Parameters.Add("yr", year);
                        cmd.Parameters.Add("pos", posNo);
                        cmd.Parameters.Add("rcp", receiptNo);
                        new OracleDataAdapter(cmd).Fill(ds, "Header");
                    }

                    // items (We need item name usually from another table, but let's check legacy logic)
                    // Legacy joins with IN_POSRECEIPTDTL. Item name might be in ITEMS table or copied?
                    // Assuming basic details for now.
                    string dtlSql = @"
                        SELECT D.*, I.ITM_NAME 
                        FROM ORION.IN_POSRECEIPTDTL D
                        LEFT JOIN ORION.IN_ITEMS I ON D.itemno = I.ITM_CODE
                        WHERE D.BranchNo=:br AND D.CURYear=:yr AND D.POSNO=:pos AND D.RECEIPTno=:rcp
                        ORDER BY D.itemno";

                    using (OracleCommand cmd = new OracleCommand(dtlSql, conn))
                    {
                        cmd.Parameters.Add("br", branchNo);
                        cmd.Parameters.Add("yr", year);
                        cmd.Parameters.Add("pos", posNo);
                        cmd.Parameters.Add("rcp", receiptNo);
                        new OracleDataAdapter(cmd).Fill(ds, "Items");
                    }

                    // Fetch Branch Name
                    string branchSql = @"SELECT BRA_DESCR FROM ORION.SYS_BRANCH WHERE BRA_NUMBER = :br AND ROWNUM = 1";
                    using (OracleCommand cmd = new OracleCommand(branchSql, conn))
                    {
                        cmd.Parameters.Add("br", branchNo);
                        object result = cmd.ExecuteScalar();
                        ViewBag.BranchName = result != null ? result.ToString() : "";
                    }
                }
            }
            catch (Exception ex)
            {
                // Handle error
                return Content("Error: " + ex.Message);
            }

            return View(ds); // Created PrintSlip view expecting DataSet
        }
        public async Task<IActionResult> Analysis(string reportType, DateTime? startDate, DateTime? endDate)
        {
            await SetupDynamicConnectionAsync();

            // Default to "Day" report
            if (string.IsNullOrEmpty(reportType)) reportType = "2";

            // Logic from Legacy: Date restriction (Data before 2 days ago)
            // TxtCurDateTime1.Text = DateTime.Now.AddDays(-2).ToString()
            DateTime maxDate = DateTime.Now.AddDays(-2);

            if (!startDate.HasValue) startDate = maxDate;
            if (!endDate.HasValue) endDate = maxDate;

            // Enforce restriction if user tries to select today/yesterday (optional, but follows legacy logic)
            if (startDate > maxDate) startDate = maxDate;
            if (endDate > maxDate) endDate = maxDate;

            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.ReportType = reportType;

            DataTable dt = new DataTable();
            if (!string.IsNullOrEmpty(reportType))
            {
                dt = GetAnalysisData(reportType, startDate.Value, endDate.Value);
            }

            return View(dt);
        }

        private DataTable GetAnalysisData(string reportType, DateTime startDate, DateTime endDate)
        {
            DataTable dt = new DataTable();
            string sql = "";

            switch (reportType)
            {
                case "1": // Sales By Hour
                    sql = @"
                SELECT SHOUR AS Label, NetSales AS Value
                FROM Orion.SALES_BY_HOUR
                WHERE TO_DATE(SDay, 'dd/MM/yyyy') BETWEEN :d1 AND :d2
                ORDER BY SHOUR";
                    break;

                case "2": // Sales By Day
                    sql = @"
                SELECT SDay AS Label, NetSales AS Value
                FROM Orion.SALES_BY_Day
                WHERE TO_DATE(SDay, 'dd/MM/yyyy') BETWEEN :d1 AND :d2
                ORDER BY TO_DATE(SDay, 'dd/MM/yyyy')";
                    break;

                case "3": // Sales By Week
                    sql = @"
                SELECT 
                    TO_CHAR(TO_DATE(SDay, 'dd/MM/yyyy'), 'IYYY-IW') AS Label,
                    SUM(NetSales) AS Value
                FROM Orion.SALES_BY_Day
                WHERE TO_DATE(SDay, 'dd/MM/yyyy') BETWEEN :d1 AND :d2
                GROUP BY TO_CHAR(TO_DATE(SDay, 'dd/MM/yyyy'), 'IYYY-IW')
                ORDER BY TO_CHAR(TO_DATE(SDay, 'dd/MM/yyyy'), 'IYYY-IW')";
                    break;

                case "4": // Sales By Month ✅ FIXED
                    sql = @"
                SELECT Label, Value
                FROM (
                    SELECT 
                        TO_CHAR(TO_DATE(SDay, 'dd/MM/yyyy'), 'MM/YYYY') AS Label,
                        SUM(NetSales) AS Value,
                        MIN(TO_DATE(SDay, 'dd/MM/yyyy')) AS SortDate
                    FROM Orion.SALES_BY_Day
                    WHERE TO_DATE(SDay, 'dd/MM/yyyy') BETWEEN :d1 AND :d2
                    GROUP BY TO_CHAR(TO_DATE(SDay, 'dd/MM/yyyy'), 'MM/YYYY')
                )
                ORDER BY SortDate";
                    break;
            }

            if (string.IsNullOrEmpty(sql))
                return dt;

            try
            {
                using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();

                    using (OracleCommand cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("d1", OracleDbType.Date).Value = startDate.Date;
                        cmd.Parameters.Add("d2", OracleDbType.Date).Value = endDate.Date;

                        using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }

                System.Diagnostics.Debug.WriteLine(
                    $"Report Type: {reportType}, Rows: {dt.Rows.Count}");
            }
            catch (Exception ex)
            {
                dt = new DataTable();
                dt.Columns.Add("Label");
                dt.Columns.Add("Value", typeof(decimal));

                DataRow errRow = dt.NewRow();
                errRow["Label"] = "Error: " + ex.Message;
                errRow["Value"] = 0;
                dt.Rows.Add(errRow);

                System.Diagnostics.Debug.WriteLine("Error: " + ex.Message);
            }

            return dt;
        }
        public async Task<IActionResult> ReceiptListXZ(
            DateTime? startDate, DateTime? endDate,
            string receiptNo1, string receiptNo2,
            List<int> posNos, List<string> cashierIds,
            string reportType, bool performSearch = false)
        {
            await SetupDynamicConnectionAsync();

            if (!startDate.HasValue) startDate = DateTime.Now;
            if (!endDate.HasValue) endDate = DateTime.Now;

            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;

            // Populate Dropdowns
            ViewBag.POSList = GetPOSList();
            ViewBag.Cashiers = GetCashiers();

            DataTable dt = new DataTable();

            if (!performSearch)
            {
                // Return empty, user must click search
                return View(dt);
            }

            try
            {
                using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    StringBuilder query = new StringBuilder(@"
                        SELECT 
                            R.*, 
                            U.USR_NAME,
                            B.Bra_Descr,
                            SB.Bra_Descr AS Store_Name,
                            R.XZ_SERIAL AS MySerial
                        FROM ORION.IN_POSXZ R
                        JOIN ORION.SYS_BRANCH B ON R.XZ_BranchNo = B.BRA_NUMBER AND B.Bra_Level = 1
                        JOIN ORION.SYS_BRANCH SB ON R.XZ_StoreNo = SB.BRA_CODE
                        LEFT JOIN ORION.Sys_Users U ON R.XZ_CASHEIR = U.USR_NUMBER
                        WHERE R.XZ_DATE BETWEEN :startDate AND :endDate
                    ");

                    // POS Filter
                    if (posNos != null && posNos.Count > 0)
                    {
                        query.Append($" AND R.XZ_POSNO IN ({string.Join(",", posNos)})");
                    }

                    // Cashier Filter
                    if (cashierIds != null && cashierIds.Count > 0)
                    {
                        query.Append($" AND R.XZ_CASHEIR IN ({string.Join(",", cashierIds)})");
                    }

                    // Receipt No Range
                    if (!string.IsNullOrEmpty(receiptNo1) && !string.IsNullOrEmpty(receiptNo2))
                    {
                        query.Append($" AND R.XZ_SERIAL BETWEEN {receiptNo1} AND {receiptNo2}");
                    }
                    else if (!string.IsNullOrEmpty(receiptNo1))
                    {
                        query.Append($" AND R.XZ_SERIAL = {receiptNo1}");
                    }

                    // Report Type
                    if (!string.IsNullOrEmpty(reportType))
                    {
                        query.Append($" AND R.XZ_TYPE = '{reportType}'");
                    }

                    query.Append(" ORDER BY R.XZ_DATE DESC, R.XZ_SERIAL DESC");

                    using (OracleCommand cmd = new OracleCommand(query.ToString(), conn))
                    {
                        cmd.Parameters.Add("startDate", OracleDbType.Date).Value = startDate.Value.Date;
                        cmd.Parameters.Add("endDate", OracleDbType.Date).Value = endDate.Value.Date;

                        using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
            }

            return View(dt);
        }

        private List<SelectListItem> GetPOSList()
        {
            List<SelectListItem> list = new List<SelectListItem>();
            try
            {
                // Warning: GetPOSList is synchronous, so it uses _dynamicConnOrion assuming SetupDynamicConnectionAsync was called by the ACTION before this.
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    using (var cmd = new OracleCommand("SELECT POS_No FROM ORION.IN_POS ORDER BY POS_No", conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                list.Add(new SelectListItem
                                {
                                    Value = reader["POS_No"].ToString(),
                                    Text = reader["POS_No"].ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        private List<SelectListItem> GetCashiers()
        {
            List<SelectListItem> list = new List<SelectListItem>();
            try
            {
                using (var conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    // Query distinct cashiers directly from Users table that have activity in POSXZ or generally all users
                    // Legacy code used MyDll.GetUsers() which implies all users.
                    // But to be helpful, let's only show users who ARE cashiers.
                    using (var cmd = new OracleCommand("SELECT USR_NUMBER, USR_NAME FROM ORION.Sys_Users WHERE USR_NUMBER IN (SELECT DISTINCT XZ_CASHEIR FROM ORION.IN_POSXZ) ORDER BY USR_NAME", conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                list.Add(new SelectListItem
                                {
                                    Value = reader["USR_NUMBER"].ToString(),
                                    Text = reader["USR_NAME"].ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch { }
            return list;
        }
        public async Task<IActionResult> PrintXZ(int branchNo, int year, int serial)
        {
            await SetupDynamicConnectionAsync();

            DataSet ds = new DataSet();
            try
            {
                using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();

                    // Get XZ Report Header
                    string headerSql = @"
                SELECT 
                    R.*, 
                    U.USR_NAME, 
                    U.USR_FULLNAME,
                    B.Bra_Descr,
                    SB.Bra_Descr AS Store_Name
                FROM ORION.IN_POSXZ R
                JOIN ORION.SYS_BRANCH B ON R.XZ_BranchNo = B.BRA_NUMBER AND B.Bra_Level = 1
                JOIN ORION.SYS_BRANCH SB ON R.XZ_StoreNo = SB.BRA_CODE
                LEFT JOIN ORION.Sys_Users U ON R.XZ_CASHEIR = U.USR_NUMBER
                WHERE R.XZ_BranchNo = :br 
                AND R.XZ_YEAR = :yr 
                AND R.XZ_SERIAL = :ser";

                    DataTable headerDt = new DataTable("V_POSXZ");
                    using (OracleCommand cmd = new OracleCommand(headerSql, conn))
                    {
                        cmd.Parameters.Add("br", branchNo);
                        cmd.Parameters.Add("yr", year);
                        cmd.Parameters.Add("ser", serial);
                        new OracleDataAdapter(cmd).Fill(headerDt);
                    }

                    if (headerDt.Rows.Count == 0)
                    {
                        return Content("Report not found.");
                    }

                    DataRow xzRow = headerDt.Rows[0];

                    // Get time range for filtering
                    DateTime xzDate = Convert.ToDateTime(xzRow["XZ_DATE"]);

                    // Parse time strings - they might be in format "HH:mm:ss" or DateTime
                    string fromTime = xzRow["XZ_FROMTIME"] is DateTime
                        ? ((DateTime)xzRow["XZ_FROMTIME"]).ToString("HH:mm:ss")
                        : xzRow["XZ_FROMTIME"].ToString();

                    string toTime = xzRow["XZ_TOTIME"] is DateTime
                        ? ((DateTime)xzRow["XZ_TOTIME"]).ToString("HH:mm:ss")
                        : xzRow["XZ_TOTIME"].ToString();

                    int posNo = Convert.ToInt32(xzRow["XZ_POSNO"]);

                    // Query Deleted Receipts (from LOG table)
                    string delReceiptFilter = $@"
                WHERE TRUNC(CURDATETIME) = TO_DATE('{xzDate:dd/MM/yyyy}','dd/MM/yyyy')
                AND TO_CHAR(CURDATETIME,'HH24:MI:SS') BETWEEN '{fromTime}' AND '{toTime}'";

                    string delItemFilter = $@"
                WHERE TRUNC(CREATED_DATE) = TO_DATE('{xzDate:dd/MM/yyyy}','dd/MM/yyyy')
                AND TO_CHAR(CREATED_DATE,'HH24:MI:SS') BETWEEN '{fromTime}' AND '{toTime}'";

                    decimal delSlipCnt = 0, delSlipTotal = 0, delItemCnt = 0, delItemTotal = 0;

                    using (OracleCommand cmd = new OracleCommand($"SELECT COUNT(*) FROM ORION.IN_POSRECEIPTLOG {delReceiptFilter} AND POSNO = {posNo}", conn))
                    {
                        delSlipCnt = Convert.ToDecimal(cmd.ExecuteScalar() ?? 0);
                    }
                    using (OracleCommand cmd = new OracleCommand($"SELECT NVL(SUM(NETVALUE),0) FROM ORION.IN_POSRECEIPTLOG {delReceiptFilter} AND POSNO = {posNo}", conn))
                    {
                        delSlipTotal = Convert.ToDecimal(cmd.ExecuteScalar() ?? 0);
                    }
                    using (OracleCommand cmd = new OracleCommand($"SELECT COUNT(*) FROM ORION.IN_POSRECEIPTDTL_LOG {delItemFilter} AND POSNO = {posNo}", conn))
                    {
                        delItemCnt = Convert.ToDecimal(cmd.ExecuteScalar() ?? 0);
                    }
                    using (OracleCommand cmd = new OracleCommand($"SELECT NVL(SUM(TOTAL_PRICE),0) FROM ORION.IN_POSRECEIPTDTL_LOG {delItemFilter} AND POSNO = {posNo}", conn))
                    {
                        delItemTotal = Convert.ToDecimal(cmd.ExecuteScalar() ?? 0);
                    }

                    // Query Visa Details (grouped by type)
                    string visaSql = $@"
                SELECT 
                    DECODE(PAYVISATYPE, NULL, 'No Name', PAYVISATYPE) AS VISATYPE,
                    COUNT(RECEIPTNO) AS Cnt,
                    SUM(PAYVALUEVISA) AS VisaTotal
                FROM ORION.IN_POSRECEIPT
                WHERE TRUNC(CURDATETIME) = TO_DATE('{xzDate:dd/MM/yyyy}','dd/MM/yyyy')
                AND TO_CHAR(CURDATETIME,'HH24:MI:SS') BETWEEN '{fromTime}' AND '{toTime}'
                AND PAYVALUEVISA <> 0 
                AND POSNO = {posNo}
                GROUP BY DECODE(PAYVISATYPE, NULL, 'No Name', PAYVISATYPE)";

                    DataTable visaDt = new DataTable("TblCreditDetails");
                    using (OracleCommand cmd = new OracleCommand(visaSql, conn))
                    {
                        new OracleDataAdapter(cmd).Fill(visaDt);
                    }

                    // Build DataSet
                    ds.Tables.Add(headerDt);
                    ds.Tables.Add(visaDt);

                    // Pass additional data via ViewBag
                    ViewBag.DelSlipCnt = delSlipCnt;
                    ViewBag.DelSlipTotal = delSlipTotal;
                    ViewBag.DelItemCnt = delItemCnt;
                    ViewBag.DelItemTotal = delItemTotal;
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View(ds);
        }
        public async Task<IActionResult> PrintDetailedList(
            DateTime? startDate, DateTime? endDate,
            string receiptNo1, string receiptNo2,
            List<int> posNos, List<string> cashierIds,
            string reportType)
        {
            await SetupDynamicConnectionAsync();

            if (!startDate.HasValue) startDate = DateTime.Now;
            if (!endDate.HasValue) endDate = DateTime.Now;

            DataTable dt = new DataTable();
            decimal rfDiscount = 0;

            try
            {
                using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();

                    using (OracleCommand cmd = new OracleCommand("SP_GET_DETAILED_LIST", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("p_start_date", OracleDbType.Date).Value = startDate.Value.Date;
                        cmd.Parameters.Add("p_end_date", OracleDbType.Date).Value = endDate.Value.Date;

                        cmd.Parameters.Add("p_receipt_no1", OracleDbType.Varchar2).Value =
                            !string.IsNullOrEmpty(receiptNo1) ? (object)receiptNo1 : DBNull.Value;

                        cmd.Parameters.Add("p_receipt_no2", OracleDbType.Varchar2).Value =
                            !string.IsNullOrEmpty(receiptNo2) ? (object)receiptNo2 : DBNull.Value;

                        cmd.Parameters.Add("p_pos_nos", OracleDbType.Varchar2).Value =
                            posNos != null && posNos.Count > 0 ? (object)string.Join(",", posNos) : DBNull.Value;

                        cmd.Parameters.Add("p_cashier_ids", OracleDbType.Varchar2).Value =
                            cashierIds != null && cashierIds.Count > 0 ? (object)string.Join(",", cashierIds) : DBNull.Value;

                        cmd.Parameters.Add("p_report_type", OracleDbType.Varchar2).Value =
                            !string.IsNullOrEmpty(reportType) ? (object)reportType : DBNull.Value;

                        OracleParameter cursorParam = cmd.Parameters.Add("p_main_cursor", OracleDbType.RefCursor);
                        cursorParam.Direction = ParameterDirection.Output;

                        OracleParameter discountParam = cmd.Parameters.Add("p_rf_discount", OracleDbType.Decimal);
                        discountParam.Direction = ParameterDirection.Output;

                        using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }

                        rfDiscount = discountParam.Value != null && discountParam.Value != DBNull.Value
                            ? Convert.ToDecimal(discountParam.Value.ToString())
                            : 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
            }

            ViewBag.StartDate = startDate.Value.ToString("dd/MM/yyyy");
            ViewBag.EndDate = endDate.Value.ToString("dd/MM/yyyy");
            ViewBag.RFDiscount = rfDiscount;

            return View(dt);
        }
        public async Task<IActionResult> XZClosePost()
        {
            await SetupDynamicConnectionAsync();
            DataTable dt = new DataTable();

            try
            {
                // Fetch Unposted Z Reports with expanded fields matching legacy logic
                // Legacy Query Construction:
                // Msg = Msg.Append(" SELECT XZ_BRANCHNO,XZ_POSNO,XZ_YEAR,XZ_SERIAL,XZ_DATE,XZ_FROMTIME,XZ_TOTIME,XZ_CASHEIR,XZ_USERNUMBER,XZ_COUNTBEGIN,XZ_COUNTCOUNTER,XZ_LEAVE,XZ_DEPOSIT, ")
                // Msg = Msg.Append(" XZ_SALESAMOUNT,XZ_RETURNAMOUNT,XZ_SALESCOUNT,XZ_RETURNCOUNT,XZ_STORENO,XZ_PRINTED,XZ_CREATEDDATE,XZ_TYPE,(XZ_CASHSALES - XZ_RETURNAMOUNT) As XZ_CASHSALES, ")
                // Msg = Msg.Append(" XZ_INCASHSALES,XZ_CREDITSALES,XZ_INCREDITSALES,XZ_COUPONSALES,XZ_INCOUPONSALES,XZ_DISCOUNTVALUE,XZ_VOUCHER,XZ_ISCLOSE,XZ_ISPOST, ")
                // Msg = Msg.Append(" XZ_VISACOUNT,XZ_COUPONCOUNT,XZ_WALLETVALUE,XZ_WALLETCOUNT,XZ_RECEIVABLEVALUE,XZ_RECEIVABLECOUNT, ")
                // Msg = Msg.Append(" (XZ_TALBATVALUE - XZ_TALBATRETURN) AS XZ_TALBATVALUE,XZ_TALBATCOUNT, ")
                // Msg = Msg.Append(" XZ_TALBATRETURN,XZ_TALBATRETURNCOUNT,USR_NAME,BRA_DESCR,STORE_DESCR,0 As Different FROM ORION.V_POSXZ Where 1 = 1 ")

                string sql = @"
                    SELECT 
                        XZ_BRANCHNO, XZ_POSNO, XZ_YEAR, XZ_SERIAL, XZ_DATE, XZ_FROMTIME, XZ_TOTIME, XZ_CASHEIR, 
                        XZ_USERNUMBER, XZ_COUNTBEGIN, XZ_COUNTCOUNTER, XZ_LEAVE, XZ_DEPOSIT, 
                        XZ_SALESAMOUNT, XZ_RETURNAMOUNT, XZ_SALESCOUNT, XZ_RETURNCOUNT, XZ_STORENO, 
                        XZ_PRINTED, XZ_CREATEDDATE, XZ_TYPE,
                        (XZ_CASHSALES - XZ_RETURNAMOUNT) AS XZ_CASHSALES, 
                        XZ_INCASHSALES, XZ_CREDITSALES, XZ_INCREDITSALES, 
                        XZ_COUPONSALES, XZ_INCOUPONSALES, XZ_DISCOUNTVALUE, 
                        XZ_VOUCHER, XZ_ISCLOSE, XZ_ISPOST, 
                        XZ_VISACOUNT, XZ_COUPONCOUNT, XZ_WALLETVALUE, XZ_WALLETCOUNT, 
                        XZ_RECEIVABLEVALUE, XZ_RECEIVABLECOUNT, 
                        (XZ_TALBATVALUE - XZ_TALBATRETURN) AS XZ_TALBATVALUE, XZ_TALBATCOUNT, 
                        XZ_TALBATRETURN, XZ_TALBATRETURNCOUNT, 
                        USR_NAME, BRA_DESCR, STORE_DESCR, 
                        0 AS Different 
                    FROM ORION.V_POSXZ 
                    WHERE XZ_ISCLOSE = 0 AND XZ_TYPE = 'Z'
                    ORDER BY XZ_DATE DESC, XZ_SERIAL DESC";

                using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    using (OracleCommand cmd = new OracleCommand(sql, conn))
                    {
                        using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }

                // Calculate "CashDifference" and "Different" columns if needed logic exists
                if (!dt.Columns.Contains("CashDifference")) dt.Columns.Add("CashDifference", typeof(decimal));

                foreach (DataRow row in dt.Rows)
                {
                    decimal deposit = row["XZ_DEPOSIT"] != DBNull.Value ? Convert.ToDecimal(row["XZ_DEPOSIT"]) : 0;
                    decimal inCashInfo = row["XZ_INCASHSALES"] != DBNull.Value ? Convert.ToDecimal(row["XZ_INCASHSALES"]) : 0; // Legacy logic usually compares deposit vs system cash

                    // Legacy "Different" column is usually 0 in query but might be calculated
                    // Assuming basic difference for display
                    row["CashDifference"] = deposit - inCashInfo;
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
            }

            return View(dt);
        }

        [HttpPost]
        [RequestFormLimits(ValueCountLimit = int.MaxValue)]
        public async Task<IActionResult> PostXZ()
        {
            await SetupDynamicConnectionAsync();

            int postedCount = 0;
            string lastError = "";

            // استخراج القيم المختارة يدوياً من النموذج
            if (!Request.HasFormContentType)
            {
                TempData["Message"] = "❌ لم يتم إرسال نموذج بيانات صحيح";
                return RedirectToAction("XZClosePost");
            }

            var form = Request.Form;
            var selectedXZ = form["selectedXZ"].ToList();

            if (selectedXZ == null || !selectedXZ.Any())
            {
                TempData["Message"] = "⚠️ لم يتم اختيار أي تقرير للترحيل";
                return RedirectToAction("XZClosePost");
            }

            try
            {
                using (OracleConnection srcConn = new OracleConnection(_dynamicConnOrion)) // Local Market DB
                using (OracleConnection destConn = new OracleConnection(_connCommdiv)) // Central DB (Used to be ARMYINV, now ORION per user)
                {
                    srcConn.Open();
                    destConn.Open();

                    foreach (var xzKey in selectedXZ)
                    {
                        // xzKey expected format: "BranchNo_Year_Serial"
                        var parts = xzKey.Split('_');
                        if (parts.Length != 3) continue;

                        int branchNo = int.Parse(parts[0]);
                        int year = int.Parse(parts[1]);
                        int serial = int.Parse(parts[2]);

                        // 0. Update Source with User Input (Voucher & Cash)
                        // Retrieve values using the key directly from the form collection
                        string voucherNo = form[$"voucherNos[{xzKey}]"];
                        string cashInput = form[$"enteredCash[{xzKey}]"];
                        decimal cashValue = 0;
                        decimal.TryParse(cashInput, out cashValue);

                        // Update XZ_VOUCHER and XZ_DEPOSIT (Entered Cash) in source and mark as CLOSED (Local)
                        string updateSourceInputSql = @"
                            UPDATE ORION.IN_POSXZ 
                            SET XZ_VOUCHER = :voucher, 
                                XZ_DEPOSIT = :cash,
                                XZ_ISCLOSE = 1
                            WHERE XZ_BranchNo=:br AND XZ_YEAR=:yr AND XZ_SERIAL=:ser";

                        using (var cmd = new OracleCommand(updateSourceInputSql, srcConn))
                        {
                            cmd.Parameters.Add("voucher", voucherNo);
                            cmd.Parameters.Add("cash", cashValue);
                            cmd.Parameters.Add("br", branchNo);
                            cmd.Parameters.Add("yr", year);
                            cmd.Parameters.Add("ser", serial);
                            cmd.ExecuteNonQuery();
                        }

                        // 1. Fetch full XZ record from Source (Now it has updated values)
                        string fetchSql = "SELECT * FROM ORION.IN_POSXZ WHERE XZ_BranchNo=:br AND XZ_YEAR=:yr AND XZ_SERIAL=:ser";
                        DataTable xzData = new DataTable();
                        using (var cmd = new OracleCommand(fetchSql, srcConn))
                        {
                            cmd.Parameters.Add("br", branchNo);
                            cmd.Parameters.Add("yr", year);
                            cmd.Parameters.Add("ser", serial);
                            new OracleDataAdapter(cmd).Fill(xzData);
                        }

                        if (xzData.Rows.Count > 0)
                        {
                            DataRow row = xzData.Rows[0];

                            // 2. Insert into Destination (ORION.IN_POSXZ - Correct Table per User)
                            string insertSql = @"
                                INSERT INTO ORION.IN_POSXZ (
                                    XZ_BRANCHNO, XZ_POSNO, XZ_YEAR, XZ_SERIAL, XZ_DATE, XZ_FROMTIME, XZ_TOTIME, XZ_CASHEIR, 
                                    XZ_SalesAmount, XZ_ReturnAmount, XZ_CASHSALES, XZ_INCASHSALES, XZ_CREDITSALES, 
                                    XZ_INCREDITSALES, XZ_COUPONSALES, XZ_INCOUPONSALES, XZ_DISCOUNTVALUE, XZ_VOUCHER, 
                                    XZ_SalesCount, XZ_ReturnCount, XZ_CreatedDate, XZ_TYPE
                                ) VALUES (
                                    :p1, :p2, :p3, :p4, :p5, :p6, :p7, :p8, 
                                    :p9, :p10, :p11, :p12, :p13, 
                                    :p14, :p15, :p16, :p17, :p18, 
                                    :p19, :p20, :p21, :p22
                                )";

                            using (var cmd = new OracleCommand(insertSql, destConn))
                            {
                                cmd.Parameters.Add("p1", row["XZ_BRANCHNO"]);
                                cmd.Parameters.Add("p2", row["XZ_POSNO"]);
                                cmd.Parameters.Add("p3", row["XZ_YEAR"]);
                                cmd.Parameters.Add("p4", row["XZ_SERIAL"]);
                                cmd.Parameters.Add("p5", row["XZ_DATE"]);
                                cmd.Parameters.Add("p6", row["XZ_FROMTIME"]);
                                cmd.Parameters.Add("p7", row["XZ_TOTIME"]);
                                cmd.Parameters.Add("p8", row["XZ_CASHEIR"]);
                                cmd.Parameters.Add("p9", row["XZ_SalesAmount"]);
                                cmd.Parameters.Add("p10", row["XZ_ReturnAmount"]);
                                cmd.Parameters.Add("p11", row["XZ_CASHSALES"]);
                                cmd.Parameters.Add("p12", row["XZ_INCASHSALES"]);
                                cmd.Parameters.Add("p13", row["XZ_CREDITSALES"]);
                                cmd.Parameters.Add("p14", row["XZ_INCREDITSALES"]);
                                cmd.Parameters.Add("p15", row["XZ_COUPONSALES"]);
                                cmd.Parameters.Add("p16", row["XZ_INCOUPONSALES"]);
                                cmd.Parameters.Add("p17", row["XZ_DISCOUNTVALUE"]);
                                cmd.Parameters.Add("p18", row["XZ_VOUCHER"]);
                                cmd.Parameters.Add("p19", row["XZ_SalesCount"]);
                                cmd.Parameters.Add("p20", row["XZ_ReturnCount"]);
                                cmd.Parameters.Add("p21", row["XZ_CreatedDate"]); // Date
                                cmd.Parameters.Add("p22", row["XZ_TYPE"]);

                                try { cmd.ExecuteNonQuery(); } catch { }
                            }

                            // 3. Update Source as Posted
                            string updateSql = "UPDATE ORION.IN_POSXZ SET XZ_ISPOST=1 WHERE XZ_BranchNo=:br AND XZ_YEAR=:yr AND XZ_SERIAL=:ser";
                            using (var cmd = new OracleCommand(updateSql, srcConn))
                            {
                                cmd.Parameters.Add("br", branchNo);
                                cmd.Parameters.Add("yr", year);
                                cmd.Parameters.Add("ser", serial);
                                cmd.ExecuteNonQuery();
                            }

                            postedCount++;
                        }
                    }
                }

                TempData["Message"] = $"✅ تم إغلاق الصناديق وترحيلها بنجاح. عدد السجلات: {postedCount}";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"❌ حدث خطأ أثناء الترحيل: {ex.Message}";
            }

            return RedirectToAction("XZClosePost");
        }

        public async Task<IActionResult> GetShelfItems(string itemCode, string itemDesc)
        {
            await SetupDynamicConnectionAsync();
            itemCode = itemCode?.Trim();
            itemDesc = itemDesc?.Trim();

            bool hasCode = !string.IsNullOrEmpty(itemCode) && itemCode.Length >= 2;
            bool hasDesc = !string.IsNullOrEmpty(itemDesc) && itemDesc.Length >= 2;
            if (!hasCode && !hasDesc)
            {
                return Json(Array.Empty<object>());
            }

            DataTable dt = new DataTable();
            try
            {
                using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    const int maxRows = 200;
                    var whereParts = new List<string> { "IB_UPC IS NOT NULL" };
                    var descTerms = new List<string>();

                    if (hasCode)
                    {
                        whereParts.Add("(IB_UPC = :codeExact OR ITM_CODE = :codeExact OR IB_UPC LIKE :codePrefix OR ITM_CODE LIKE :codePrefix)");
                    }

                    if (hasDesc)
                    {
                        descTerms = itemDesc
                            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                            .Select(t => t.Trim())
                            .Where(t => t.Length >= 2)
                            .Take(4)
                            .ToList();

                        for (int i = 0; i < descTerms.Count; i++)
                        {
                            whereParts.Add($"UPPER(ITM_NAME) LIKE :desc{i}");
                        }
                    }

                    if (whereParts.Count == 1)
                    {
                        return Json(Array.Empty<object>());
                    }

                    string orderBy = hasCode
                        ? @" ORDER BY CASE
                                WHEN IB_UPC = :codeExact OR ITM_CODE = :codeExact THEN 0
                                WHEN IB_UPC LIKE :codePrefix OR ITM_CODE LIKE :codePrefix THEN 1
                                ELSE 2
                            END, ITM_NAME"
                        : "";

                    string sql = $@"
                        SELECT ITM_CODE, ITM_NAME, ITEMPRICE, IB_UPC
                        FROM (
                            SELECT ITM_CODE, ITM_NAME, ITEMPRICE, IB_UPC
                            FROM ORION.ITEMINFO
                            WHERE {string.Join(" AND ", whereParts)}
                            {orderBy}
                        )
                        WHERE ROWNUM <= :maxRows";

                    using (OracleCommand cmd = new OracleCommand(sql, conn))
                    {
                        cmd.BindByName = true;
                        cmd.Parameters.Add("maxRows", OracleDbType.Int32).Value = maxRows;

                        if (hasCode)
                        {
                            cmd.Parameters.Add("codeExact", OracleDbType.Varchar2).Value = itemCode;
                            cmd.Parameters.Add("codePrefix", OracleDbType.Varchar2).Value = itemCode + "%";
                        }

                        for (int i = 0; i < descTerms.Count; i++)
                        {
                            cmd.Parameters.Add($"desc{i}", OracleDbType.Varchar2).Value = "%" + descTerms[i].ToUpperInvariant() + "%";
                        }

                        using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }

            var results = new List<object>();
            foreach (DataRow row in dt.Rows)
            {
                results.Add(new
                {
                    itmId = row["ITM_CODE"],
                    itmDesc = row["ITM_NAME"],
                    itmPrice = row["ITEMPRICE"],
                    itmCode = row["IB_UPC"]
                });
            }

            return Json(results);
        }

        public async Task<IActionResult> PrintShelfTagsReport(string[] selectedCodes)
        {
            await SetupDynamicConnectionAsync();
            DataTable dt = new DataTable();
            if (selectedCodes == null || selectedCodes.Length == 0) return Content("No items selected.");

            try
            {
                using (OracleConnection conn = new OracleConnection(_dynamicConnOrion))
                {
                    conn.Open();
                    // Build IN clause
                    var codes = selectedCodes.Select(c => $"'{c.Replace("'", "''")}'");
                    string sql = $"SELECT ITM_CODE, ITM_NAME, ITEMPRICE, IB_UPC FROM ORION.ITEMINFO WHERE IB_UPC IN ({string.Join(",", codes)})";

                    using (OracleCommand cmd = new OracleCommand(sql, conn))
                    {
                        using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }

                    // Get Branch Name for report header
                    string branchSql = @"SELECT BRA_DESCR FROM ORION.SYS_BRANCH WHERE BRA_LEVEL = 1 AND ROWNUM = 1";
                    using (OracleCommand cmd = new OracleCommand(branchSql, conn))
                    {
                        ViewBag.BranchName = cmd.ExecuteScalar()?.ToString() ?? "";
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View(dt);
        }
        public IActionResult PrintShelfTag()
        {
            return View(new DataTable());
        }
    }

}

