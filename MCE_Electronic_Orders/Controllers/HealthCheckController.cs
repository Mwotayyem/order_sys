using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous] // Allow access without authentication
    public class HealthCheckController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public HealthCheckController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> CheckHealth()
        {
            try
            {
                // Get the connection string from configuration
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (var connection = new OracleConnection(connectionString))
                {
                    // Try to open the connection
                    await connection.OpenAsync();

                    // Verify the connection with a simple query
                    using (var command = new OracleCommand("select 1 from dual", connection))
                    {
                        var result = await command.ExecuteScalarAsync();
                        if (result != null && result.ToString() == "1")
                        {
                            // If the query succeeded, return a successful response (200)
                            return Ok(new { status = "Healthy", message = "Database connection is working", statusCode = 200 });
                        }
                    }
                }

                // If the query didn't succeed, return a service unavailable response (503)
                return StatusCode(503, new { status = "Degraded", message = "Database query failed", statusCode = 503 });
            }
            catch (Exception ex)
            {
                // If an error occurred during connection, return an error code with the message (500)
                return StatusCode(500, new { status = "Unhealthy", message = $"Database connection failed: {ex.Message}", statusCode = 500 });
            }
        }
    }
}