using Microsoft.Extensions.Diagnostics.HealthChecks;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders
{
    public class DatabaseHealthCheck : IHealthCheck
    {
        private readonly string _connectionString;

        public DatabaseHealthCheck(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync(cancellationToken);
                    using (var command = new OracleCommand("select 1 from dual", connection))
                    {
                        var result = await command.ExecuteScalarAsync(cancellationToken);
                        if (result != null && result.ToString() == "1")
                        {
                            return HealthCheckResult.Healthy("Database connection is working");
                        }
                    }
                }
                return HealthCheckResult.Degraded("Database query failed");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy($"Database connection failed: {ex.Message}");
            }
        }
    }
}