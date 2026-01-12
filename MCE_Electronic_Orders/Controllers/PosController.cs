using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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

        // للاتصال بقاعدة البيانات المركزية (جدول MARKETS)
        private string GetCentralConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection");
        }

        // للاتصال بقواعد بيانات الأسواق الفردية
        private string GetMarketConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection1");
        }

        public async Task<IActionResult> Index(string searchTerm)
        {
            // 1. Get Active Markets for Dropdown
            var markets = await GetActiveMarkets();
            var marketList = markets.Select(m => new 
            { 
                Id = m.Id, 
                DisplayName = $"{m.Id} - {m.Name}" 
            }).ToList();
            ViewBag.Markets = new SelectList(marketList, "Id", "DisplayName");

            // 2. Check User Type
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            if (currentUser.USERTYPE == 1) // Market User
            {
                // Fetch data for their specific branch only
                int branchId = 0;
                int.TryParse(currentUser.BRANCHID, out branchId);
                var posList = await GetPosData(searchTerm, branchId);
                ViewBag.SearchTerm = searchTerm;
                return View(posList);
            }

            // Admin: Return empty - data will be loaded via AJAX for speed
            ViewBag.SearchTerm = searchTerm;
            return View(new List<PosViewModel>());
        }

        [HttpGet]
        public async Task<IActionResult> SearchPos(string searchTerm, int? marketId)
        {
            var posList = await GetPosData(searchTerm, marketId);
            return PartialView("_PosListPartial", posList);
        }

        private async Task<List<PosViewModel>> GetPosData(string searchTerm, int? marketId)
        {
            var results = new System.Collections.Concurrent.ConcurrentBag<PosViewModel>();
            
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            bool isMarketUser = currentUser.USERTYPE == 1;

            // Fetch Markets
            List<MarketInfo> markets = await GetActiveMarkets();

            // Filter Markets to Process
            if (isMarketUser)
            {
                markets = markets.Where(m => m.Id.ToString() == currentUser.BRANCHID).ToList();
            }
            else if (marketId.HasValue)
            {
                // Admin selected a specific market from dropdown
                markets = markets.Where(m => m.Id == marketId.Value).ToList();
            }
            // else: Admin wants ALL markets (marketId is null)

            var tasks = markets.Select(async market =>
            {
                if (string.IsNullOrEmpty(market.Ip)) return;

                try
                {
                    // استخدام IP للاتصال المباشر بقاعدة بيانات السوق (Live Mode)
                    string marketConnStr = $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={market.Ip})(PORT=1521)))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;Connection Timeout=2;";
                    System.Diagnostics.Debug.WriteLine($"Connecting to market {market.Name} ({market.Ip}) using IP address");

                    using (var conn = new OracleConnection(marketConnStr))
                    {
                        await conn.OpenAsync();

                        string query = @"
                            SELECT 
                                POS_NO, 
                                BRANCHNO, 
                                POS_VERSION 
                            FROM ORION.IN_POS
                            WHERE BRANCHNO = :currBranch";

                        // Add Search Term Filter if exists
                        if (!string.IsNullOrEmpty(searchTerm))
                        {
                            query += " AND (CAST(POS_NO AS VARCHAR2(20)) LIKE :searchTerm OR POS_VERSION LIKE :searchTerm)";
                        }

                        using (var cmd = new OracleCommand(query, conn))
                        {
                            cmd.Parameters.Add(new OracleParameter("currBranch", market.Id));

                            if (!string.IsNullOrEmpty(searchTerm))
                            {
                                cmd.Parameters.Add(new OracleParameter("searchTerm", $"%{searchTerm}%"));
                            }

                            using (var reader = await cmd.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    results.Add(new PosViewModel
                                    {
                                        PosNo = reader["POS_NO"] != DBNull.Value ? Convert.ToInt32(reader["POS_NO"]) : 0,
                                        BranchNo = market.Id,
                                        BranchName = market.Name,
                                        PosVersion = reader["POS_VERSION"] != DBNull.Value ? reader["POS_VERSION"].ToString() : "N/A"
                                    });
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error connecting to market {market.Name} ({market.Ip}): {ex.Message}");
                    results.Add(new PosViewModel 
                    { 
                        BranchNo = market.Id,
                        BranchName = market.Name, 
                        PosNo = 0,
                        PosVersion = "غير متصل (Offline)" 
                    });
                }
            });

            await Task.WhenAll(tasks);

            return results.OrderBy(p => p.BranchNo).ThenBy(p => p.PosNo).ToList();
        }

        private async Task<List<MarketInfo>> GetActiveMarkets()
        {
            var list = new List<MarketInfo>();
            try
            {
                // استخدام DefaultConnection لجلب قائمة الأسواق
                string connStr = GetCentralConnectionString();
                System.Diagnostics.Debug.WriteLine($"Central Connection String: {connStr}");
                
                using (var conn = new OracleConnection(connStr))
                {
                    await conn.OpenAsync();
                    System.Diagnostics.Debug.WriteLine("Connection opened successfully");
                    
                    string query = @"
                        SELECT MARKET_ID, MARKET_NAME, IP_ADDRESS 
                        FROM MARKETS 
                        WHERE ACTIVE_FLAG = 1 
                        ORDER BY MARKET_NAME";

                    using (var cmd = new OracleCommand(query, conn))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            int count = 0;
                            while (await reader.ReadAsync())
                            {
                                var market = new MarketInfo
                                {
                                    Id = reader["MARKET_ID"] != DBNull.Value ? Convert.ToInt32(reader["MARKET_ID"]) : 0,
                                    Name = reader["MARKET_NAME"]?.ToString(),
                                    Ip = reader["IP_ADDRESS"]?.ToString()
                                };
                                list.Add(market);
                                count++;
                                System.Diagnostics.Debug.WriteLine($"Market {count}: ID={market.Id}, Name={market.Name}, IP={market.Ip}");
                            }
                            System.Diagnostics.Debug.WriteLine($"Total markets loaded: {count}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetActiveMarkets: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");
            }
            return list;
        }
    }
}
