using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using Microsoft.EntityFrameworkCore;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "company_agreement_sales,admin")]
    public class CompanyAgreementSalesController : Controller
    {
        private readonly ModelContext _context;
        private readonly string _connectionString;

        public CompanyAgreementSalesController(ModelContext context, IConfiguration configuration)
        {
            _context = context;
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> GetSalesData(int agrmntNo)
        {
            var dataList = new List<MarketSalesData>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    using (var command = new OracleCommand("COMMDIV.PRO_GET_MARKET_SALES_DATA", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        // Input Parameter
                        command.Parameters.Add("P_AGRMNT_NO", OracleDbType.Int32).Value = agrmntNo;

                        // Output Cursor Parameter
                        var pResult = new OracleParameter("P_RESULT", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        command.Parameters.Add(pResult);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                dataList.Add(new MarketSalesData
                                {
                                    ITEM_CODE = reader["ITEM_CODE"]?.ToString(),
                                    ITEMSHORTNAME = reader["ITEMSHORTNAME"]?.ToString(),
                                    GROUP1_DESC = reader["GROUP1_DESC"]?.ToString(),
                                    GROUP2_DESC = reader["GROUP2_DESC"]?.ToString(),
                                    GROUP3_DESC = reader["GROUP3_DESC"]?.ToString(),
                                    BRANCH_DESC = reader[5]?.ToString(), // COMMDIV.fun_GetMarketDesc(V.BRANCHNO)
                                    BRANCHNO = reader["BRANCHNO"] != DBNull.Value ? Convert.ToInt32(reader["BRANCHNO"]) : 0,
                                    TOTAL_QTY = reader["TOTAL_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["TOTAL_QTY"]) : 0,
                                    TOTAL_PRICE = reader["TOTAL_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["TOTAL_PRICE"]) : 0
                                });
                            }
                        }
                    }
                }

                return Json(new { success = true, data = dataList });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
