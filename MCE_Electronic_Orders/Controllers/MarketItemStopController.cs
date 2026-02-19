using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models.ViewModels;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Identity;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin,supply_inv")]
    public class MarketItemStopController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly UserManager<AppUser> _userManager;

        public MarketItemStopController(IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _configuration = configuration;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var model = new MarketItemStopViewModel
            {
                AvailableMarkets = await GetActiveMarketsForDropdown()
            };
            return View(model);
        }

        /// <summary>
        /// جلب حالة المادة من الأسواق المختارة
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> GetItemStatus(MarketItemStopViewModel model)
        {
            model.AvailableMarkets = await GetActiveMarketsForDropdown();

            if (string.IsNullOrWhiteSpace(model.ItemCode))
            {
                ModelState.AddModelError("ItemCode", "الرجاء إدخال رقم المادة");
                return View("Index", model);
            }

            if (model.SelectedMarketIds == null || !model.SelectedMarketIds.Any())
            {
                ModelState.AddModelError("SelectedMarketIds", "الرجاء اختيار سوق واحد على الأقل");
                return View("Index", model);
            }

            model.ItemCode = model.ItemCode.Trim();
            var markets = await GetActiveMarkets();

            foreach (var marketId in model.SelectedMarketIds)
            {
                var market = markets.FirstOrDefault(m => m.Id == marketId);
                var statusInfo = new MarketStatusInfo
                {
                    MarketId = marketId,
                    MarketName = market?.Name ?? marketId.ToString(),
                    Success = false
                };

                try
                {
                    string connStr = GetConnectionStringFromIp(market?.Ip);
                    using (var conn = new OracleConnection(connStr))
                    {
                        await conn.OpenAsync();
                        string sql = @"SELECT IB_ITEMSTOP 
                                       FROM ORION.IN_BRANCH_ITEMS 
                                       WHERE IB_ITEM = :p_item_no 
                                       AND IB_BranchNO = :p_branch_no
                                       AND ROWNUM = 1";

                        using (var cmd = new OracleCommand(sql, conn))
                        {
                            cmd.Parameters.Add("p_item_no", OracleDbType.Varchar2).Value = model.ItemCode;
                            cmd.Parameters.Add("p_branch_no", OracleDbType.Int32).Value = marketId;

                            var result = await cmd.ExecuteScalarAsync();
                            if (result != null && result != DBNull.Value)
                            {
                                statusInfo.Status = Convert.ToInt32(result);
                                statusInfo.Success = true;
                            }
                            else
                            {
                                statusInfo.Message = "المادة غير موجودة في هذا السوق";
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    statusInfo.Message = $"خطأ في الاتصال: {ex.Message}";
                }

                model.MarketStatuses.Add(statusInfo);
            }

            model.StatusLoaded = true;
            return View("Index", model);
        }

        /// <summary>
        /// تفعيل أو إيقاف المادة في فرع محدد بشكل صريح (Set Status)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(string itemCode, int marketId, int currentStatus, int? targetStatus = null)
        {
            try
            {
                var markets = await GetActiveMarkets();
                var market = markets.FirstOrDefault(m => m.Id == marketId);
                
                // If targetStatus is provided, use it. Otherwise toggle based on currentStatus.
                int newStatus = targetStatus.HasValue ? targetStatus.Value : (currentStatus == 0 ? 1 : 0);

                string connStr = GetConnectionStringFromIp(market?.Ip);
                using (var conn = new OracleConnection(connStr))
                {
                    await conn.OpenAsync();
                    string sql = @"UPDATE ORION.IN_BRANCH_ITEMS 
                                   SET IB_ITEMSTOP = :p_new_status 
                                   WHERE IB_ITEM = :p_item_no 
                                   AND IB_BranchNO = :p_branch_no";

                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("p_new_status", OracleDbType.Int32).Value = newStatus;
                        cmd.Parameters.Add("p_item_no", OracleDbType.Varchar2).Value = itemCode;
                        cmd.Parameters.Add("p_branch_no", OracleDbType.Int32).Value = marketId;

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, newStatus = newStatus });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ─── Helper Methods ─────────────────────────────────────────────────────────

        private string GetConnectionStringFromIp(string ip)
        {
            if (string.IsNullOrEmpty(ip))
                throw new Exception("IP address is missing");
            
            ip = ip.Trim();
            return $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={ip})(PORT=1521)))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;Connection Timeout=10;";
        }

        private async Task<List<SelectListItem>> GetActiveMarketsForDropdown()
        {
            var markets = await GetActiveMarkets();
            return markets.Select(m => new SelectListItem
            {
                Value = m.Id.ToString(),
                Text = $"{m.Id} - {m.Name}"
            }).ToList();
        }

        private async Task<List<MarketInfo>> GetActiveMarkets()
        {
            var list = new List<MarketInfo>();
            try
            {
                var connString = _configuration.GetConnectionString("DefaultConnection");
                using (var conn = new OracleConnection(connString))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand("COMMDIV.GET_ACTIVE_MARKETS_IP", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new MarketInfo
                                {
                                    Id = reader["MARKET_ID"] != DBNull.Value ? Convert.ToInt32(reader["MARKET_ID"]) : 0,
                                    Name = reader["MARKET_NAME"]?.ToString(),
                                    Ip = reader["IP_ADDRESS"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading markets: {ex.Message}");
            }
            return list;
        }

        private class MarketInfo
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Ip { get; set; }
        }
    }
}
