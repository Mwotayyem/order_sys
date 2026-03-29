using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]
    public class DashboardController : Controller
    {
        private readonly string _connectionString;

        public DashboardController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public IActionResult Index()
        {
            ViewData["Title"] = "لوحة التحكم";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Overview(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var from = fromDate ?? DateTime.Today.AddDays(-30);
                var to = toDate ?? DateTime.Today;

                var dto = new DashboardOverviewDto
                {
                    FromDate = from,
                    ToDate = to,
                    ReceiptStatusCounts = new List<NamedValue>(),
                    InvoiceDocTypeCounts = new List<NamedValue>(),
                    TopCompaniesByInvoices = new List<CompanyValue>(),
                    TotalReceipts = 0,
                    TotalInvoices = 0,
                    TotalCompanies = 0,
                    TotalItems = 0,
                    TotalReceiptValue = 0,
                    TotalInvoiceValue = 0
                };

                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                // 1) Receipts by status (RECIPT_FLAG) + total count
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
SELECT 
  CASE 
    WHEN m.RECIPT_FLAG = 1 THEN 'وصل'
    WHEN m.RECIPT_FLAG = 2 THEN 'محول لفاتورة'
    WHEN m.RECIPT_FLAG = 3 THEN 'محذوف'
    ELSE 'غير معروف'
  END AS STATUS_NAME,
  COUNT(*) AS CNT
FROM BRANCHES.RECIPTS_MASTER m
WHERE m.ENT_DATE >= :p_fromDate
  AND m.ENT_DATE <  :p_toDatePlus1
GROUP BY m.RECIPT_FLAG
ORDER BY m.RECIPT_FLAG";
                    cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = from.Date;
                    cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);

                    await using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        var cnt = SafeInt(reader["CNT"]);
                        dto.ReceiptStatusCounts.Add(new NamedValue
                        {
                            Name = reader["STATUS_NAME"]?.ToString(),
                            Value = cnt
                        });
                        dto.TotalReceipts += cnt;
                    }
                }

                // 2) Invoices by doc type (HIS_DOCID) + total count
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
SELECT 
  HIS_DOCID,
  COUNT(*) AS CNT
FROM ARMYINV.HIST_MASTER
WHERE HIS_ENTER_DATE >= :p_fromDate
  AND HIS_ENTER_DATE <  :p_toDatePlus1
GROUP BY HIS_DOCID
ORDER BY CNT DESC";
                    cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = from.Date;
                    cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);

                    await using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        var docId = reader["HIS_DOCID"]?.ToString();
                        var cnt = SafeInt(reader["CNT"]);
                        dto.InvoiceDocTypeCounts.Add(new NamedValue
                        {
                            Name = MapDocId(docId),
                            Value = cnt
                        });
                        dto.TotalInvoices += cnt;
                    }
                }

                // 3) Top companies by invoice total
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
SELECT *
FROM (
    SELECT 
      hm.HIS_SUPPLIER AS COMP_CODE,
      COALESCE(c.COMP_NAME, 'شركة رقم ' || TO_CHAR(hm.HIS_SUPPLIER)) AS COMP_NAME,
      SUM(NVL(ht.HIS_TOT_PRICE, 0)) AS TOTAL_VALUE
    FROM ARMYINV.HIST_MASTER hm
    JOIN ARMYINV.HIST_TRAN ht ON ht.HIS_VOUCHER = hm.HIS_VOUCHER AND ht.HIS_UNIT = hm.HIS_UNIT
    LEFT JOIN COMMDIV.COMPANIES c 
      ON LTRIM(TO_CHAR(c.COMP_CODE), '0') = LTRIM(TO_CHAR(hm.HIS_SUPPLIER), '0')
    WHERE hm.HIS_ENTER_DATE >= :p_fromDate
      AND hm.HIS_ENTER_DATE <  :p_toDatePlus1
    GROUP BY hm.HIS_SUPPLIER, COALESCE(c.COMP_NAME, 'شركة رقم ' || TO_CHAR(hm.HIS_SUPPLIER))
    ORDER BY TOTAL_VALUE DESC
)
WHERE ROWNUM <= 10";
                    cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = from.Date;
                    cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);

                    await using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        dto.TopCompaniesByInvoices.Add(new CompanyValue
                        {
                            CompanyCode = reader["COMP_CODE"]?.ToString(),
                            CompanyName = reader["COMP_NAME"]?.ToString(),
                            Value = SafeDecimal(reader["TOTAL_VALUE"])
                        });
                    }
                }

                // 4) Total receipt value
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
SELECT NVL(SUM(d.ITEM_QTY * d.ITEM_SALE_PRICE), 0) AS TOTAL_VAL
FROM BRANCHES.RECIPTS_DTL d
INNER JOIN BRANCHES.RECIPTS_MASTER m ON d.RECIPT_NO = m.RECIPT_NO
WHERE m.ENT_DATE >= :p_fromDate
  AND m.ENT_DATE <  :p_toDatePlus1
  AND NVL(m.RECIPT_FLAG, 0) <> 3";
                    cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = from.Date;
                    cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);
                    var result = await cmd.ExecuteScalarAsync();
                    dto.TotalReceiptValue = SafeDecimal(result);
                }

                // 5) Total invoice value
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
SELECT NVL(SUM(ht.HIS_TOT_PRICE), 0) AS TOTAL_VAL
FROM ARMYINV.HIST_MASTER hm
JOIN ARMYINV.HIST_TRAN ht ON ht.HIS_VOUCHER = hm.HIS_VOUCHER AND ht.HIS_UNIT = hm.HIS_UNIT
WHERE hm.HIS_ENTER_DATE >= :p_fromDate
  AND hm.HIS_ENTER_DATE <  :p_toDatePlus1";
                    cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = from.Date;
                    cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);
                    var result = await cmd.ExecuteScalarAsync();
                    dto.TotalInvoiceValue = SafeDecimal(result);
                }

                // 6) Distinct companies count
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
SELECT COUNT(DISTINCT hm.HIS_SUPPLIER) AS CNT
FROM ARMYINV.HIST_MASTER hm
WHERE hm.HIS_ENTER_DATE >= :p_fromDate
  AND hm.HIS_ENTER_DATE <  :p_toDatePlus1";
                    cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = from.Date;
                    cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);
                    var result = await cmd.ExecuteScalarAsync();
                    dto.TotalCompanies = SafeInt(result);
                }

                // 7) Distinct items count
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
SELECT COUNT(DISTINCT d.ITEM_CODE) AS CNT
FROM BRANCHES.RECIPTS_DTL d
INNER JOIN BRANCHES.RECIPTS_MASTER m ON d.RECIPT_NO = m.RECIPT_NO
WHERE m.ENT_DATE >= :p_fromDate
  AND m.ENT_DATE <  :p_toDatePlus1
  AND NVL(m.RECIPT_FLAG, 0) <> 3";
                    cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = from.Date;
                    cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);
                    var result = await cmd.ExecuteScalarAsync();
                    dto.TotalItems = SafeInt(result);
                }

                return Json(dto);
            }
            catch (OracleException oex)
            {
                return StatusCode(500, new
                {
                    error = "ORACLE_ERROR",
                    code = oex.Number,
                    message = oex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "SERVER_ERROR",
                    message = ex.Message
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> ReceiptTrend(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var from = fromDate ?? DateTime.Today.AddDays(-30);
                var to = toDate ?? DateTime.Today;
                var points = new List<DateValue>();

                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = conn.CreateCommand();
                cmd.BindByName = true;
                cmd.CommandText = @"
SELECT 
  TRUNC(m.ENT_DATE) AS THE_DAY,
  COUNT(*) AS CNT
FROM BRANCHES.RECIPTS_MASTER m
WHERE m.ENT_DATE >= :p_fromDate
  AND m.ENT_DATE <  :p_toDatePlus1
  AND NVL(m.RECIPT_FLAG, 0) <> 3
GROUP BY TRUNC(m.ENT_DATE)
ORDER BY THE_DAY";
                cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = from.Date;
                cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    points.Add(new DateValue
                    {
                        Date = SafeDate(reader["THE_DAY"])?.ToString("yyyy-MM-dd"),
                        Value = SafeInt(reader["CNT"])
                    });
                }

                return Json(points);
            }
            catch (OracleException oex)
            {
                return StatusCode(500, new { error = "ORACLE_ERROR", code = oex.Number, message = oex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "SERVER_ERROR", message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> MonthlyTrend(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var from = fromDate ?? DateTime.Today.AddMonths(-12);
                var to = toDate ?? DateTime.Today;
                var points = new List<MonthlyTrendItem>();

                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = conn.CreateCommand();
                cmd.BindByName = true;
                cmd.CommandText = @"
SELECT 
  TO_CHAR(TRUNC(hm.HIS_ENTER_DATE, 'MM'), 'YYYY-MM') AS THE_MONTH,
  COUNT(DISTINCT hm.HIS_VOUCHER || '-' || hm.HIS_UNIT) AS INV_COUNT,
  ROUND(NVL(SUM(ht.HIS_TOT_PRICE), 0), 4) AS TOTAL_VALUE
FROM ARMYINV.HIST_MASTER hm
JOIN ARMYINV.HIST_TRAN ht ON ht.HIS_VOUCHER = hm.HIS_VOUCHER AND ht.HIS_UNIT = hm.HIS_UNIT
WHERE hm.HIS_ENTER_DATE >= :p_fromDate
  AND hm.HIS_ENTER_DATE <  :p_toDatePlus1
GROUP BY TRUNC(hm.HIS_ENTER_DATE, 'MM')
ORDER BY THE_MONTH";
                cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = from.Date;
                cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    points.Add(new MonthlyTrendItem
                    {
                        Month = reader["THE_MONTH"]?.ToString(),
                        Count = SafeInt(reader["INV_COUNT"]),
                        TotalValue = SafeDecimal(reader["TOTAL_VALUE"])
                    });
                }

                return Json(points);
            }
            catch (OracleException oex)
            {
                return StatusCode(500, new { error = "ORACLE_ERROR", code = oex.Number, message = oex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "SERVER_ERROR", message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> TopItems(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var from = fromDate ?? DateTime.Today.AddDays(-30);
                var to = toDate ?? DateTime.Today;
                var items = new List<TopItemDto>();

                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = conn.CreateCommand();
                cmd.BindByName = true;
                cmd.CommandText = @"
SELECT * FROM (
    SELECT 
      d.ITEM_CODE,
      MAX(ARMYGEN.GETDESC1(100, d.ITEM_CODE)) AS ITEM_NAME,
      ROUND(NVL(SUM(d.ITEM_QTY), 0), 4) AS TOTAL_QTY,
      ROUND(NVL(AVG(d.ITEM_SALE_PRICE), 0), 4) AS AVG_PRICE,
      ROUND(NVL(SUM(d.ITEM_QTY * d.ITEM_SALE_PRICE), 0), 4) AS TOTAL_VALUE
    FROM BRANCHES.RECIPTS_DTL d
    INNER JOIN BRANCHES.RECIPTS_MASTER m ON d.RECIPT_NO = m.RECIPT_NO
    WHERE m.ENT_DATE >= :p_fromDate
      AND m.ENT_DATE <  :p_toDatePlus1
      AND NVL(m.RECIPT_FLAG, 0) <> 3
    GROUP BY d.ITEM_CODE
    ORDER BY TOTAL_QTY DESC
)
WHERE ROWNUM <= 10";
                cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = from.Date;
                cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);

                await using var reader = await cmd.ExecuteReaderAsync();
                
                // Read by index to avoid mapping issues
                int idxItemCode = reader.GetOrdinal("ITEM_CODE");
                int idxItemName = reader.GetOrdinal("ITEM_NAME");
                int idxQty = reader.GetOrdinal("TOTAL_QTY");
                int idxPrice = reader.GetOrdinal("AVG_PRICE");
                int idxVal = reader.GetOrdinal("TOTAL_VALUE");

                while (await reader.ReadAsync())
                {
                    items.Add(new TopItemDto
                    {
                        ItemCode = reader.IsDBNull(idxItemCode) ? "" : reader.GetValue(idxItemCode).ToString(),
                        ItemName = reader.IsDBNull(idxItemName) ? "" : reader.GetValue(idxItemName).ToString(),
                        TotalQty = SafeDecimal(reader.GetValue(idxQty)),
                        AvgPrice = SafeDecimal(reader.GetValue(idxPrice)),
                        TotalValue = SafeDecimal(reader.GetValue(idxVal))
                    });
                }

                return Json(items);
            }
            catch (OracleException oex)
            {
                return StatusCode(500, new { error = "ORACLE_ERROR", code = oex.Number, message = oex.ToString() });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "SERVER_ERROR", message = ex.ToString() });
            }
        }

        [HttpGet]
        public async Task<IActionResult> RecentReceipts(int count = 8)
        {
            try
            {
                var items = new List<RecentReceiptDto>();

                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = conn.CreateCommand();
                cmd.BindByName = true;
                cmd.CommandText = @"
SELECT * FROM (
    SELECT 
      rm.RECIPT_NO,
      rm.SUPPLIER_NO,
      COALESCE(c.COMP_NAME, 'شركة رقم ' || TO_CHAR(rm.SUPPLIER_NO)) AS COMP_NAME,
      rm.ENT_DATE,
      rm.RECIPT_FLAG,
      rm.STORE,
      NVL((SELECT SUM(d.ITEM_QTY * d.ITEM_SALE_PRICE) FROM BRANCHES.RECIPTS_DTL d WHERE d.RECIPT_NO = rm.RECIPT_NO), 0) AS TOTAL_VALUE,
      NVL((SELECT COUNT(*) FROM BRANCHES.RECIPTS_DTL d WHERE d.RECIPT_NO = rm.RECIPT_NO), 0) AS ITEM_COUNT
    FROM BRANCHES.RECIPTS_MASTER rm
    LEFT JOIN COMMDIV.COMPANIES c 
      ON LTRIM(TO_CHAR(c.COMP_CODE), '0') = LTRIM(TO_CHAR(rm.SUPPLIER_NO), '0')
    WHERE NVL(rm.RECIPT_FLAG, 0) <> 3
    ORDER BY rm.ENT_DATE DESC, rm.RECIPT_NO DESC
)
WHERE ROWNUM <= :p_count";
                cmd.Parameters.Add("p_count", OracleDbType.Int32).Value = Math.Min(count, 20);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    items.Add(new RecentReceiptDto
                    {
                        ReceiptNo = reader["RECIPT_NO"]?.ToString(),
                        SupplierNo = reader["SUPPLIER_NO"]?.ToString(),
                        CompanyName = reader["COMP_NAME"]?.ToString(),
                        EntDate = SafeDate(reader["ENT_DATE"])?.ToString("yyyy-MM-dd"),
                        Flag = SafeInt(reader["RECIPT_FLAG"]),
                        FlagName = MapReceiptFlag(SafeInt(reader["RECIPT_FLAG"])),
                        Store = reader["STORE"]?.ToString(),
                        TotalValue = SafeDecimal(reader["TOTAL_VALUE"]),
                        ItemCount = SafeInt(reader["ITEM_COUNT"])
                    });
                }

                return Json(items);
            }
            catch (OracleException oex)
            {
                return StatusCode(500, new { error = "ORACLE_ERROR", code = oex.Number, message = oex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "SERVER_ERROR", message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> RecentInvoices(int count = 8)
        {
            try
            {
                var items = new List<RecentInvoiceDto>();

                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = conn.CreateCommand();
                cmd.BindByName = true;
                cmd.CommandText = @"
SELECT * FROM (
    SELECT 
      hm.HIS_VOUCHER,
      hm.HIS_SUPPLIER,
      COALESCE(c.COMP_NAME, 'شركة رقم ' || TO_CHAR(hm.HIS_SUPPLIER)) AS COMP_NAME,
      hm.HIS_ENTER_DATE,
      hm.HIS_DOCID,
      hm.HIS_STORE,
      ARMYGEN.GETDESC1(120, hm.HIS_UNIT) AS MARKET_NAME,
      NVL((SELECT SUM(ht.HIS_TOT_PRICE) FROM ARMYINV.HIST_TRAN ht WHERE ht.HIS_VOUCHER = hm.HIS_VOUCHER AND ht.HIS_UNIT = hm.HIS_UNIT), 0) AS TOTAL_VALUE,
      NVL((SELECT COUNT(*) FROM ARMYINV.HIST_TRAN ht WHERE ht.HIS_VOUCHER = hm.HIS_VOUCHER AND ht.HIS_UNIT = hm.HIS_UNIT), 0) AS ITEM_COUNT
    FROM ARMYINV.HIST_MASTER hm
    LEFT JOIN COMMDIV.COMPANIES c 
      ON LTRIM(TO_CHAR(c.COMP_CODE), '0') = LTRIM(TO_CHAR(hm.HIS_SUPPLIER), '0')
    ORDER BY hm.HIS_ENTER_DATE DESC, hm.HIS_VOUCHER DESC
)
WHERE ROWNUM <= :p_count";
                cmd.Parameters.Add("p_count", OracleDbType.Int32).Value = Math.Min(count, 20);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var docId = reader["HIS_DOCID"]?.ToString();
                    items.Add(new RecentInvoiceDto
                    {
                        VoucherNo = reader["HIS_VOUCHER"]?.ToString(),
                        SupplierNo = reader["HIS_SUPPLIER"]?.ToString(),
                        CompanyName = reader["COMP_NAME"]?.ToString(),
                        EntDate = SafeDate(reader["HIS_ENTER_DATE"])?.ToString("yyyy-MM-dd"),
                        DocType = MapDocId(docId),
                        DocTypeCode = docId,
                        Store = reader["HIS_STORE"]?.ToString(),
                        MarketName = reader["MARKET_NAME"]?.ToString(),
                        TotalValue = SafeDecimal(reader["TOTAL_VALUE"]),
                        ItemCount = SafeInt(reader["ITEM_COUNT"])
                    });
                }

                return Json(items);
            }
            catch (OracleException oex)
            {
                return StatusCode(500, new { error = "ORACLE_ERROR", code = oex.Number, message = oex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "SERVER_ERROR", message = ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  TopMarkets — أكثر الأسواق نشاطاً (فواتير + وصولات)
        // ─────────────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> TopMarkets(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var from = fromDate ?? DateTime.Today.AddDays(-30);
                var to   = toDate   ?? DateTime.Today;

                var result = new TopMarketsDto
                {
                    ByInvoices  = new List<MarketStat>(),
                    ByReceipts  = new List<MarketStat>(),
                };

                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                // ── 1) أكثر الأسواق من حيث الفواتير (HIST_MASTER.HIS_UNIT) ──────
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
SELECT *
FROM (
    SELECT
        hm.HIS_UNIT                                         AS MARKET_CODE,
        NVL(ARMYGEN.GETDESC1(120, hm.HIS_UNIT), 
            'سوق ' || TO_CHAR(hm.HIS_UNIT))                AS MARKET_NAME,
        COUNT(DISTINCT hm.HIS_VOUCHER)                      AS INV_COUNT,
        ROUND(NVL(SUM(ht.HIS_TOT_PRICE), 0), 2)            AS TOTAL_VALUE
    FROM ARMYINV.HIST_MASTER hm
    LEFT JOIN ARMYINV.HIST_TRAN ht
           ON ht.HIS_VOUCHER = hm.HIS_VOUCHER
          AND ht.HIS_UNIT    = hm.HIS_UNIT
    WHERE hm.HIS_ENTER_DATE >= :p_fromDate
      AND hm.HIS_ENTER_DATE <  :p_toDatePlus1
    GROUP BY hm.HIS_UNIT
    ORDER BY INV_COUNT DESC
)
WHERE ROWNUM <= 10";
                    cmd.Parameters.Add("p_fromDate",    OracleDbType.Date).Value = from.Date;
                    cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);

                    await using var rdr = await cmd.ExecuteReaderAsync();
                    while (await rdr.ReadAsync())
                    {
                        result.ByInvoices.Add(new MarketStat
                        {
                            MarketCode  = rdr["MARKET_CODE"]?.ToString(),
                            MarketName  = rdr["MARKET_NAME"]?.ToString(),
                            Count       = SafeInt(rdr["INV_COUNT"]),
                            TotalValue  = SafeDecimal(rdr["TOTAL_VALUE"]),
                        });
                    }
                }

                // ── 2) أكثر الأسواق من حيث الوصولات  ──────────────────────────
                //    رقم السوق مضمّن في RECIPT_NO:  YY-MMM-SSSSSS
                //    نستخرجه بـ SUBSTR + INSTR
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
SELECT *
FROM (
    SELECT
        MARKET_CODE,
        NVL(ARMYGEN.GETDESC1(120, MARKET_CODE),
            'سوق رقم ' || TO_CHAR(MARKET_CODE))            AS MARKET_NAME,
        SUM(REC_COUNT)                                      AS REC_COUNT,
        ROUND(SUM(TOTAL_VALUE), 2)                         AS TOTAL_VALUE
    FROM (
        SELECT
            TO_NUMBER(
                SUBSTR(rm.RECIPT_NO,
                       INSTR(rm.RECIPT_NO,'-') + 1,
                       INSTR(rm.RECIPT_NO,'-',1,2) - INSTR(rm.RECIPT_NO,'-') - 1)
            )                                               AS MARKET_CODE,
            COUNT(*)                                        AS REC_COUNT,
            ROUND(NVL(SUM(d.ITEM_QTY * d.ITEM_SALE_PRICE),0),2) AS TOTAL_VALUE
        FROM BRANCHES.RECIPTS_MASTER rm
        LEFT JOIN BRANCHES.RECIPTS_DTL d ON d.RECIPT_NO = rm.RECIPT_NO
        WHERE rm.ENT_DATE >= :p_fromDate
          AND rm.ENT_DATE <  :p_toDatePlus1
          AND NVL(rm.RECIPT_FLAG, 0) <> 3
        GROUP BY
            TO_NUMBER(
                SUBSTR(rm.RECIPT_NO,
                       INSTR(rm.RECIPT_NO,'-') + 1,
                       INSTR(rm.RECIPT_NO,'-',1,2) - INSTR(rm.RECIPT_NO,'-') - 1)
            )
    ) INNER_Q
    GROUP BY MARKET_CODE
    ORDER BY REC_COUNT DESC
)
WHERE ROWNUM <= 10";
                    cmd.Parameters.Add("p_fromDate",    OracleDbType.Date).Value = from.Date;
                    cmd.Parameters.Add("p_toDatePlus1", OracleDbType.Date).Value = to.Date.AddDays(1);

                    await using var rdr = await cmd.ExecuteReaderAsync();
                    while (await rdr.ReadAsync())
                    {
                        result.ByReceipts.Add(new MarketStat
                        {
                            MarketCode = rdr["MARKET_CODE"]?.ToString(),
                            MarketName = rdr["MARKET_NAME"]?.ToString(),
                            Count      = SafeInt(rdr["REC_COUNT"]),
                            TotalValue = SafeDecimal(rdr["TOTAL_VALUE"]),
                        });
                    }
                }

                return Json(result);
            }
            catch (OracleException oex)
            {
                return StatusCode(500, new { error = "ORACLE_ERROR", code = oex.Number, message = oex.ToString() });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "SERVER_ERROR", message = ex.ToString() });
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  ExpiryAlert — مواد قريبة الانتهاء (خلال 60 يوم)
        // ─────────────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> ExpiryAlert(int days = 60)
        {
            try
            {
                var items = new List<ExpiryItemDto>();

                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = conn.CreateCommand();
                cmd.BindByName = true;
                cmd.CommandText = @"
SELECT *
FROM (
    SELECT
        d.ITEM_CODE,
        NVL(ARMYGEN.GETDESC1(100, d.ITEM_CODE), 'مادة ' || d.ITEM_CODE) AS ITEM_NAME,
        d.MSS_EXDATE                                        AS EXPIRY_DATE,
        ROUND(d.MSS_EXDATE - SYSDATE)                      AS DAYS_LEFT,
        ROUND(NVL(SUM(d.ITEM_QTY), 0), 2)                  AS TOTAL_QTY,
        ROUND(NVL(SUM(d.ITEM_QTY * d.ITEM_SALE_PRICE),0),2) AS TOTAL_VALUE,
        rm.STORE
    FROM BRANCHES.RECIPTS_DTL d
    INNER JOIN BRANCHES.RECIPTS_MASTER rm ON d.RECIPT_NO = rm.RECIPT_NO
    WHERE d.MSS_EXDATE IS NOT NULL
      AND d.MSS_EXDATE > SYSDATE
      AND d.MSS_EXDATE <= SYSDATE + :p_days
      AND NVL(rm.RECIPT_FLAG, 0) = 1
    GROUP BY d.ITEM_CODE, d.MSS_EXDATE, rm.STORE
    ORDER BY d.MSS_EXDATE ASC
)
WHERE ROWNUM <= 20";
                cmd.Parameters.Add("p_days", OracleDbType.Int32).Value = Math.Clamp(days, 1, 365);

                await using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    items.Add(new ExpiryItemDto
                    {
                        ItemCode   = rdr["ITEM_CODE"]?.ToString(),
                        ItemName   = rdr["ITEM_NAME"]?.ToString(),
                        ExpiryDate = SafeDate(rdr["EXPIRY_DATE"])?.ToString("yyyy-MM-dd"),
                        DaysLeft   = SafeInt(rdr["DAYS_LEFT"]),
                        TotalQty   = SafeDecimal(rdr["TOTAL_QTY"]),
                        TotalValue = SafeDecimal(rdr["TOTAL_VALUE"]),
                        Store      = rdr["STORE"]?.ToString(),
                    });
                }

                return Json(items);
            }
            catch (OracleException oex)
            {
                return StatusCode(500, new { error = "ORACLE_ERROR", code = oex.Number, message = oex.ToString() });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "SERVER_ERROR", message = ex.ToString() });
            }
        }

        // ── Helpers ──────────────────────────────────────────────────
        private static int SafeInt(object value)
        {
            if (value == null || value == DBNull.Value) return 0;
            // Oracle returns OracleDecimal which can't be directly cast
            var str = value.ToString();
            if (string.IsNullOrWhiteSpace(str)) return 0;
            if (decimal.TryParse(str, out var d)) return (int)d;
            return 0;
        }

        private static decimal SafeDecimal(object value)
        {
            if (value == null || value == DBNull.Value) return 0;
            var str = value.ToString();
            if (string.IsNullOrWhiteSpace(str)) return 0;
            if (decimal.TryParse(str, out var d)) return d;
            return 0;
        }

        private static DateTime? SafeDate(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            if (value is DateTime dt) return dt;
            var str = value.ToString();
            if (string.IsNullOrWhiteSpace(str)) return null;
            if (DateTime.TryParse(str, out var parsed)) return parsed;
            return null;
        }

        private static string MapDocId(string docId)
        {
            return docId switch
            {
                "G1A" => "فاتورة صرف",
                "G1G" => "فاتورة صرف وهمي",
                "F1" => "فاتورة مرتجع",
                "H1" => "فاتورة تدوير",
                "H2" => "فاتورة تدوير أسواق",
                "H3" => "فاتورة تدوير مستودعات",
                null or "" => "غير محدد",
                _ => docId
            };
        }

        private static string MapReceiptFlag(int flag)
        {
            return flag switch
            {
                1 => "وصل",
                2 => "محول لفاتورة",
                3 => "محذوف",
                _ => "غير معروف"
            };
        }

        // ── DTOs ──────────────────────────────────────────────────────
        private sealed class DashboardOverviewDto
        {
            public DateTime FromDate { get; set; }
            public DateTime ToDate { get; set; }
            public int TotalReceipts { get; set; }
            public int TotalInvoices { get; set; }
            public int TotalCompanies { get; set; }
            public int TotalItems { get; set; }
            public decimal TotalReceiptValue { get; set; }
            public decimal TotalInvoiceValue { get; set; }
            public List<NamedValue> ReceiptStatusCounts { get; set; }
            public List<NamedValue> InvoiceDocTypeCounts { get; set; }
            public List<CompanyValue> TopCompaniesByInvoices { get; set; }
        }

        private sealed class NamedValue
        {
            public string Name { get; set; }
            public int Value { get; set; }
        }

        private sealed class CompanyValue
        {
            public string CompanyCode { get; set; }
            public string CompanyName { get; set; }
            public decimal Value { get; set; }
        }

        private sealed class DateValue
        {
            public string Date { get; set; }
            public int Value { get; set; }
        }

        private sealed class MonthlyTrendItem
        {
            public string Month { get; set; }
            public int Count { get; set; }
            public decimal TotalValue { get; set; }
        }

        private sealed class TopItemDto
        {
            public string ItemCode { get; set; }
            public string ItemName { get; set; }
            public decimal TotalQty { get; set; }
            public decimal AvgPrice { get; set; }
            public decimal TotalValue { get; set; }
        }

        private sealed class RecentReceiptDto
        {
            public string ReceiptNo { get; set; }
            public string SupplierNo { get; set; }
            public string CompanyName { get; set; }
            public string EntDate { get; set; }
            public int Flag { get; set; }
            public string FlagName { get; set; }
            public string Store { get; set; }
            public decimal TotalValue { get; set; }
            public int ItemCount { get; set; }
        }

        private sealed class RecentInvoiceDto
        {
            public string VoucherNo { get; set; }
            public string SupplierNo { get; set; }
            public string CompanyName { get; set; }
            public string EntDate { get; set; }
            public string DocType { get; set; }
            public string DocTypeCode { get; set; }
            public string Store { get; set; }
            public string MarketName { get; set; }
            public decimal TotalValue { get; set; }
            public int ItemCount { get; set; }
        }

        private sealed class MarketStat
        {
            public string  MarketCode  { get; set; }
            public string  MarketName  { get; set; }
            public int     Count       { get; set; }
            public decimal TotalValue  { get; set; }
        }

        private sealed class TopMarketsDto
        {
            public List<MarketStat> ByInvoices  { get; set; }
            public List<MarketStat> ByReceipts  { get; set; }
        }

        private sealed class ExpiryItemDto
        {
            public string  ItemCode   { get; set; }
            public string  ItemName   { get; set; }
            public string  ExpiryDate { get; set; }
            public int     DaysLeft   { get; set; }
            public decimal TotalQty   { get; set; }
            public decimal TotalValue { get; set; }
            public string  Store      { get; set; }
        }
    }
}
