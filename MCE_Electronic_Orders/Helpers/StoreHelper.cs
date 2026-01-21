using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCE_Electronic_Orders.Helpers
{
    public class StoreHelper
    {
        private readonly string _connectionString;
        private readonly ILogger _logger;

        public StoreHelper(string connectionString, ILogger logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }

        public async Task<List<SelectListItem>> GetStoresAsync()
        {
            var stores = new List<SelectListItem>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var query = "SELECT STORE_NO, STORE_DESC FROM COMMDIV.MCE_STORE WHERE STORE_NO != 17 ORDER BY STORE_NO";

                    using (var command = new OracleCommand(query, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                int storeNo = reader.GetInt32(0);
                                string storeDesc = reader.GetString(1);
                                stores.Add(new SelectListItem
                                {
                                    Value = storeNo.ToString(),
                                    Text = $"{storeDesc} ({storeNo})"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading store list");
            }

            return stores;
        }
    }
}
