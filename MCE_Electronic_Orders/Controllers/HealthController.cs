using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace MCE_Electronic_Orders.Controllers
{
    public class HealthController : Controller
    {
        private readonly DatabaseConnectionChecker _connectionChecker;

        public HealthController(DatabaseConnectionChecker connectionChecker)
        {
            _connectionChecker = connectionChecker;
        }

        [AllowAnonymous]
        public async Task<IActionResult> CheckConnection()
        {
            var result = await _connectionChecker.CheckDatabaseConnection();

            // تعيين رمز الحالة HTTP للاستجابة
            Response.StatusCode = result.StatusCode;

            // إرجاع النتيجة كعرض JSON
            return Json(result);
        }
    }

    public class DatabaseConnectionChecker
    {
        private readonly IConfiguration _configuration;

        public DatabaseConnectionChecker(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<ConnectionResult> CheckDatabaseConnection()
        {
            try
            {
                // الحصول على سلسلة الاتصال من ملف التكوين
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (var connection = new OracleConnection(connectionString))
                {
                    // محاولة فتح الاتصال
                    await connection.OpenAsync();

                    // التحقق من الاتصال عن طريق استعلام بسيط
                    using (var command = new OracleCommand("select 1 from dual", connection))
                    {
                        var result = await command.ExecuteScalarAsync();
                        if (result != null && result.ToString() == "1")
                        {
                            // إذا نجح الاستعلام، أرجع نتيجة ناجحة
                            return new ConnectionResult
                            {
                                Status = "Healthy",
                                Message = "Database connection is working",
                                StatusCode = 200
                            };
                        }
                    }
                }

                // إذا لم ينجح الاستعلام، أرجع نتيجة فشل
                return new ConnectionResult
                {
                    Status = "Degraded",
                    Message = "Database query failed",
                    StatusCode = 503
                };
            }
            catch (Exception ex)
            {
                // إذا حدث خطأ أثناء الاتصال، أرجع تفاصيل الخطأ
                return new ConnectionResult
                {
                    Status = "Unhealthy",
                    Message = $"Database connection failed: {ex.Message}",
                    StatusCode = 500
                };
            }
        }
    }

    public class ConnectionResult
    {
        public string Status { get; set; }
        public string Message { get; set; }
        public int StatusCode { get; set; }
    }

}