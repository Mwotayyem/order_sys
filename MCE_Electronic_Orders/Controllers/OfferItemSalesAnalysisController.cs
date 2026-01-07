using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    public class OfferItemSalesAnalysisController : Controller
    {
        private readonly string _connectionString;
        private readonly ILogger<OfferItemSalesAnalysisController> _logger;

        public OfferItemSalesAnalysisController(IConfiguration configuration, ILogger<OfferItemSalesAnalysisController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var marketHelper = new MarketHelper(_connectionString, _logger);
            var markets = await marketHelper.GetMarketsAsync();

            var model = new OfferItemSalesAnalysisSearchModel
            {
                Year = DateTime.Now.Year,
                FromDate = DateTime.Now.AddDays(-30).ToString("dd/MM/yyyy"),
                ToDate = DateTime.Now.ToString("dd/MM/yyyy"),
                Markets = markets
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> GetReportData([FromBody] OfferItemSalesAnalysisSearchModel searchModel)
        {
            if (searchModel == null)
            {
                return BadRequest("Invalid search parameters.");
            }

            var results = new List<OfferItemSalesAnalysisViewModel>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                                    using (var command = new OracleCommand("GET_OFFER_SALES_ANALYSIS", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.BindByName = true;

                        command.Parameters.Add("P_YEAR", OracleDbType.Int32).Value = searchModel.Year;
                        command.Parameters.Add("P_BRANCH", OracleDbType.Int32).Value = searchModel.BranchNo;
                        command.Parameters.Add("P_FROM_DATE", OracleDbType.Varchar2).Value = searchModel.FromDate;
                        command.Parameters.Add("P_TO_DATE", OracleDbType.Varchar2).Value = searchModel.ToDate;
                        command.Parameters.Add("P_OFFER_ID", OracleDbType.Int32).Value = (searchModel.OfferId.HasValue && searchModel.OfferId.Value > 0) ? searchModel.OfferId.Value : (object)DBNull.Value;
                        command.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                results.Add(new OfferItemSalesAnalysisViewModel
                                {
                                    BranchNo = reader.IsDBNull(reader.GetOrdinal("Branchno")) ? 0 : reader.GetInt32(reader.GetOrdinal("Branchno")),
                                    MarketName = reader.IsDBNull(reader.GetOrdinal("MarketName")) ? "-" : reader.GetString(reader.GetOrdinal("MarketName")),
                                    OfferId = reader.IsDBNull(reader.GetOrdinal("OfferId")) ? 0 : Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("OfferId"))),
                                    OfferDesc = reader.IsDBNull(reader.GetOrdinal("OfferDesc")) ? "-" : reader.GetString(reader.GetOrdinal("OfferDesc")),
                                    ItemNo = reader.IsDBNull(reader.GetOrdinal("ItemNo")) ? "-" : reader.GetString(reader.GetOrdinal("ItemNo")),
                                    ItemName = reader.IsDBNull(reader.GetOrdinal("ItemName")) ? "-" : reader.GetString(reader.GetOrdinal("ItemName")),
                                    OriginalPrice = reader.IsDBNull(reader.GetOrdinal("OriginalPrice")) ? 0 : reader.GetDecimal(reader.GetOrdinal("OriginalPrice")),
                                    OfferPrice = reader.IsDBNull(reader.GetOrdinal("OfferPrice")) ? 0 : reader.GetDecimal(reader.GetOrdinal("OfferPrice")),
                                    CompanyNo = reader.IsDBNull(reader.GetOrdinal("CompanyNo")) ? 0 : Convert.ToInt32(reader.GetDecimal(reader.GetOrdinal("CompanyNo"))),
                                    CompanyName = reader.IsDBNull(reader.GetOrdinal("CompanyName")) ? "-" : reader.GetString(reader.GetOrdinal("CompanyName")),
                                    Quantity = reader.IsDBNull(reader.GetOrdinal("Quantity")) ? 0 : reader.GetDecimal(reader.GetOrdinal("Quantity")),
                                    ReturnValue = reader.IsDBNull(reader.GetOrdinal("ReturnValue")) ? 0 : reader.GetDecimal(reader.GetOrdinal("ReturnValue")),
                                    CompanyShare = reader.IsDBNull(reader.GetOrdinal("CompanyShare")) ? 0 : reader.GetDecimal(reader.GetOrdinal("CompanyShare")),
                                    MceShare = reader.IsDBNull(reader.GetOrdinal("MceShare")) ? 0 : reader.GetDecimal(reader.GetOrdinal("MceShare")),
                                    OfferStartDate = reader.IsDBNull(reader.GetOrdinal("OfferStartDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("OfferStartDate")),
                                    OfferEndDate = reader.IsDBNull(reader.GetOrdinal("OfferEndDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("OfferEndDate")),
                                    FirstSaleDate = reader.IsDBNull(reader.GetOrdinal("FirstSaleDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FirstSaleDate")),
                                    LastSaleDate = reader.IsDBNull(reader.GetOrdinal("LastSaleDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("LastSaleDate"))
                                });
                            }
                        }
                    }
                }

                return PartialView("_ReportTable", results);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching offer item sales analysis data.");
                return StatusCode(500, "Error fetching data: " + ex.Message);
            }
        }
    }
}