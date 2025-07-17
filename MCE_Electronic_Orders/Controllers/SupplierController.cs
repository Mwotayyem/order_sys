namespace MCE_Electronic_Orders.Controllers
{
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.Extensions.Configuration;
    using Oracle.ManagedDataAccess.Client;
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Threading.Tasks;

    public class SupplierController : Controller
    {
        private readonly IConfiguration _configuration;

        public SupplierController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection"); // أو اسم الاتصال اللي بتستخدمه
        }

        public async Task<IActionResult> Index()
        {
            var suppliers = new List<SupplierViewModel>();
            var markets = new List<MarketViewModel>();

            using (var conn = new OracleConnection(GetConnectionString()))
            {
                await conn.OpenAsync();

                // الشركات
                var supplierQuery = @"
                    SELECT DISTINCT COMP_CODE SYS_MINOR, COMP_NAME SYS_DESC
                    FROM COMMDIV.AGREEMENTS, COMMDIV.AGREEMENT_ITEMS, COMMDIV.ITEMS, COMMDIV.COMPANIES
                    WHERE AGREEMENTS.AGRMNT_NO = AGREEMENT_ITEMS.AGRMNT_NO
                    AND AGREEMENT_ITEMS.ITEM_CODE = ITEMS.ITEM_CODE
                    AND AGREEMENTS.AGRMNT_COMP_CODE = COMPANIES.COMP_CODE
                    AND AGRMNT_END_DATE + 1 >= SYSDATE
                    AND SUBSTR(AGREEMENTS.AGRMNT_NO,1,4)||SUBSTR(AGREEMENTS.AGRMNT_NO,8,3) IN (
                        SELECT SUBSTR(AGR_NO,1,4)||SUBSTR(AGR_NO,8,3) FROM BRANCHES.AMANAT_AGREEMENTS
                    )
                    AND AGR_AMANAT_FLAG = 1
                    AND AGREEMENTS.STATUS = 1
                    GROUP BY COMP_CODE, COMP_NAME, AGRMNT_END_DATE";

                using (var cmd = new OracleCommand(supplierQuery, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        suppliers.Add(new SupplierViewModel
                        {
                            SysMinor = Convert.ToInt32(reader["SYS_MINOR"]),
                            SysDesc = reader["SYS_DESC"].ToString()
                        });
                    }
                }

                // الأسواق
                var marketQuery = @"
                    SELECT STORE_CODE, MARKET_NAME
                    FROM ALL_MCE.TBL_MARKETS@warehouse
                    WHERE region_id IS NOT NULL AND ACTIVE_FLAG = 1
                    ORDER BY MARKET_NAME";

                using (var cmd = new OracleCommand(marketQuery, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        markets.Add(new MarketViewModel
                        {
                            StoreCode = reader["STORE_CODE"].ToString(),
                            MarketName = reader["MARKET_NAME"].ToString()
                        });
                    }
                }
            }

            var model = new MainViewModel
            {
                Suppliers = suppliers,
                Markets = markets
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> LoadItems(int supplierId)
        {
            var items = new List<SupplierViewModel>();

            using (var conn = new OracleConnection(GetConnectionString()))
            {
                await conn.OpenAsync();

                var itemQuery = @"
                    SELECT SYS_MINOR, SYS_DESC
                    FROM ARMYGEN.SYSTEMF
                    WHERE SYS_MAJOR = 100
                    AND SYS_MINOR IN (
                        SELECT RF1_STNO
                        FROM ARMYINV.REQ_FOLLOW1
                        WHERE RF1_LINKNO IN (
                            SELECT RF1_LINKNO
                            FROM ARMYINV.MASTER_REQ, ARMYINV.REQ_FOLLOW1
                            WHERE REQ_LINKNO = RF1_LINKNO
                            AND REQ_ENDATE >= SYSDATE
                            AND REQ_SUPPLIER = :supplierId
                            AND SUBSTR(RF1_LINKNO,1,4)||SUBSTR(RF1_LINKNO,8,3) IN (
                                SELECT SUBSTR(AGR_NO,1,4)||SUBSTR(AGR_NO,8,3)
                                FROM BRANCHES.AMANAT_AGREEMENTS
                            )
                        )
                    )";

                using (var cmd = new OracleCommand(itemQuery, conn))
                {
                    cmd.Parameters.Add(new OracleParameter("supplierId", supplierId));

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            items.Add(new SupplierViewModel
                            {
                                SysMinor = Convert.ToInt32(reader["SYS_MINOR"]),
                                SysDesc = reader["SYS_DESC"].ToString()
                            });
                        }
                    }
                }
            }

            return PartialView("_ItemsPartial", items);
        }
        [HttpPost]
        public async Task<JsonResult> ValidateItem(string itemCode, string supplierNo, string marketNo)
        {
            bool isValid = false;
            string message = "";

            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    using (var cmd = new OracleCommand("COMMDIV.VALIDATE_ITEM_CODE", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // IN OUT
                        cmd.Parameters.Add("p_item_code", OracleDbType.Varchar2, 50).Value = itemCode;
                        cmd.Parameters["p_item_code"].Direction = ParameterDirection.InputOutput;

                        // IN
                        cmd.Parameters.Add("p_supplier_no", OracleDbType.Varchar2, 20).Value = supplierNo;
                        cmd.Parameters.Add("p_market_no", OracleDbType.Varchar2, 20).Value = marketNo;

                        // OUT
                        cmd.Parameters.Add("p_item_name", OracleDbType.Varchar2, 200).Direction = ParameterDirection.Output;

                        // IN OUT - لازم تعطيه قيمة أولية
                        cmd.Parameters.Add("p_item_sale_price", OracleDbType.Decimal).Value = 0;
                        cmd.Parameters["p_item_sale_price"].Direction = ParameterDirection.InputOutput;

                        cmd.Parameters.Add("p_trn_bqty", OracleDbType.Decimal).Direction = ParameterDirection.Output;
                        cmd.Parameters.Add("p_trn_cap", OracleDbType.Decimal).Direction = ParameterDirection.Output;
                        cmd.Parameters.Add("p_trn_store", OracleDbType.Decimal).Direction = ParameterDirection.Output;
                        cmd.Parameters.Add("p_trn_supplier", OracleDbType.Varchar2, 100).Direction = ParameterDirection.Output;
                        cmd.Parameters.Add("p_trn_exdate", OracleDbType.Date).Direction = ParameterDirection.Output;
                        cmd.Parameters.Add("p_item_aqaba_price", OracleDbType.Decimal).Direction = ParameterDirection.Output;
                        cmd.Parameters.Add("p_jnn", OracleDbType.Decimal).Direction = ParameterDirection.Output;
                        cmd.Parameters.Add("p_moh", OracleDbType.Varchar2, 100).Direction = ParameterDirection.Output;

                        // OUT
                        cmd.Parameters.Add("p_result", OracleDbType.Decimal).Direction = ParameterDirection.Output;

                        await cmd.ExecuteNonQueryAsync();

                        var result = Convert.ToInt32(cmd.Parameters["p_result"].Value);

                        if (result == 0)
                        {
                            isValid = true;
                            message = "الصنف صحيح وتم التحقق بنجاح";
                        }
                        else
                        {
                            isValid = false;
                            message = "حدث خطأ أثناء التحقق من الصنف";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { isValid = false, message = "خطأ: " + ex.Message });
            }

            return Json(new { isValid, message });
        }



    }

    // ViewModels
    public class SupplierViewModel
    {
        public int SysMinor { get; set; }
        public string SysDesc { get; set; }
    }

    public class MarketViewModel
    {
        public string StoreCode { get; set; }
        public string MarketName { get; set; }
    }

    public class MainViewModel
    {
        public List<SupplierViewModel> Suppliers { get; set; }
        public List<MarketViewModel> Markets { get; set; }
    }
}
