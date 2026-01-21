using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]
    public class UsersController : Controller
    {
        private readonly string _connectionString;

        public UsersController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        [Authorize(Roles = "users_privileges,admin")]
        public async Task<IActionResult> Index()
        {
            var users = new List<UserViewModel>();

            try
            {
                using (var conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    string query = @"
                        SELECT 
                            U.""Id"",
                            U.PHONENUM,
                            U.BRANCHID,
                            M.MARKET_NAME,
                            U.USERTYPE,
                            U.""UserName"",
                            U.""Email"",
                            P.PPI_ANAME
                        FROM COMMDIV.""AspNetUsers"" U
                        LEFT JOIN COMMDIV.MARKETS M 
                            ON U.BRANCHID = TO_CHAR(M.STORE_CODE)
                        LEFT JOIN EISPAY.PAY_PERSONNEL_INFO P
                            ON P.PPI_SCC_NO =
                               CASE
                                   WHEN REGEXP_LIKE(U.""UserName"", '^[0-9]+$')
                                   THEN TO_NUMBER(U.""UserName"")
                               END
                        ORDER BY U.""UserName""";

                    using (var cmd = new OracleCommand(query, conn))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                users.Add(new UserViewModel
                                {
                                    Id = reader["Id"]?.ToString(),
                                    PhoneNum = reader["PHONENUM"]?.ToString(),
                                    BranchId = reader["BRANCHID"]?.ToString(),
                                    MarketName = reader["MARKET_NAME"]?.ToString() ?? "غير محدد",
                                    UserType = reader["USERTYPE"] == DBNull.Value ? 0 : Convert.ToInt32(reader["USERTYPE"]),
                                    UserName = reader["UserName"]?.ToString(),
                                    Email = reader["Email"]?.ToString(),
                                    ArabicName = reader["PPI_ANAME"]?.ToString() ?? "-"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"حدث خطأ أثناء جلب البيانات: {ex.Message}";
            }

            return View(users);
        }
    }
}
