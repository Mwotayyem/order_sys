using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.AspNetCore.Identity;
using MCE_Electronic_Orders.Models;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class PosController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly UserManager<AppUser> _userManager;

        public PosController(IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _configuration = configuration;
            _userManager = userManager;
        }

        private class MarketInfo
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Ip { get; set; }
        }

        // Get Central Connection String
        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection1");
        }

        public async Task<IActionResult> Index(string searchTerm)
        {
            // Initial load - fetch data using the logic
            var posList = await GetPosData(searchTerm);
            ViewBag.SearchTerm = searchTerm;
            return View(posList);
        }

        [HttpGet]
        public async Task<IActionResult> SearchPos(string searchTerm)
        {
            // AJAX search
            var posList = await GetPosData(searchTerm);
            return PartialView("_PosListPartial", posList);
        }

        private async Task<List<PosViewModel>> GetPosData(string searchTerm)
        {
            var results = new System.Collections.Concurrent.ConcurrentBag<PosViewModel>();
            
            // 1. Get Current User
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            bool isMarketUser = currentUser.USERTYPE == 1;

            // 2. Fetch All Active Markets from Central DB
            List<MarketInfo> markets = await GetActiveMarkets();

            // 3. Filter Markets if User is Market User
            if (isMarketUser)
            {
                markets = markets.Where(m => m.Id.ToString() == currentUser.BRANCHID).ToList();
            }

            // 4. Query Each Market Server in Parallel
            // We create a list of tasks, one for each market
            var tasks = markets.Select(async market =>
            {
                // Optimization: If search term matches a SPECIFIC market name, 
                // we could skip others, but since we need to search POS_NO/VERSION globally,
                // we generally have to search all. 
                // We will filter *results* later, but we could filter *processing* if specific enough.
                // For now, robust approach: Query All, then Filter.

                if (string.IsNullOrEmpty(market.Ip)) return;

                try
                {
                    // Build Connection String for this Market
                    string marketConnStr = $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={market.Ip})(PORT=1521)))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;Connection Timeout=5;";

                    using (var conn = new OracleConnection(marketConnStr))
                    {
                        // Use a short timeout to avoid hanging page if a branch is offline
                        // Note: Connection Timeout in string handles the connect phase.
                        
                        await conn.OpenAsync();

                        string query = @"
                            SELECT 
                                POS_NO, 
                                BRANCHNO, 
                                POS_VERSION 
                            FROM ORION.IN_POS";

                        using (var cmd = new OracleCommand(query, conn))
                        {
                            using (var reader = await cmd.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    var pos = new PosViewModel
                                    {
                                        PosNo = reader["POS_NO"] != DBNull.Value ? Convert.ToInt32(reader["POS_NO"]) : 0,
                                        BranchNo = market.Id, // Use our trusted Market ID
                                        BranchName = market.Name,
                                        PosVersion = reader["POS_VERSION"] != DBNull.Value ? reader["POS_VERSION"].ToString() : "N/A"
                                    };
                                    results.Add(pos);
                                }
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // If connection fails, mark as offline
                    results.Add(new PosViewModel 
                    { 
                        BranchNo = market.Id,
                        BranchName = market.Name, 
                        PosNo = 0,
                        PosVersion = "غير متصل (Offline)" 
                    });
                }
            });

            // Wait for all market queries to complete
            await Task.WhenAll(tasks);

            var finalPosList = results.ToList();

            // 5. Apply Search Filter in Memory
            if (!string.IsNullOrEmpty(searchTerm))
            {
                string lowerTerm = searchTerm.ToLower();
                finalPosList = finalPosList.Where(p => 
                    p.BranchName.Contains(searchTerm) || 
                    p.BranchNo.ToString().Contains(searchTerm) || 
                    p.PosNo.ToString().Contains(searchTerm) || 
                    (p.PosVersion != null && p.PosVersion.ToLower().Contains(lowerTerm))
                ).ToList();
            }

            return finalPosList.OrderBy(p => p.BranchNo).ThenBy(p => p.PosNo).ToList();
        }

        private async Task<List<MarketInfo>> GetActiveMarkets()
        {
            var list = new List<MarketInfo>();
            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();
                    // Query sourced from ConnToMarketController logic
                    string query = @"
                        SELECT MARKET_ID, MARKET_NAME, IP_ADDRESS 
                        FROM MARKETS 
                        WHERE ACTIVE_FLAG = 1 
                        ORDER BY MARKET_NAME";

                    using (var cmd = new OracleCommand(query, conn))
                    {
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
            catch (Exception)
            {
                // Handle central DB failure if needed
            }
            return list;
        }
    }
}
