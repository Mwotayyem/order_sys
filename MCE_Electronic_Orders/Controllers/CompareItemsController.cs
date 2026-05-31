using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using MCE_Electronic_Orders.Models.BossScreens;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "boss_screens,admin")]
    public class CompareItemsController : Controller
    {
        private readonly string _conn;
        public CompareItemsController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public async Task<IActionResult> Index()
        {
            var vm = new CompareItemsViewModel();
            await PopulateAsync(vm);
            return View(vm);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CompareItemsViewModel vm)
        {
            await PopulateAsync(vm);
            try
            {
                if (vm.FilterMarket1.HasValue)
                {
                    // جلب مواد السوق الأول
                    var list1 = await GetCompareItemsAsync(vm.FilterMarket1, vm.FilterYear, vm.NumberMaxSales, vm.MnMx);
                    
                    var finalRows = new List<CompareItemRow>();
                    int rowNum = 1;

                    if (vm.FilterMarket2.HasValue)
                    {
                        // جلب كل مواد السوق الثاني بحد أقصى كبير جداً
                        var list2 = await GetCompareItemsAsync(vm.FilterMarket2, vm.FilterYear, 999999, 1);
                        var dict2 = new Dictionary<string, decimal>();
                        foreach(var r in list2)
                        {
                            if (!dict2.ContainsKey(r.ItemNo)) dict2.Add(r.ItemNo, r.MaxSales);
                        }

                        // دمج المبيعات للسوقين (بدون استخدام LINQ نهائياً)
                        foreach(var r in list1)
                        {
                            decimal s2 = 0;
                            if (dict2.TryGetValue(r.ItemNo, out decimal val)) s2 = val;

                            finalRows.Add(new CompareItemRow
                            {
                                RowNum = rowNum++,
                                ItemNo = r.ItemNo,
                                ItemDesc = r.ItemDesc,
                                Sales1 = r.MaxSales,
                                Sales2 = s2
                            });
                        }
                    }
                    else
                    {
                        foreach(var r in list1)
                        {
                            finalRows.Add(new CompareItemRow
                            {
                                RowNum = rowNum++,
                                ItemNo = r.ItemNo,
                                ItemDesc = r.ItemDesc,
                                Sales1 = r.MaxSales,
                                Sales2 = 0
                            });
                        }
                    }
                    vm.ItemRows = finalRows;
                }
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        private async Task<List<CompareItemRow>> GetCompareItemsAsync(int? marketId, int year, int count, int mnmx)
        {
            var list = new List<CompareItemRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_COMPARE_ITEMS", con)
                { CommandType = CommandType.StoredProcedure, CommandTimeout = 60 };

            cmd.Parameters.Add("p_ref_market_id",    OracleDbType.Int32).Value = marketId.HasValue ? (object)marketId.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_year",          OracleDbType.Int32).Value = year;
            cmd.Parameters.Add("p_number_max_sales", OracleDbType.Int32).Value = count;
            cmd.Parameters.Add("p_mn_mx",            OracleDbType.Int32).Value = mnmx;
            
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction    = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            int rowNum = 1;
            while (await rdr.ReadAsync())
                list.Add(new CompareItemRow
                {
                    RowNum   = rowNum++,
                    ItemNo   = S(rdr,"ITEM_NUMBER"),
                    MaxSales = D(rdr,"MAX_SALES"),
                    ItemDesc = S(rdr,"ITEM_DESCR")
                });
            return list;
        }

        private async Task PopulateAsync(CompareItemsViewModel vm)
        {
            vm.Markets = await LoadMarketsAsync();
        }

        private async Task<List<SelectListItem>> LoadMarketsAsync()
        {
            var list = new List<SelectListItem>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_ALL_MARKETS", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                var id = rdr.GetValue(0)?.ToString();
                var name = rdr.GetValue(1)?.ToString();
                var text = !string.IsNullOrEmpty(id) ? $"{id} - {name}" : name;
                list.Add(new SelectListItem(text, id));
            }
            return list;
        }



        private string  S(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?"":r.GetValue(o)?.ToString();}catch{return "";} }
        private decimal D(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?0:Convert.ToDecimal(r.GetValue(o));}catch{return 0;} }
    }
}
