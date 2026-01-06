using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCE_Electronic_Orders
{
    public class MarketHelper
    {
        private readonly string _connectionString;
        private readonly ILogger _logger;

        public MarketHelper(string connectionString, ILogger logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }

        public async Task<List<SelectListItem>> GetMarketsAsync()
        {
            var markets = new List<SelectListItem>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    using (var command = new OracleCommand("GET_ALL_MARKETS", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.Add("p_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                markets.Add(new SelectListItem
                                {
                                    Value = Convert.ToInt32(reader["STORE_CODE"]).ToString(),
                                    Text = $"{reader["MARKET_NAME"]} ({reader["STORE_CODE"]})"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading market list");
            }

            return markets;
        }
    }
}
