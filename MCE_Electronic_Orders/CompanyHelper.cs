using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCE_Electronic_Orders
{
    public class CompanyHelper
    {
        private readonly string _connectionString;
        private readonly ILogger _logger;

        public CompanyHelper(string connectionString, ILogger logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }

        public async Task<List<SelectListItem>> GetCompaniesAsync()
        {
            var companies = new List<SelectListItem>();
            
            // استعلام لجلب الشركات من جدول الشركات المعتمد
            var sql = @"
                SELECT CH_COM_ID, CH_COM_DESC 
                FROM MCECARD.CHARITY_COMPANY 
                ORDER BY CH_COM_DESC";

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    using (var command = new OracleCommand(sql, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                int id = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0));
                                string name = reader.IsDBNull(1) ? "غير معروف" : reader.GetString(1);
                                
                                companies.Add(new SelectListItem
                                {
                                    Value = id.ToString(),
                                    Text = $"{name} ({id})"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading company list");
            }

            return companies;
        }
    }
}
