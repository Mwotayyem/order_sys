using MCE_Electronic_Orders.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    // Model class للبيانات المُعادة من البروسيجر
    public class TalabatSalesItem
    {
        public int BranchNo { get; set; }
        public string MarketName { get; set; }
        public decimal NetValue { get; set; }
        public decimal Refunds { get; set; }
        public decimal PriceAfterRefunds { get; set; }
        public string CustType { get; set; } // نضيفها
        public string SalesType
        {
            get
            {
                return CustType switch
                {
                    "2" => "مبيعات أونلاين",
                    "1" => "مبيعات عادية",
                    _ => "غير محدد"
                };
            }
        }
    
}

    [Authorize(Roles = "aggregate_sales_report,admin")]
    public class TalabatController : MCEController
    {
        private readonly string _connectionString;
        private readonly ILogger<TalabatController> _logger;
        private readonly MarketHelper _marketHelper;

        public TalabatController(IConfiguration configuration, ILogger<TalabatController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
            _marketHelper = new MarketHelper(_connectionString, _logger);
        }

        public async Task<IActionResult> TalabatSales()
        {
            ViewBag.Markets = await _marketHelper.GetMarketsAsync();
            return View(new List<TalabatSalesItem>());
        }

        [HttpPost]
        public async Task<IActionResult> SearchSales(List<int> selectedMarkets, DateTime fromDate, DateTime toDate)
        {
            try
            {
                if (fromDate > toDate)
                {
                    ViewBag.Error = "تاريخ البداية يجب أن يكون أقل من تاريخ النهاية";
                    ViewBag.Markets = await _marketHelper.GetMarketsAsync();
                    return View("TalabatSales", new List<TalabatSalesItem>());
                }

                // التحقق من آخر تحديث للأسواق المحددة
                if (selectedMarkets != null && selectedMarkets.Count > 0)
                {
                    var markets = await _marketHelper.GetMarketsAsync();

                    foreach (var marketId in selectedMarkets)
                    {
                        var lastUpdateDate = await GetLastDataUpdateAsync(marketId);
                        if (lastUpdateDate.HasValue && toDate.Date > lastUpdateDate.Value.Date)
                        {
                            var market = markets?.FirstOrDefault(m => Convert.ToInt32(m.Value) == marketId);
                            var marketName = market?.Text ?? "السوق المحدد";
                            var errorMessage = $"التاريخ المحدد ({toDate:dd/MM/yyyy}) أكبر من آخر تاريخ محدث للبيانات في {marketName} ({lastUpdateDate.Value:dd/MM/yyyy}). يرجى اختيار تاريخ أقل أو مساوي لآخر تحديث.";

                            ViewBag.Error = errorMessage;
                            ViewBag.Markets = markets;
                            ViewBag.SelectedMarkets = selectedMarkets;
                            ViewBag.FromDate = fromDate;
                            ViewBag.ToDate = toDate;
                            return View("TalabatSales", new List<TalabatSalesItem>());
                        }
                    }
                }

                var salesData = await GetSalesDataAsync(selectedMarkets, fromDate, toDate);

                ViewBag.Markets = await _marketHelper.GetMarketsAsync();
                ViewBag.SelectedMarkets = selectedMarkets;
                ViewBag.FromDate = fromDate;
                ViewBag.ToDate = toDate;

                return View("TalabatSales", salesData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching sales data");
                ViewBag.Error = "حدث خطأ أثناء البحث عن البيانات: " + ex.Message;
                ViewBag.Markets = await _marketHelper.GetMarketsAsync();
                return View("TalabatSales", new List<TalabatSalesItem>());
            }
        }

        // إضافة method للتحقق من آخر تحديث
        private async Task<DateTime?> GetLastDataUpdateAsync(int marketId)
        {
            try
            {
                using var connection = new OracleConnection(_connectionString);
                using var command = new OracleCommand("COMMDIV.GET_LAST_DATA_UPDATE", connection);

                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("p_market_id", OracleDbType.Int32).Value = marketId;
                command.Parameters.Add("p_date", OracleDbType.Date).Direction = ParameterDirection.Output;

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                var result = command.Parameters["p_date"].Value;
                return result == DBNull.Value ? null : (DateTime?)((Oracle.ManagedDataAccess.Types.OracleDate)result).Value;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting last data update for market {MarketId}", marketId);
                return null;
            }
        }

        // إضافة method جديدة للتحقق من التواريخ عبر AJAX
        [HttpPost]
        public async Task<IActionResult> ValidateDates(List<int> selectedMarkets, DateTime toDate)
        {
            try
            {
                if (selectedMarkets != null && selectedMarkets.Count > 0)
                {
                    var markets = await _marketHelper.GetMarketsAsync();
                    var errors = new List<string>();

                    foreach (var marketId in selectedMarkets)
                    {
                        var lastUpdateDate = await GetLastDataUpdateAsync(marketId);
                        if (lastUpdateDate.HasValue && toDate.Date > lastUpdateDate.Value.Date)
                        {
                            var market = markets?.FirstOrDefault(m => Convert.ToInt32(m.Value) == marketId);
                            var marketName = market?.Text ?? "السوق المحدد";
                            var errorMessage = $"التاريخ المحدد ({toDate:dd/MM/yyyy}) أكبر من آخر تاريخ محدث للبيانات في {marketName} ({lastUpdateDate.Value:dd/MM/yyyy})";
                            errors.Add(errorMessage);
                        }
                    }

                    if (errors.Any())
                    {
                        return Json(new
                        {
                            success = false,
                            errors = errors,
                            type = "dateValidation"
                        });
                    }
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating dates");
                return Json(new
                {
                    success = false,
                    error = "حدث خطأ أثناء التحقق من التواريخ",
                    type = "error"
                });
            }
        }

        // الكود المُحسن في C#
        // الكود المُحدث للكنترولر
        private async Task<List<TalabatSalesItem>> GetSalesDataAsync(List<int> marketIds, DateTime fromDate, DateTime toDate)
        {
            var salesData = new List<TalabatSalesItem>();
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // تحويل قائمة الأسواق إلى string مفصول بفواصل
                    string branchList = null;
                    if (marketIds != null && marketIds.Count > 0)
                    {
                        branchList = string.Join(",", marketIds);
                    }

                    // استدعاء البروسيجر المُحدث مرة واحدة فقط
                    var data = await ExecuteSalesProc(connection, fromDate, toDate, branchList);
                    salesData.AddRange(data);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing sales procedure");
                throw;
            }
            return salesData;
        }

        // تحديث method ExecuteSalesProc لتستخدم المعامل الجديد
        private async Task<List<TalabatSalesItem>> ExecuteSalesProc(
     OracleConnection connection,
     DateTime fromDate,
     DateTime toDate,
     string branchList)
        {
            var salesData = new List<TalabatSalesItem>();

            using (var command = new OracleCommand("COMMDIV.SP_TALBATSALES_REPORT", connection))
            {
                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.Add("p_from_date", OracleDbType.Date, fromDate, ParameterDirection.Input);
                command.Parameters.Add("p_to_date", OracleDbType.Date, toDate, ParameterDirection.Input);

                if (!string.IsNullOrEmpty(branchList))
                    command.Parameters.Add("p_branch_list", OracleDbType.Varchar2, branchList, ParameterDirection.Input);
                else
                    command.Parameters.Add("p_branch_list", OracleDbType.Varchar2, DBNull.Value, ParameterDirection.Input);

                command.Parameters.Add("p_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var item = new TalabatSalesItem
                        {
                            BranchNo = reader.IsDBNull(reader.GetOrdinal("BRANCHNO")) ? 0 : reader.GetInt32(reader.GetOrdinal("BRANCHNO")),
                            MarketName = reader.IsDBNull(reader.GetOrdinal("MARKET_NAME")) ? "" : reader.GetString(reader.GetOrdinal("MARKET_NAME")),
                            NetValue = reader.IsDBNull(reader.GetOrdinal("NETVALUE")) ? 0m : reader.GetDecimal(reader.GetOrdinal("NETVALUE")),
                            Refunds = reader.IsDBNull(reader.GetOrdinal("REFUNDS")) ? 0m : reader.GetDecimal(reader.GetOrdinal("REFUNDS")),
                            PriceAfterRefunds = reader.IsDBNull(reader.GetOrdinal("PRICE_AFTER_REFUNDS")) ? 0m : reader.GetDecimal(reader.GetOrdinal("PRICE_AFTER_REFUNDS")),
                            CustType = reader.IsDBNull(reader.GetOrdinal("CUSTTYPE")) ? "" : reader.GetString(reader.GetOrdinal("CUSTTYPE"))
                        };
                        salesData.Add(item);
                    }
                }
            }

            return salesData;
        }

        [HttpGet]
        public async Task<IActionResult> GetMarketsJson()
        {
            try
            {
                var markets = await _marketHelper.GetMarketsAsync();
                return Json(markets);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting markets JSON");
                return Json(new { error = "خطأ في جلب الأسواق" });
            }
        }
    }
}