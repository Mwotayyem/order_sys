using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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

        public IActionResult Index()
        {
            ViewBag.StartDate = DateTime.Now;
            ViewBag.EndDate = DateTime.Now;
            return View(new DataTable());
        }

        [HttpPost]
        public async Task<IActionResult> Search(
            DateTime? startDate, DateTime? endDate,
            string receiptNo1, string receiptNo2,
            string netValue1, string netValue2,
            string itemCode, string barcode,
            bool checkNew, bool checkUpdate, bool checkCancel,
            List<int> receiptTypes, List<int> posNos, List<string> storeNos,
            bool hasVisa, bool hasCoupon, bool hasDiscount,
            bool custNormal, bool custTalbat, bool custDept)
        {
            await SetupDynamicConnectionAsync();

            if (!startDate.HasValue) startDate = DateTime.Now;
            if (!endDate.HasValue) endDate = DateTime.Now;

            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;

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
                        WHERE R.CURDATETIME BETWEEN :startDate AND :endDate
                    ");

                    // Additional Filters logic mimicking legacy VB code

                    if (!string.IsNullOrEmpty(receiptNo1) && !string.IsNullOrEmpty(receiptNo2))
                    {
                        query.Append($" AND (R.RECEIPTno BETWEEN {receiptNo1} AND {receiptNo2})");
                    }
                    else if (!string.IsNullOrEmpty(receiptNo1))
                    {
                        query.Append($" AND (R.RECEIPTno = {receiptNo1})");
                    }

                    if (!string.IsNullOrEmpty(netValue1) && !string.IsNullOrEmpty(netValue2))
                    {
                        query.Append($" AND (R.NETVALUE BETWEEN {netValue1} AND {netValue2})");
                    }

                    // Item/Barcode Filter (Subquery)
                    if (!string.IsNullOrEmpty(itemCode) || !string.IsNullOrEmpty(barcode))
                    {
                        query.Append(@" AND (R.CURYear, R.BranchNo, R.POSNO, R.RECEIPTno) IN (
                            SELECT D.CURYear, D.BranchNo, D.POSNO, D.RECEIPTno 
                            FROM ORION.IN_POSRECEIPTDTL D 
                            WHERE D.CURYear=R.CURYear AND D.BranchNo=R.BranchNo AND D.POSNO=R.POSNO AND D.RECEIPTno=R.RECEIPTno");
                        
                        if (!string.IsNullOrEmpty(itemCode))
                            query.Append($" AND D.itemno = '{itemCode}'");
                        
                        if (!string.IsNullOrEmpty(barcode))
                            query.Append($" AND D.BarCode = '{barcode}'");
                            
                        query.Append(")");
                    }

                    // Status Filter
                    List<int> statuses = new List<int>();
                    if (checkNew) statuses.Add(0); // 0 = New
                    if (checkUpdate) statuses.Add(2); // 2 = Updated
                    if (checkCancel) statuses.Add(3); // 3 = Cancel

                    if (statuses.Count > 0)
                    {
                        query.Append($" AND R.POS_STATUS IN ({string.Join(",", statuses)})");
                    }

                    // Attributes
                    if (hasVisa) query.Append(" AND R.PAYVALUEVISA <> 0");
                    if (hasCoupon) query.Append(" AND R.PAYVALUECHECKNUMBER = 99");
                    if (hasDiscount) query.Append(" AND R.DISCOUNTVALUE <> 0");

                    // Customer Type
                    List<int> custTypes = new List<int>();
                    if (custNormal) custTypes.Add(1);
                    if (custTalbat) custTypes.Add(2);
                    if (custDept) custTypes.Add(3);

                    if (custTypes.Count > 0)
                    {
                         query.Append($" AND R.CUSTTYPE IN ({string.Join(",", custTypes)})");
                    }

                    query.Append(" ORDER BY R.CURDATETIME DESC");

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
            try {
                // Warning: GetPOSList is synchronous, so it uses _dynamicConnOrion assuming SetupDynamicConnectionAsync was called by the ACTION before this.
                using (var conn = new OracleConnection(_dynamicConnOrion)) {
                    conn.Open();
                    using (var cmd = new OracleCommand("SELECT POS_No FROM ORION.IN_POS ORDER BY POS_No", conn)) {
                        using (var reader = cmd.ExecuteReader()) {
                            while (reader.Read()) {
                                list.Add(new SelectListItem {
                                    Value = reader["POS_No"].ToString(),
                                    Text = reader["POS_No"].ToString()
                                });
                            }
                        }
                    }
                }
            } catch { }
            return list;
        }

        private List<SelectListItem> GetCashiers()
        {
            List<SelectListItem> list = new List<SelectListItem>();
             try {
                using (var conn = new OracleConnection(_dynamicConnOrion)) {
                    conn.Open();
                    // Query distinct cashiers directly from Users table that have activity in POSXZ or generally all users
                    // Legacy code used MyDll.GetUsers() which implies all users.
                    // But to be helpful, let's only show users who ARE cashiers.
                    using (var cmd = new OracleCommand("SELECT USR_NUMBER, USR_NAME FROM ORION.Sys_Users WHERE USR_NUMBER IN (SELECT DISTINCT XZ_CASHEIR FROM ORION.IN_POSXZ) ORDER BY USR_NAME", conn)) {
                         using (var reader = cmd.ExecuteReader()) {
                            while (reader.Read()) {
                                list.Add(new SelectListItem {
                                    Value = reader["USR_NUMBER"].ToString(),
                                    Text = reader["USR_NAME"].ToString()
                                });
                            }
                        }
                    }
                }
            } catch { }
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
                    
                    // Get time range and cashier for filtering
                    DateTime xzDate = Convert.ToDateTime(xzRow["XZ_DATE"]);
                    
                    // Parse time strings - they might be in format "HH:mm:ss" or DateTime
                    string fromTime = xzRow["XZ_FROMTIME"] is DateTime 
                        ? ((DateTime)xzRow["XZ_FROMTIME"]).ToString("HH:mm:ss")
                        : xzRow["XZ_FROMTIME"].ToString();
                    
                    string toTime = xzRow["XZ_TOTIME"] is DateTime 
                        ? ((DateTime)xzRow["XZ_TOTIME"]).ToString("HH:mm:ss")
                        : xzRow["XZ_TOTIME"].ToString();
                    
                    int cashier = Convert.ToInt32(xzRow["XZ_CASHEIR"]);
                    int posNo = Convert.ToInt32(xzRow["XZ_POSNO"]);

                    // Query Deleted Receipts (from LOG table)
                    string delReceiptFilter = $@"
                        WHERE TRUNC(CURDATETIME) = TO_DATE('{xzDate:dd/MM/yyyy}','dd/MM/yyyy')
                        AND TO_CHAR(CURDATETIME,'HH24:MI:SS') BETWEEN '{fromTime}' AND '{toTime}'
                        AND CASHIERNO = {cashier}";

                    string delItemFilter = $@"
                        WHERE TRUNC(CREATED_DATE) = TO_DATE('{xzDate:dd/MM/yyyy}','dd/MM/yyyy')
                        AND TO_CHAR(CREATED_DATE,'HH24:MI:SS') BETWEEN '{fromTime}' AND '{toTime}'
                        AND USER_NO = {cashier}";

                    decimal delSlipCnt = 0, delSlipTotal = 0, delItemCnt = 0, delItemTotal = 0;

                    using (OracleCommand cmd = new OracleCommand($"SELECT COUNT(*) FROM ORION.IN_POSRECEIPTLOG {delReceiptFilter}", conn))
                    {
                        delSlipCnt = Convert.ToDecimal(cmd.ExecuteScalar() ?? 0);
                    }
                    using (OracleCommand cmd = new OracleCommand($"SELECT NVL(SUM(NETVALUE),0) FROM ORION.IN_POSRECEIPTLOG {delReceiptFilter}", conn))
                    {
                        delSlipTotal = Convert.ToDecimal(cmd.ExecuteScalar() ?? 0);
                    }
                    using (OracleCommand cmd = new OracleCommand($"SELECT COUNT(*) FROM ORION.IN_POSRECEIPTDTL_LOG {delItemFilter}", conn))
                    {
                        delItemCnt = Convert.ToDecimal(cmd.ExecuteScalar() ?? 0);
                    }
                    using (OracleCommand cmd = new OracleCommand($"SELECT NVL(SUM(TOTAL_PRICE),0) FROM ORION.IN_POSRECEIPTDTL_LOG {delItemFilter}", conn))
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
                        AND CASHIERNO = {cashier}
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

                    // Build query using same logic as ReceiptListXZ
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

                    if (posNos != null && posNos.Count > 0)
                    {
                        query.Append($" AND R.XZ_POSNO IN ({string.Join(",", posNos)})");
                    }

                    if (cashierIds != null && cashierIds.Count > 0)
                    {
                        query.Append($" AND R.XZ_CASHEIR IN ({string.Join(",", cashierIds)})");
                    }

                    if (!string.IsNullOrEmpty(receiptNo1) && !string.IsNullOrEmpty(receiptNo2))
                    {
                        query.Append($" AND R.XZ_SERIAL BETWEEN {receiptNo1} AND {receiptNo2}");
                    }
                    else if (!string.IsNullOrEmpty(receiptNo1))
                    {
                        query.Append($" AND R.XZ_SERIAL = {receiptNo1}");
                    }

                    if (!string.IsNullOrEmpty(reportType))
                    {
                        query.Append($" AND R.XZ_TYPE = '{reportType}'");
                    }

                    query.Append(" ORDER BY R.XZ_SERIAL ASC");

                    using (OracleCommand cmd = new OracleCommand(query.ToString(), conn))
                    {
                        cmd.Parameters.Add("startDate", OracleDbType.Date).Value = startDate.Value.Date;
                        cmd.Parameters.Add("endDate", OracleDbType.Date).Value = endDate.Value.Date;

                        using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }

                    // Get Refund Discount (legacy logic)
                    string discountFilter = $@"
                        WHERE CURDATETIME BETWEEN 
                            TO_DATE('{startDate.Value:dd/MM/yyyy} 00:00:00','dd/MM/yyyy HH24:mi:ss') 
                            AND TO_DATE('{endDate.Value:dd/MM/yyyy} 23:59:59','dd/MM/yyyy HH24:mi:ss')";

                    using (OracleCommand cmd = new OracleCommand(
                        $"SELECT SUM(DECODE(RECEIPTTYPE, 2, NVL(DISCOUNTVALUE, 0))) FROM ORION.IN_POSRECEIPT {discountFilter}", conn))
                    {
                        var result = cmd.ExecuteScalar();
                        rfDiscount = result != DBNull.Value ? Convert.ToDecimal(result) : 0;
                    }

                    // Check discount report type setting
                    using (OracleCommand cmd = new OracleCommand("SELECT DISCOUNTREP_TYPE FROM ORION.SYS_SETTINGS", conn))
                    {
                        var discountRepType = cmd.ExecuteScalar();
                        if (discountRepType == null || Convert.ToInt32(discountRepType) != 1)
                        {
                            rfDiscount = 0;
                        }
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
    }
}
