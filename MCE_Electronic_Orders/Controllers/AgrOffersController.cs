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
    public class AgrOffersController : Controller
    {
        private readonly string _conn;
        public AgrOffersController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public async Task<IActionResult> Index()
        {
            var vm = new AgrOffersViewModel();
            vm.Companies = await LoadCompaniesAsync();
            return View(vm);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AgrOffersViewModel vm)
        {
            vm.Companies = await LoadCompaniesAsync();
            try
            {
                vm.OfferRows = await GetOffersAsync(vm);
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> GetOfferDetails(string compName, int year)
        {
            try
            {
                var rows = await GetDetailsAsync(compName, year);
                return Json(new { success = true, rows });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        private async Task<List<AgrOfferRow>> GetOffersAsync(AgrOffersViewModel vm)
        {
            var list = new List<AgrOfferRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_COMPANY_AGR_OFFER_TOTALS", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("p_of_year",   OracleDbType.Int32).Value = vm.FilterYear.HasValue ? (object)vm.FilterYear.Value : DBNull.Value;
            cmd.Parameters.Add("p_comp_code", OracleDbType.Int32).Value = vm.FilterCompCode.HasValue ? (object)vm.FilterCompCode.Value : DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrOfferRow
                {
                    CompName    = S(rdr,"COMP_NAME"),
                    TotOriginal = D(rdr,"TOT_ORIGINAL_SALES"),
                    TotOffer    = D(rdr,"TOT_OFFER_SALES"),
                    MceShare    = D(rdr,"TOT_MCE_SHARE"),
                    CompShare   = D(rdr,"TOT_COMP_SHARE"),
                    TotReturn   = D(rdr,"TOT_RETURN"),
                    OfferCount  = I(rdr,"OFFER_COUNT")
                });
            return list;
        }

        private async Task<List<AgrOfferDetailRow>> GetDetailsAsync(string compName, int year)
        {
            var list = new List<AgrOfferDetailRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGR_OFFER_TOTALS", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("p_comp_name", OracleDbType.Varchar2).Value = compName;
            cmd.Parameters.Add("p_of_year",   OracleDbType.Int32).Value    = year;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrOfferDetailRow
                {
                    OfferNo     = S(rdr,"OFFER_ID"),
                    OfferDesc   = S(rdr,"OFFER_DESC"),
                    TotOriginal = D(rdr,"TOT_ORIGINAL"),
                    TotOffer    = D(rdr,"TOT_OFFER"),
                    TotReturn   = D(rdr,"TOT_RETURN")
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
            while (await rdr.ReadAsync()) list.Add(new SelectListItem(rdr.GetValue(0)?.ToString(), rdr.GetValue(1)?.ToString()));
            return list;
        }

        private string  S(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?"":r.GetValue(o)?.ToString();}catch{return "";} }
        private decimal D(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?0:Convert.ToDecimal(r.GetValue(o));}catch{return 0;} }
        private int     I(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?0:Convert.ToInt32(r.GetValue(o));}catch{return 0;} }
    }
}
