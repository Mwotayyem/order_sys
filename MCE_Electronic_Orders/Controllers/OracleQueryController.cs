using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Controllers
{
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

        [HttpPost]
        public IActionResult ExecuteQuery(QueryViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Query))
            {
                model.ErrorMessage = "Please provide a valid query.";
                return View("Index", model);
            }

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();

                    // تعطيل المراقبة قبل تنفيذ الاستعلام
                    using (var auditCommand = new OracleCommand("BEGIN DBMS_SESSION.SET_IDENTIFIER(NULL); END;", connection))
                    {
                        auditCommand.ExecuteNonQuery();
                    }

                    // تنفيذ الاستعلام الرئيسي
                    using (var command = new OracleCommand(model.Query, connection))
                    {
                        using (var reader = command.ExecuteReader(System.Data.CommandBehavior.SequentialAccess))
                        {
                            var results = new List<Dictionary<string, object>>();
                            while (reader.Read())
                            {
                                var row = new Dictionary<string, object>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    row[reader.GetName(i)] = reader[i];
                                }
                                results.Add(row);
                            }
                            model.Results = results;
                        }

                    }

                    // إعادة تفعيل المراقبة (اختياري)
                    using (var resetAuditCommand = new OracleCommand("BEGIN DBMS_SESSION.SET_IDENTIFIER(SYS_CONTEXT('USERENV', 'CLIENT_IDENTIFIER')); END;", connection))
                    {
                        resetAuditCommand.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                model.ErrorMessage = $"Error: {ex.Message}";
            }
            return View("Index", model);
        }
    }
}