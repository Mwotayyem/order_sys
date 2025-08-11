using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    // Model class للبيانات المُعادة من البروسيجر
    public class TalabatSalesItem
    {
        public int BranchNo { get; set; }
        public string MarketName { get; set; }
        public string ItemNo { get; set; }
        public string ItemShortName { get; set; }
        public decimal ItemPrice { get; set; }
        public decimal NetQty { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class TalabatController : Controller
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

        private async Task<List<TalabatSalesItem>> GetSalesDataAsync(List<int> marketIds, DateTime fromDate, DateTime toDate)
        {
            var salesData = new List<TalabatSalesItem>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // إذا تم اختيار أسواق معينة، نقوم بالبحث لكل سوق منفصلاً
                    // إذا لم يتم اختيار أي سوق، نبحث في جميع الأسواق (NULL)
                    if (marketIds != null && marketIds.Count > 0)
                    {
                        foreach (var marketId in marketIds)
                        {
                            var data = await ExecuteSalesProc(connection, fromDate, toDate, marketId);
                            salesData.AddRange(data);
                        }
                    }
                    else
                    {
                        // البحث في جميع الأسواق
                        var data = await ExecuteSalesProc(connection, fromDate, toDate, null);
                        salesData.AddRange(data);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing sales procedure");
                throw;
            }

            return salesData;
        }

        private async Task<List<TalabatSalesItem>> ExecuteSalesProc(OracleConnection connection, DateTime fromDate, DateTime toDate, int? branchNo)
        {
            var salesData = new List<TalabatSalesItem>();

            using (var command = new OracleCommand("COMMDIV.SP_TALBATSALES_REPORT", connection))
            {
                command.CommandType = CommandType.StoredProcedure;

                // إضافة المعاملات حسب البروسيجر
                command.Parameters.Add("p_from_date", OracleDbType.Date, fromDate, ParameterDirection.Input);
                command.Parameters.Add("p_to_date", OracleDbType.Date, toDate, ParameterDirection.Input);

                if (branchNo.HasValue)
                    command.Parameters.Add("p_branch_no", OracleDbType.Int32, branchNo.Value, ParameterDirection.Input);
                else
                    command.Parameters.Add("p_branch_no", OracleDbType.Int32, DBNull.Value, ParameterDirection.Input);

                command.Parameters.Add("p_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var item = new TalabatSalesItem
                        {
                            BranchNo = reader.IsDBNull("BRANCHNO") ? 0 : reader.GetInt32("BRANCHNO"),
                            MarketName = reader.IsDBNull("MARKET_NAME") ? "" : reader.GetString("MARKET_NAME"),
                            ItemNo = reader.IsDBNull("ITEMNO") ? "" : reader.GetString("ITEMNO"),
                            ItemShortName = reader.IsDBNull("ITEMSHORTNAME") ? "" : reader.GetString("ITEMSHORTNAME"),
                            ItemPrice = reader.IsDBNull("ITEMPRICE") ? 0m : reader.GetDecimal("ITEMPRICE"),
                            NetQty = reader.IsDBNull("NETQTY") ? 0m : reader.GetDecimal("NETQTY")
                        };

                        // حساب إجمالي القيمة
                        item.TotalAmount = item.ItemPrice * item.NetQty;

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