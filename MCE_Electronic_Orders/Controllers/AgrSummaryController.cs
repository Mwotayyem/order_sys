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
    public class AgrSummaryController : Controller
    {
        private readonly string _conn;
        public AgrSummaryController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public async Task<IActionResult> Index()
        {
            var vm = new AgrSummaryViewModel();
            vm.Companies = await LoadCompaniesAsync();
            return View(vm);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AgrSummaryViewModel vm)
        {
            vm.Companies = await LoadCompaniesAsync();
            try
            {
                vm.SummaryRows = await GetSummaryAsync(vm);
                vm.InvestRows  = await GetInvestSummaryAsync(vm.FilterYear);
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        private async Task<List<AgrSummaryRow>> GetSummaryAsync(AgrSummaryViewModel vm)
        {
            var list = new List<AgrSummaryRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENTS_SUMMARY", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("p_of_year",   OracleDbType.Int32).Value = vm.FilterYear.HasValue ? (object)vm.FilterYear.Value : DBNull.Value;
            cmd.Parameters.Add("p_comp_code", OracleDbType.Int32).Value = vm.FilterCompCode.HasValue ? (object)vm.FilterCompCode.Value : DBNull.Value;
            cmd.Parameters.Add("p_show_hide", OracleDbType.Int32).Value = 0;
            cmd.Parameters.Add("p_expiers_in_ck", OracleDbType.Int32).Value = 0;
            cmd.Parameters.Add("p_ends_in",   OracleDbType.Int32).Value = DBNull.Value;
            cmd.Parameters.Add("p_sort_by",   OracleDbType.Varchar2).Value = DBNull.Value;
            cmd.Parameters.Add("p_asc_desc",  OracleDbType.Varchar2).Value = DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrSummaryRow
                {
                    AgrNo         = S(rdr,"AGRMNT_NO"),
                    StartDate     = DT(rdr,"AGRMNT_START_DATE"),
                    EndDate       = DT(rdr,"AGRMNT_END_DATE"),
                    ExpiresIn     = I(rdr,"EXPIERS_IN"),
                    GrandQty      = D(rdr,"GRAND_QTY"),
                    GrandPrice    = D(rdr,"GRAND_PRICE"),
                    GrandDiscount = D(rdr,"GRAND_DISCOUNT"),
                    AgrAge        = S(rdr,"AGR_AGE")
                });
            return list;
        }

        private async Task<List<AgrSummaryInvestRow>> GetInvestSummaryAsync(int? year)
        {
            var list = new List<AgrSummaryInvestRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENTS_INVEST_SUMMARY", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("p_of_year", OracleDbType.Int32).Value = year.HasValue ? (object)year.Value : DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrSummaryInvestRow
                {
                    GroupDesc     = S(rdr,"GROUP_DESC"),
                    GrandQty      = D(rdr,"GRAND_QTY"),
                    GrandPrice    = D(rdr,"GRAND_PRICE"),
                    GrandDiscount = D(rdr,"GRAND_DISCOUNT")
                });
            return list;
        }

        private async Task<List<SelectListItem>> LoadCompaniesAsync()
        {
            var list = new List<SelectListItem>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.SP_GET_COMPANIES_LOOKUP", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new SelectListItem(rdr.GetValue(0)?.ToString(), rdr.GetValue(1)?.ToString()));
            return list;
        }

        private string  S(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?"":r.GetValue(o)?.ToString();}catch{return "";} }
        private decimal D(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?0:Convert.ToDecimal(r.GetValue(o));}catch{return 0;} }
        private int?    I(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?(int?)null:Convert.ToInt32(r.GetValue(o));}catch{return null;} }
        private DateTime? DT(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?(DateTime?)null:Convert.ToDateTime(r.GetValue(o));}catch{return null;} }
    }
}
