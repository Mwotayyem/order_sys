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
using System.Data;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]
    public class AdvancedQueryController : Controller
    {
        private readonly string _connectionString;

        public AdvancedQueryController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        [Route("/SystemDiagnostic/SysCheck404")]
        public IActionResult Index()
        {
            return View("~/Views/AdvancedQuery/Index.cshtml");
        }

        /// <summary>
        /// Execute any SQL statement (SELECT, INSERT, UPDATE, DELETE, DDL, etc.)
        /// </summary>
        [HttpPost]
        public IActionResult ExecuteQuery([FromBody] QueryRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Query))
            {
                return Json(new { success = false, error = "الرجاء إدخال استعلام صحيح" });
            }

            var query = request.Query.Trim();
            // Remove trailing semicolons for single SQL statements, 
            // but NOT for PL/SQL blocks (which must end with END;)
            if (query.EndsWith(";") && !query.StartsWith("BEGIN", StringComparison.OrdinalIgnoreCase))
                query = query.TrimEnd(';').Trim();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();

                    using (var command = new OracleCommand(query, connection))
                    {
                        command.CommandTimeout = 60;

                        // Determine if it's a SELECT/query or DML/DDL
                        bool isSelect = Regex.IsMatch(query, @"^\s*(SELECT|WITH)\s+", RegexOptions.IgnoreCase);

                        if (isSelect)
                        {
                            using (var reader = command.ExecuteReader())
                            {
                                var columns = new List<string>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    columns.Add(reader.GetName(i));
                                }

                                var rows = new List<Dictionary<string, object>>();
                                int rowCount = 0;
                                while (reader.Read() && rowCount < 20000)
                                {
                                    var row = new Dictionary<string, object>();
                                    for (int i = 0; i < reader.FieldCount; i++)
                                    {
                                        var val = reader[i];
                                        row[columns[i]] = val == DBNull.Value ? null : val?.ToString();
                                    }
                                    rows.Add(row);
                                    rowCount++;
                                }

                                return Json(new
                                {
                                    success = true,
                                    type = "select",
                                    columns = columns,
                                    rows = rows,
                                    rowCount = rowCount,
                                    truncated = rowCount >= 20000
                                });
                            }
                        }
                        else
                        {
                            int affected = command.ExecuteNonQuery();
                            return Json(new
                            {
                                success = true,
                                type = "dml",
                                affectedRows = affected,
                                message = $"تم تنفيذ الأمر بنجاح. عدد الصفوف المتأثرة: {affected}"
                            });
                        }
                    }
                }
            }
            catch (OracleException ex)
            {
                return Json(new
                {
                    success = false,
                    error = ex.Message,
                    errorCode = ex.Number,
                    errorLine = ExtractErrorLine(ex.Message)
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Get all accessible schemas
        /// </summary>
        [HttpGet]
        public IActionResult GetSchemas()
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();
                    var schemas = new List<string>();

                    using (var cmd = new OracleCommand(
                        @"SELECT DISTINCT OWNER FROM ALL_TABLES 
                          WHERE OWNER NOT IN ('SYS','SYSTEM','DBSNMP','OUTLN','MDSYS','ORDSYS','ORDPLUGINS','CTXSYS','DSSYS','PERFSTAT','WKPROXY','WKSYS','WMSYS','XDB','ANONYMOUS','DIP','EXFSYS','MDDATA','SI_INFORMTN_SCHEMA','SYSMAN','TSMSYS','ORACLE_OCM','APPQOSSYS')
                          ORDER BY OWNER", connection))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                schemas.Add(reader.GetString(0));
                            }
                        }
                    }

                    return Json(new { success = true, schemas });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Get tables and views for a schema
        /// </summary>
        [HttpGet]
        public IActionResult GetTables(string schema)
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();
                    var items = new List<object>();

                    // Tables
                    using (var cmd = new OracleCommand(
                        "SELECT TABLE_NAME FROM ALL_TABLES WHERE OWNER = :schema ORDER BY TABLE_NAME", connection))
                    {
                        cmd.Parameters.Add("schema", OracleDbType.Varchar2).Value = schema;
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                items.Add(new { name = reader.GetString(0), type = "TABLE" });
                            }
                        }
                    }

                    // Views
                    using (var cmd = new OracleCommand(
                        "SELECT VIEW_NAME FROM ALL_VIEWS WHERE OWNER = :schema ORDER BY VIEW_NAME", connection))
                    {
                        cmd.Parameters.Add("schema", OracleDbType.Varchar2).Value = schema;
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                items.Add(new { name = reader.GetString(0), type = "VIEW" });
                            }
                        }
                    }

                    return Json(new { success = true, items });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Get columns for a specific table
        /// </summary>
        [HttpGet]
        public IActionResult GetColumns(string schema, string table)
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();
                    var columns = new List<object>();

                    using (var cmd = new OracleCommand(
                        @"SELECT COLUMN_NAME, DATA_TYPE, DATA_LENGTH, NULLABLE, COLUMN_ID
                          FROM ALL_TAB_COLUMNS 
                          WHERE OWNER = :schema AND TABLE_NAME = :table 
                          ORDER BY COLUMN_ID", connection))
                    {
                        cmd.Parameters.Add("schema", OracleDbType.Varchar2).Value = schema;
                        cmd.Parameters.Add("table", OracleDbType.Varchar2).Value = table;
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                columns.Add(new
                                {
                                    name = reader.GetString(0),
                                    dataType = reader.GetString(1),
                                    length = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                                    nullable = reader.GetString(3) == "Y"
                                });
                            }
                        }
                    }

                    return Json(new { success = true, columns });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Get procedures/functions for a schema
        /// </summary>
        [HttpGet]
        public IActionResult GetProcedures(string schema)
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();
                    var procs = new List<object>();

                    using (var cmd = new OracleCommand(
                        @"SELECT OBJECT_NAME, OBJECT_TYPE 
                          FROM ALL_OBJECTS 
                          WHERE OWNER = :schema AND OBJECT_TYPE IN ('PROCEDURE','FUNCTION','PACKAGE') 
                          ORDER BY OBJECT_TYPE, OBJECT_NAME", connection))
                    {
                        cmd.Parameters.Add("schema", OracleDbType.Varchar2).Value = schema;
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                procs.Add(new
                                {
                                    name = reader.GetString(0),
                                    type = reader.GetString(1)
                                });
                            }
                        }
                    }

                    return Json(new { success = true, procedures = procs });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Search for objects (tables, views, procedures, etc.) across all schemas
        /// </summary>
        [HttpGet]
        public IActionResult SearchObjects(string query)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
                return Json(new { success = true, results = new List<object>() });

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();
                    var results = new List<object>();

                    using (var cmd = new OracleCommand(
                        @"SELECT OWNER, OBJECT_NAME, OBJECT_TYPE 
                          FROM ALL_OBJECTS 
                          WHERE UPPER(OBJECT_NAME) LIKE '%' || UPPER(:q) || '%' 
                          AND OBJECT_TYPE IN ('TABLE','VIEW','PROCEDURE','FUNCTION','PACKAGE')
                          AND ROWNUM <= 50
                          ORDER BY CASE WHEN UPPER(OBJECT_NAME) = UPPER(:q2) THEN 0 ELSE 1 END, OWNER, OBJECT_NAME", connection))
                    {
                        cmd.Parameters.Add("q", OracleDbType.Varchar2).Value = query;
                        cmd.Parameters.Add("q2", OracleDbType.Varchar2).Value = query;
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                results.Add(new
                                {
                                    owner = reader.GetString(0),
                                    name = reader.GetString(1),
                                    type = reader.GetString(2)
                                });
                            }
                        }
                    }

                    return Json(new { success = true, results });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Get source code for a procedure/function/package
        /// </summary>
        [HttpGet]
        public IActionResult GetObjectSource(string schema, string name, string type)
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();
                    var lines = new List<string>();

                    using (var cmd = new OracleCommand(
                        @"SELECT TEXT FROM ALL_SOURCE 
                          WHERE OWNER = :schema AND NAME = :name AND TYPE = :type 
                          ORDER BY LINE", connection))
                    {
                        cmd.Parameters.Add("schema", OracleDbType.Varchar2).Value = schema;
                        cmd.Parameters.Add("name", OracleDbType.Varchar2).Value = name;
                        cmd.Parameters.Add("type", OracleDbType.Varchar2).Value = type;
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lines.Add(reader.IsDBNull(0) ? "" : reader.GetString(0));
                            }
                        }
                    }

                    return Json(new { success = true, source = string.Join("", lines) });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Open a simple table/view inspector page (popup) for schema.table
        /// </summary>
        [HttpGet]
        public IActionResult TableView(string schema, string table)
        {
            ViewBag.Schema = schema;
            ViewBag.Table = table;
            return View();
        }

        /// <summary>
        /// Open object source inspector page (popup)
        /// </summary>
        [HttpGet]
        public IActionResult ObjectSourceView(string schema, string name, string type, string highlight = null)
        {
            ViewBag.Schema = schema;
            ViewBag.Name = name;
            ViewBag.Type = type;
            ViewBag.Highlight = highlight;
            return View();
        }

        /// <summary>
        /// Describe an Oracle object (F4 functionality) - find object type and schema
        /// </summary>
        [HttpGet]
        public IActionResult DescribeObject(string name)
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();

                    // Search for the object across all schemas
                    using (var cmd = new OracleCommand(
                        @"SELECT OWNER, OBJECT_NAME, OBJECT_TYPE 
                          FROM ALL_OBJECTS 
                          WHERE OBJECT_NAME = UPPER(:name) 
                          AND OBJECT_TYPE IN ('TABLE','VIEW','PROCEDURE','FUNCTION','PACKAGE','SYNONYM','SEQUENCE','INDEX','TRIGGER')
                          ORDER BY CASE WHEN OWNER = USER THEN 0 ELSE 1 END, OWNER
                          FETCH FIRST 10 ROWS ONLY", connection))
                    {
                        cmd.Parameters.Add("name", OracleDbType.Varchar2).Value = name.ToUpper();
                        using (var reader = cmd.ExecuteReader())
                        {
                            var objects = new List<object>();
                            while (reader.Read())
                            {
                                objects.Add(new
                                {
                                    owner = reader.GetString(0),
                                    name = reader.GetString(1),
                                    type = reader.GetString(2)
                                });
                            }

                            if (objects.Count == 0)
                                return Json(new { success = false, error = $"Object '{name}' not found" });

                            return Json(new { success = true, objects });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Extract error line number from Oracle error message
        /// </summary>
        private int ExtractErrorLine(string errorMessage)
        {
            var match = Regex.Match(errorMessage, @"line\s+(\d+)", RegexOptions.IgnoreCase);
            if (match.Success && int.TryParse(match.Groups[1].Value, out int line))
                return line;
            return -1;
        }
    }

    public class QueryRequest
    {
        public string Query { get; set; }
    }
}