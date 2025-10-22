using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Net.Http;
using System.Net.Http.Json;
using MCE_Electronic_Orders.Auth;


namespace MCE_Electronic_Orders.Controllers
{
    public class Erp : MCEController
    {
        private readonly string _connectionString;
        private readonly ILogger<ItemsController> _logger;
        private readonly ModelContext _context;
        public Erp  (IConfiguration configuration, ILogger<ItemsController> logger, ModelContext context)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
            _context = context;
        }
        public async Task<IActionResult> Index()
        {
           await ErpRequest();
            return View();
        }
        private async Task ErpRequest()
        
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("Authorization", "Basic ZmE1MjQ1Yzc2MWRlZjI1OmJlMzg5NDliNWMzODk2Zg==");
           // client.DefaultRequestHeaders.Add("Content-Type", "application/json");

            try
            {
                using var connection = new OracleConnection(_connectionString);
                await connection.OpenAsync();

                using var command = connection.CreateCommand();
                command.CommandText = @"
SELECT  
    1 AS col1,
    'Cash Customer' AS customer_name,
    (pos.BRANCHNO || '-' || pos.POSNO) AS pos_profile,
    'mshdiefat@jaf.mil.jo' AS email,
    1 AS col5,
    MAX(dtl.RECEIPTNO) AS custom_mce_ref,
    TRUNC(pos.CREATED_DATE) AS posting_date,
    TO_CHAR(pos.CREATED_DATE, 'HH24:MI:SS') AS posting_time,
    1 AS col9,
    TRUNC(pos.CREATED_DATE) AS col10,
    'مجمع طارق التجاري - MCE' AS location,
    1 AS col12,
    pos.TOTAL AS total_amount,
    'cash' AS payment_type,
    pos.TOTAL AS total_amount2,
    '11335846' AS col16,
    1 AS col17,
    pos.TOTAL AS col18,
    'مجمع طارق التجاري - MCE' AS col19,
    'POS Invoice' AS invoice_type
FROM all_mce.TBL_IN_POSRECEIPT@warehouse pos
INNER JOIN all_mce.TBL_IN_POSRECEIPTDTL@warehouse dtl
    ON pos.BRANCHNO = dtl.BRANCHNO
   AND pos.CURYEAR = dtl.CURYEAR
   AND pos.POSNO = dtl.POSNO
   AND pos.RECEIPTNO = dtl.RECEIPTNO
WHERE ( pos.BRANCHNO = 233)
  AND ( pos.CURYEAR = 2025)
  AND ROWNUM < 10
GROUP BY 
    pos.BRANCHNO,
    pos.POSNO,
    TRUNC(pos.CREATED_DATE),
    TO_CHAR(pos.CREATED_DATE, 'HH24:MI:SS'),
    pos.TOTAL";


              


                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var invoice = new Root
                    {
                        data = new InvoiceData
                        {
                            docstatus = 1,
                            customer = reader["CUSTOMER_NAME"].ToString(),
                            pos_profile = reader["POS_PROFILE"].ToString(),
                            user = "mshdiefat@jaf.mil.jo",
                            is_pos = 1,
                            custom_mce_ref = reader["CUSTOM_MCE_REF"].ToString(),
                            posting_date = reader["POSTING_DATE"].ToString(),
                            Posting_time = reader["POSTING_TIME"].ToString(),
                            set_posting_time = 1,
                            due_date = reader["POSTING_DATE"].ToString(),
                            set_warehouse = "مجمع طارق التجاري - MCE",
                            update_stock = 1,
                            paid_amount = Convert.ToDecimal(reader["TOTAL_AMOUNT"]),
                            payments = new List<Payment>
                    {
                        new Payment
                        {
                            mode_of_payment = "cash",
                            amount = Convert.ToDecimal(reader["TOTAL_AMOUNT"])
                        }
                    },
                            items = new List<Item>
                    {
                        new Item
                        {
                            item_code = "11335846",
                            qty = 1,
                            rate = Convert.ToDecimal(reader["COL18"]) / 4,
                            amount = Convert.ToDecimal(reader["TOTAL_AMOUNT"]) / 4,
                            Warehouse = reader["COL19"].ToString()
                        }
                    },
                            doctype = "POS Invoice"
                        }
                    };

                    var response = await client.PostAsJsonAsync("https://192.168.70.64/api/resource/POS%20Invoice", invoice);
                    var result = await response.Content.ReadAsStringAsync();
                    Console.WriteLine(result);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }


        public class Payment
        {
            public string mode_of_payment { get; set; }
            public decimal amount { get; set; }
        }

        public class Item
        {
            public string item_code { get; set; }
            public int qty { get; set; }
            public decimal rate { get; set; }
            public decimal amount { get; set; }
            public string Warehouse { get; set; }
        }

        public class InvoiceData
        {
            public int docstatus { get; set; }
            public string customer { get; set; }
            public string pos_profile { get; set; }
            public string user { get; set; }
            public int is_pos { get; set; }
            public string custom_mce_ref { get; set; }
            public string posting_date { get; set; }
            public string Posting_time { get; set; }
            public int set_posting_time { get; set; }
            public string due_date { get; set; }
            public string set_warehouse { get; set; }
            public int update_stock { get; set; }
            public decimal paid_amount { get; set; }
            public List<Payment> payments { get; set; }
            public List<Item> items { get; set; }

            public string doctype { get; set; }
        }

        public class Root
        {
            public InvoiceData data { get; set; }
        }

    }
}
