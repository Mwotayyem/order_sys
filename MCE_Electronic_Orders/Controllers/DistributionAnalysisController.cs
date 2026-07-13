using MCE_Electronic_Orders.Auth;
using MCE_Electronic_Orders.Models.QOH;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class DistributionAnalysisController : MCEController
    {
        private readonly string _connectionString;
        private readonly ILogger<DistributionAnalysisController> _logger;

        public DistributionAnalysisController(IConfiguration configuration, ILogger<DistributionAnalysisController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index()
        {
            //ViewData["DbSource"] = GetMaskedConnectionDetails(_connectionString);
            var model = new DistributionAnalysisViewModel
            {
                Year = DateTime.Now.Year
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Index(int? qohNo, int year, DateTime? fromDate, DateTime? toDate)
        {
            //ViewData["DbSource"] = GetMaskedConnectionDetails(_connectionString);
            var model = new DistributionAnalysisViewModel
            {
                QohNo = qohNo,
                Year = year,
                FromDate = fromDate,
                ToDate = toDate
            };

            if (!qohNo.HasValue)
            {
                ModelState.AddModelError("", "الرجاء إدخال رقم التوزيعة");
                return View(model);
            }

            try
            {
                using (var conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand("COMMDIV.GET_TRANSACTION_DETAILS_QOH", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.BindByName = true;

                        cmd.Parameters.Add(new OracleParameter("P_Q_NO", OracleDbType.Decimal) { Value = qohNo.Value });
                        cmd.Parameters.Add(new OracleParameter("P_Q_YEAR", OracleDbType.Decimal) { Value = year });
                        cmd.Parameters.Add(new OracleParameter("P_FROMDATE", OracleDbType.Date)
                        {
                            Value = fromDate.HasValue ? (object)fromDate.Value : DBNull.Value
                        });
                        cmd.Parameters.Add(new OracleParameter("P_TODATE", OracleDbType.Date)
                        {
                            Value = toDate.HasValue ? (object)toDate.Value : DBNull.Value
                        });
                        cmd.Parameters.Add(new OracleParameter("P_MARKETCODE", OracleDbType.Varchar2)
                        {
                            Value = DBNull.Value,
                            Size = 100
                        });

                        var outCursor = new OracleParameter("CUR", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        cmd.Parameters.Add(outCursor);

                        await cmd.ExecuteNonQueryAsync();

                        using (var reader = ((OracleRefCursor)outCursor.Value).GetDataReader())
                        {
                            // Read whatever columns the procedure returns (by index).
                            for (int i = 0; i < reader.FieldCount; i++)
                                model.Columns.Add(reader.GetName(i));

                            _logger.LogInformation("Columns returned: {cols}", string.Join(", ", model.Columns));

                            while (await reader.ReadAsync())
                            {
                                var row = new List<string>(reader.FieldCount);
                                for (int i = 0; i < reader.FieldCount; i++)
                                    row.Add(SafeGetValue(reader, i));
                                model.Rows.Add(row);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing COMMDIV.GET_TRANSACTION_DETAILS_QOH");
                ModelState.AddModelError("", $"حدث خطأ أثناء جلب البيانات: {ex.Message}");
            }

            return View(model);
        }

        // ===== Helper: safe value read by column index (any Oracle type -> string) =====
        private string SafeGetValue(OracleDataReader reader, int idx)
        {
            try
            {
                if (reader.IsDBNull(idx)) return "";

                // Numeric columns: read via OracleDecimal to avoid "Specified cast is not valid"
                // and overflow errors on high-precision numbers.
                if (reader.GetFieldType(idx) == typeof(decimal))
                {
                    var od = reader.GetOracleDecimal(idx);
                    if (od.IsNull) return "";
                    try { return od.Value.ToString("0.##"); }
                    catch { return OracleDecimal.Round(od, 8).Value.ToString("0.##"); }
                }

                var val = reader.GetValue(idx);
                if (val is DateTime dt)
                    return dt.ToString("yyyy/MM/dd");

                return val?.ToString() ?? "";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read column at index {idx}. Returning raw text.", idx);
                try { return reader.GetOracleValue(idx)?.ToString() ?? ""; }
                catch { return ""; }
            }
        }

        // ===== Helper: Parse and mask connection string =====
        //private string GetMaskedConnectionDetails(string connStr)///
        //{
        //    try
        //    {
        //        if (string.IsNullOrEmpty(connStr)) return "غير محدد";

        //        string host = "Unknown";
        //        string service = "Unknown";
        //        string userId = "Unknown";

        //        int hostIdx = connStr.IndexOf("HOST=", StringComparison.OrdinalIgnoreCase);
        //        if (hostIdx >= 0)
        //        {
        //            int hostEnd = connStr.IndexOf(")", hostIdx);
        //            if (hostEnd > hostIdx)
        //            {
        //                host = connStr.Substring(hostIdx + 5, hostEnd - (hostIdx + 5)).Trim();
        //            }
        //        }

        //        int serviceIdx = connStr.IndexOf("SERVICE_NAME=", StringComparison.OrdinalIgnoreCase);
        //        if (serviceIdx >= 0)
        //        {
        //            int serviceEnd = connStr.IndexOf(")", serviceIdx);
        //            if (serviceEnd > serviceIdx)
        //            {
        //                service = connStr.Substring(serviceIdx + 13, serviceEnd - (serviceIdx + 13)).Trim();
        //            }
        //        }

        //        int userIdx = connStr.IndexOf("User Id=", StringComparison.OrdinalIgnoreCase);
        //        if (userIdx >= 0)
        //        {
        //            int userEnd = connStr.IndexOf(";", userIdx);
        //            if (userEnd > userIdx)
        //            {
        //                userId = connStr.Substring(userIdx + 8, userEnd - (userIdx + 8)).Trim();
        //            }
        //        }

        //        return $"{host} / {service} (User: {userId})";
        //    }
        //    catch
        //    {
        //        return "خطأ في قراءة إعدادات الاتصال";
        //    }
        //}
    }
}
