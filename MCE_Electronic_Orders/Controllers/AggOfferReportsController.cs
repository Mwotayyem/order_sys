using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using System.Data;
using Oracle.ManagedDataAccess.Types;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "agg_offers_report,admin")]
    public class AggOfferReportsController : Controller
    {
        private readonly IConfiguration _configuration;

        public AggOfferReportsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            var viewModel = new AggOfferReportViewModel
            {
                FromDate = DateTime.Now.AddDays(-30),
                ToDate = DateTime.Now,
                ReportType = "Market"
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AggOfferReportViewModel model)
        {
            if (ModelState.IsValid)
            {
                if (model.ReportType == "Market")
                {
                    model.MarketDetails = await GetMarketDetailsReport(model.FromDate, model.ToDate);
                }
                else if (model.ReportType == "Company")
                {
                    var result = await GetCompanyAggReport(model.FromDate, model.ToDate);
                    model.CompanyAggregates = result.Item1;
                    model.MarketAggregates = result.Item2;
                }
            }
            return View(model);
        }

        private async Task<List<AggOfferMarketModel>> GetMarketDetailsReport(DateTime fromDate, DateTime toDate)
        {
            var results = new List<AggOfferMarketModel>();
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new OracleConnection(connectionString))
            {
                var command = new OracleCommand
                {
                    Connection = connection,
                    CommandText = "COMMDIV.PRO_AGG_OFFER_MARKET",
                    CommandType = CommandType.StoredProcedure
                };

                command.Parameters.Add(new OracleParameter("P_FROM_DATE", OracleDbType.Date) { Value = fromDate });
                command.Parameters.Add(new OracleParameter("P_TO_DATE", OracleDbType.Date) { Value = toDate });
                
                var outCursor = new OracleParameter("P_CURSOR", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                command.Parameters.Add(outCursor);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                using (var reader = ((OracleRefCursor)outCursor.Value).GetDataReader())
                {
                    while (await reader.ReadAsync())
                    {
                        TryParseInt(reader, 0, out int mNo);
                        string mName = SafeGetString(reader, 1);
                        TryParseInt(reader, 2, out int cNo);
                        string cName = SafeGetString(reader, 3);
                        TryParseDecimal(reader, 4, out decimal rVal);
                        TryParseDecimal(reader, 5, out decimal cPer);
                        TryParseDecimal(reader, 6, out decimal mPer);

                        results.Add(new AggOfferMarketModel
                        {
                            MARKET_NO = mNo,
                            MARKET_NAME = mName,
                            COMPANY_NO = cNo,
                            COMP_NAME01 = cName,
                            Return_value = rVal,
                            Company_perce = cPer,
                            mce_perce = mPer
                        });
                    }
                }
            }

            return results;
        }

        private async Task<Tuple<List<AggOfferCompanyAggModel>, List<AggOfferMarketAggModel>>> GetCompanyAggReport(DateTime fromDate, DateTime toDate)
        {
            var compResults = new List<AggOfferCompanyAggModel>();
            var mrktResults = new List<AggOfferMarketAggModel>();
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new OracleConnection(connectionString))
            {
                var command = new OracleCommand
                {
                    Connection = connection,
                    CommandText = "COMMDIV.PRO_AGG_OFFER_COMPANIES",
                    CommandType = CommandType.StoredProcedure
                };

                command.Parameters.Add(new OracleParameter("P_FROM_DATE", OracleDbType.Date) { Value = fromDate });
                command.Parameters.Add(new OracleParameter("P_TO_DATE", OracleDbType.Date) { Value = toDate });
                
                var compCursor = new OracleParameter("P_COMP_CURSOR", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                command.Parameters.Add(compCursor);

                var mrktCursor = new OracleParameter("P_MARKET_CURSOR", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                command.Parameters.Add(mrktCursor);

                await connection.OpenAsync();
                await command.ExecuteNonQueryAsync();

                using (var reader1 = ((OracleRefCursor)compCursor.Value).GetDataReader())
                {
                    while (await reader1.ReadAsync())
                    {
                        TryParseInt(reader1, 0, out int cNo);
                        string cName = SafeGetString(reader1, 1);
                        TryParseDecimal(reader1, 2, out decimal rVal);
                        TryParseDecimal(reader1, 3, out decimal cPer);
                        TryParseDecimal(reader1, 4, out decimal mPer);

                        compResults.Add(new AggOfferCompanyAggModel
                        {
                            COMPANY_NO = cNo,
                            COMP_NAME01 = cName,
                            Return_value = rVal,
                            Company_perce = cPer,
                            mce_perce = mPer
                        });
                    }
                }

                using (var reader2 = ((OracleRefCursor)mrktCursor.Value).GetDataReader())
                {
                    while (await reader2.ReadAsync())
                    {
                        TryParseInt(reader2, 0, out int mNo);
                        string mName = SafeGetString(reader2, 1);
                        TryParseDecimal(reader2, 2, out decimal rVal);
                        TryParseDecimal(reader2, 3, out decimal cPer);
                        TryParseDecimal(reader2, 4, out decimal mPer);

                        mrktResults.Add(new AggOfferMarketAggModel
                        {
                            MARKET_NO = mNo,
                            MARKET_NAME = mName,
                            Return_value = rVal,
                            Company_perce = cPer,
                            mce_perce = mPer
                        });
                    }
                }
            }

            return Tuple.Create(compResults, mrktResults);
        }

        private bool TryParseInt(IDataReader reader, int colIndex, out int result)
        {
            result = 0;
            try
            {
                var value = reader[colIndex];
                if (value == null || value == DBNull.Value) return false;
                if (value is decimal d) { result = (int)d; return true; }
                if (int.TryParse(value.ToString(), out result)) return true;
                return false;
            }
            catch { return false; }
        }

        private bool TryParseDecimal(IDataReader reader, int colIndex, out decimal result)
        {
            result = 0;
            try
            {
                var value = reader[colIndex];
                if (value == null || value == DBNull.Value) return false;
                if (decimal.TryParse(value.ToString(), out result)) return true;
                return false;
            }
            catch { return false; }
        }

        private string SafeGetString(IDataReader reader, int colIndex)
        {
            try
            {
                var value = reader[colIndex];
                return value?.ToString() ?? string.Empty;
            }
            catch { return string.Empty; }
        }
    }
}
