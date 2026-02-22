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
        public async Task<IActionResult> UpdateQuantity(MarketItemQtyViewModel model)
        {
            model.AvailableMarkets = await GetActiveMarketsForDropdown();

            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            try
            {
                var markets = await GetActiveMarkets();
                var market = markets.FirstOrDefault(m => m.Id == model.SelectedMarketId);
                
                if (market == null || string.IsNullOrEmpty(market.Ip))
                {
                    ModelState.AddModelError("", "معلومات السوق غير متوفرة");
                    return View("Index", model);
                }

                string ip = market.Ip.Trim();
                string connStr = $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={ip})(PORT=1521)))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;Connection Timeout=10;";

                using (var conn = new OracleConnection(connStr))
                {
                    await conn.OpenAsync();
                    
                    // First check if item exists
                    string checkSql = "SELECT COUNT(*) FROM ORION.IN_BRANCH_ITEMS WHERE IB_ITEM = :p_item_no AND IB_BranchNO = :p_branch_no";
                    using (var checkCmd = new OracleCommand(checkSql, conn))
                    {
                        checkCmd.Parameters.Add("p_item_no", OracleDbType.Varchar2).Value = model.ItemCode;
                        checkCmd.Parameters.Add("p_branch_no", OracleDbType.Int32).Value = model.SelectedMarketId;
                        
                        var count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                        if (count == 0)
                        {
                            ModelState.AddModelError("", "المادة غير موجودة في هذا السوق");
                            return View("Index", model);
                        }
                    }

                    // Update quantity (assuming IB_ITEMQTY or similar column exists based on the name)
                    // Note: Update logic depends on the specific requirement for "Qty"
                    // If it was meant for something else, this serves as a placeholder for the original controller
                    string updateSql = "UPDATE ORION.IN_BRANCH_ITEMS SET IB_ITEMQTY = :p_qty WHERE IB_ITEM = :p_item_no AND IB_BranchNO = :p_branch_no";
                    using (var cmd = new OracleCommand(updateSql, conn))
                    {
                        cmd.Parameters.Add("p_qty", OracleDbType.Int32).Value = model.NewQuantity;
                        cmd.Parameters.Add("p_item_no", OracleDbType.Varchar2).Value = model.ItemCode;
                        cmd.Parameters.Add("p_branch_no", OracleDbType.Int32).Value = model.SelectedMarketId;

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                TempData["SuccessMessage"] = $"تم تحديث الكمية للمادة {model.ItemCode} بنجاح.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"خطأ في العملية: {ex.Message}");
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