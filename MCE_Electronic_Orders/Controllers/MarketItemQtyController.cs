using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Concurrent;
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
    public class MarketItemQtyController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly UserManager<AppUser> _userManager;

        public MarketItemQtyController(IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _configuration = configuration;
            _userManager = userManager;
        }
        
        public async Task<IActionResult> Index()
        {
            var model = new MarketItemQtyViewModel
            {
                AvailableMarkets = await GetActiveMarketsForDropdown()
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ApplyBoost(MarketItemQtyViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.AvailableMarkets = await GetActiveMarketsForDropdown();
                return View("Index", model);
            }

            model.ItemCode = model.ItemCode?.Trim();

            try
            {
                // 1. Get Market Info (IP)
                var markets = await GetActiveMarkets();
                var market = markets.FirstOrDefault(m => m.Id == model.SelectedMarketId);
                
                if (market == null || string.IsNullOrEmpty(market.Ip))
                {
                    ModelState.AddModelError("", "تعذر العثور على معلومات السوق أو عنوان IP الخاص به");
                    model.AvailableMarkets = await GetActiveMarketsForDropdown();
                    return View("Index", model);
                }

                // 2. Connection String (Always Live using Market IP)
                string ip = market.Ip.Trim();
                // Ensure IP is clean (remove spaces or other chars)
                string marketConnStr = $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={ip})(PORT=1521)))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;Connection Timeout=15;";

                // 3. Update Quantity via Stored Procedure (Direct Call)
                using (var conn = new OracleConnection(marketConnStr))
                {
                    await conn.OpenAsync();

                    using (var cmd = new OracleCommand("ORION.SP_SET_ITEM_MAX_QTY", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("p_item_no", OracleDbType.Varchar2).Value = model.ItemCode;
                        cmd.Parameters.Add("p_branch_no", OracleDbType.Int32).Value = model.SelectedMarketId;
                        cmd.Parameters.Add("p_qty", OracleDbType.Int32).Value = model.NewQuantity;
                        
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                TempData["SuccessMessage"] = $"تم تحديث كمية المادة {model.ItemCode} في سوق {market.Name} إلى {model.NewQuantity} بنجاح.";
                
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"خطأ في العملية: {ex.Message}");
                model.AvailableMarkets = await GetActiveMarketsForDropdown();
                return View("Index", model);
            }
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
                System.Diagnostics.Debug.WriteLine($"Error loading markets via SP: {ex.Message}");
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
