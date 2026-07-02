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
                            // Map column indices dynamically (case-insensitive)
                            var colMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                            for (int i = 0; i < reader.FieldCount; i++)
                                colMap[reader.GetName(i)] = i;

                            _logger.LogInformation("Columns returned: {cols}", string.Join(", ", colMap.Keys));

                            int rowCount = 0;
                            while (await reader.ReadAsync())
                            {
                                rowCount++;
                                var item = new DistributionAnalysisItem();
                                string currentFieldName = "";
                                try
                                {
                                    currentFieldName = "ItemName (ITEMNAME)";
                                    item.ItemName = SafeGetString(reader, colMap, "ITEMNAME");

                                    currentFieldName = "ItemCode (ITEMCODE)";
                                    item.ItemCode = SafeGetString(reader, colMap, "ITEMCODE");

                                    currentFieldName = "Net (صافي)";
                                    item.Net = SafeGetDecimal(reader, colMap, "صافي");

                                    currentFieldName = "AveragePrice (AVERAGEPRICE)";
                                    item.AveragePrice = SafeGetDecimal(reader, colMap, "AVERAGEPRICE");

                                    currentFieldName = "Disbursed (صرف)";
                                    item.Disbursed = SafeGetDecimal(reader, colMap, "صرف");

                                    currentFieldName = "Returned (مرتجع)";
                                    item.Returned = SafeGetDecimal(reader, colMap, "مرتجع");

                                    currentFieldName = "AutoRollForwardTo (تدوير اليه)";
                                    item.AutoRollForwardTo = SafeGetDecimal(reader, colMap, "تدوير اليه");

                                    currentFieldName = "AutoRollForwardFrom (تدوير منه)";
                                    item.AutoRollForwardFrom = SafeGetDecimal(reader, colMap, "تدوير منه");
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError(ex, "Detailed Cast Error at row {row}, field {field}", rowCount, currentFieldName);

                                    ModelState.AddModelError("", $"خطأ في تحويل البيانات (Cast Error) عند الصف رقم {rowCount} عند محاولة قراءة الحقل '{currentFieldName}': {ex.Message}");
                                    ModelState.AddModelError("", "القيم وأنواع البيانات المرجعة في هذا الصف هي:");
                                    for (int i = 0; i < reader.FieldCount; i++)
                                    {
                                        var name = reader.GetName(i);
                                        string val = "Error reading value";
                                        string type = "Unknown";
                                        try
                                        {
                                            val = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i)?.ToString();
                                            type = reader.IsDBNull(i) ? "N/A" : reader.GetFieldType(i).Name;
                                        }
                                        catch (Exception castEx)
                                        {
                                            val = $"CastError: {castEx.Message}";
                                            try
                                            {
                                                var rawOracleVal = reader.GetOracleValue(i);
                                                type = $"OracleType: {rawOracleVal?.GetType().Name}";
                                                val = rawOracleVal?.ToString();
                                            }
                                            catch { }
                                        }
                                        ModelState.AddModelError("", $"- {name} = '{val}' (نوع البيانات: {type})");
                                    }
                                    break; // Stop reading further to display the error with the rows read so far
                                }

                                model.Items.Add(item);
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

        // ===== Helper: safe string read =====
        private string SafeGetString(OracleDataReader reader, Dictionary<string, int> colMap, string colName)
        {
            if (!colMap.TryGetValue(colName, out int idx)) return null;
            if (reader.IsDBNull(idx)) return null;
            var val = reader.GetValue(idx);
            return val?.ToString();
        }

        private decimal SafeGetDecimal(OracleDataReader reader, Dictionary<string, int> colMap, string colName)
        {
            if (!colMap.TryGetValue(colName, out int idx)) return 0m;
            if (reader.IsDBNull(idx)) return 0m;
            try
            {
                // Use GetOracleDecimal to avoid Specified Cast Is Not Valid errors on numeric columns
                var od = reader.GetOracleDecimal(idx);
                if (od.IsNull) return 0m;

                try
                {
                    return od.Value;
                }
                catch
                {
                    // If od.Value throws due to overflow/precision (more than 28 digits), round it to 8 decimal places
                    return OracleDecimal.Round(od, 8).Value;
                }
            }
            catch (Exception ex)
            {
                try
                {
                    // Fallback if GetOracleDecimal fails
                    var raw = reader.GetValue(idx);
                    if (raw == DBNull.Value || raw == null) return 0m;
                    return Convert.ToDecimal(raw);
                }
                catch
                {
                    _logger.LogWarning(ex, "Failed to cast column {colName} to decimal. Returning 0.", colName);
                    return 0m;
                }
            }
        }

        // ===== Helper: Parse and mask connection string =====
        //private string GetMaskedConnectionDetails(string connStr)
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
