using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
using MCE_Electronic_Orders.Auth;

using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]
    public class OracleQueryController : Controller
    {
        private readonly string _connectionString;

        public OracleQueryController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public IActionResult Index()
        {
            return View(new QueryViewModel());
        }

        private bool IsQuerySafe(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return false;

            // تنظيف الاستعلام
            query = Regex.Replace(query, @"--.*$", "", RegexOptions.Multiline);
            query = Regex.Replace(query, @"/\*.*?\*/", "", RegexOptions.Singleline);
            query = query.Trim();

            // التحقق من أن الاستعلام يبدأ بـ SELECT
            if (!Regex.IsMatch(query, @"^\s*SELECT\s+", RegexOptions.IgnoreCase))
            {
                return false;
            }

            // قائمة بالأنماط الخطرة
            string[] dangerousPatterns = new[]
            {
                @"\bUPDATE\b",
                @"\bDELETE\b",
                @"\bINSERT\b",
                @"\bMERGE\b",
                @"\bTRUNCATE\b",
                @"\bDROP\b",
                @"\bALTER\b",
                @"\bCREATE\b",
                @"\bREPLACE\b",
                @"\bGRANT\b",
                @"\bREVOKE\b",
                @"\bBEGIN\b",
                @"\bDECLARE\b",
                @"\bEXECUTE\b",
                @"\bEXEC\b",
                @"\bWHERE\s+[\d\s]*=\s*[\d\s]*\b", // منع WHERE 1=1 وما شابه
                @"\bOR\s+[\d\s]*=\s*[\d\s]*\b",     // منع OR 1=1 وما شابه
                @"\bAND\s+[\d\s]*=\s*[\d\s]*\b",    // منع AND 1=1 وما شابه
                @";\s*SELECT",                      // منع الاستعلامات المتعددة
                @"UNION\s+SELECT",                  // منع UNION SELECT
                @"UNION\s+ALL\s+SELECT",            // منع UNION ALL SELECT
                @"INTO\s+NEW",                      // منع INTO NEW
                @"INTO\s+OUTFILE",                  // منع INTO OUTFILE
                @"INTO\s+DUMPFILE",                 // منع INTO DUMPFILE
                @"--",                              // منع التعليقات بشكل نهائي
                @"/\*",                             // منع تعليقات متعددة الأسطر
                @"\*/",                             // منع إغلاق التعليقات
                @"xp_",                             // منع الإجراءات المخزنة الخطرة
                @"sp_"                              // منع الإجراءات المخزنة القياسية
            };

            // التحقق من عدم وجود أنماط خطرة
            foreach (var pattern in dangerousPatterns)
            {
                if (Regex.IsMatch(query, pattern, RegexOptions.IgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        [HttpPost]
        public IActionResult ExecuteQuery(QueryViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Query))
            {
                model.ErrorMessage = "الرجاء إدخال استعلام صحيح";
                return View("Index", model);
            }

            if (!IsQuerySafe(model.Query))
            {
                model.ErrorMessage = "الاستعلام غير آمن أو غير مسموح به. يرجى استخدام استعلام SELECT بسيط فقط.";
                return View("Index", model);
            }

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();

                    using (var command = new OracleCommand(model.Query, connection))
                    {
                        command.CommandTimeout = 30; // مهلة 30 ثانية

                        using (var reader = command.ExecuteReader(System.Data.CommandBehavior.SequentialAccess))
                        {
                            var results = new List<Dictionary<string, object>>();
                            var rowCount = 0;
                            while (reader.Read() && rowCount < 1000) // تحديد عدد النتائج
                            {
                                var row = new Dictionary<string, object>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    row[reader.GetName(i)] = reader[i] ?? DBNull.Value;
                                }
                                results.Add(row);
                                rowCount++;
                            }
                            model.Results = results;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                model.ErrorMessage = $"خطأ في تنفيذ الاستعلام: {ex.Message}";
            }

            return View("Index", model);
        }
    }
}