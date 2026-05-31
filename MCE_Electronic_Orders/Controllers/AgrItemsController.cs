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
    public class AgrItemsController : Controller
    {
        private readonly string _conn;
        public AgrItemsController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public async Task<IActionResult> Index()
        {
            var vm = new AgrItemsViewModel();
            vm.Companies = await LoadCompaniesAsync();
            return View(vm);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AgrItemsViewModel vm)
        {
            vm.Companies = await LoadCompaniesAsync();
            if (!vm.FilterItemNo.HasValue && !vm.FilterCompCode.HasValue)
            {
                ViewBag.Error = "يجب إدخال رقم المادة أو اختيار الشركة";
                return View(vm);
            }

            try
            {
                vm.AgreementRows = await GetAgreementsFullAsync(vm);
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        private async Task<List<AgrAgreementFullRow>> GetAgreementsFullAsync(AgrItemsViewModel vm)
        {
            var list = new List<AgrAgreementFullRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENTS_FULL", con)
            {
                BindByName = true,
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("p_item_no", OracleDbType.Int64).Value =
                vm.FilterItemNo.HasValue ? (object)vm.FilterItemNo.Value : DBNull.Value;
            cmd.Parameters.Add("p_comp_code", OracleDbType.Int32).Value =
                vm.FilterCompCode.HasValue ? (object)vm.FilterCompCode.Value : DBNull.Value;
            cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = vm.FilterYear > 0 ? (object)vm.FilterYear : DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrAgreementFullRow
                {
                    AgrNo       = S(rdr, "AGRMNT_NO"),
                    CompCode    = I(rdr, "AGRMNT_COMP_CODE"),
                    StartDate   = DT(rdr, "AGRMNT_START_DATE"),
                    EndDate     = DT(rdr, "AGRMNT_END_DATE"),
                    Target      = D(rdr, "AGRMNT_TARGET"),
                    ItemCount   = I(rdr, "ITEM_CNT"),
                    TotQty      = D(rdr, "TOT_QTY"),
                    TotPrice    = D(rdr, "TOT_PRICE"),
                    TotDiscount = D(rdr, "TOT_DISCOUNT"),
                    Period      = S(rdr, "PERIOD")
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
        private int     I(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?0:Convert.ToInt32(r.GetValue(o));}catch{return 0;} }
        private DateTime? DT(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?(DateTime?)null:Convert.ToDateTime(r.GetValue(o));}catch{return null;} }
    }
}
