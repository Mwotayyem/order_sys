using DocumentFormat.OpenXml.Math;
using MCE_Electronic_Orders.Auth;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using static MCE_Electronic_Orders.Controllers.MarketSalesController;

namespace MCE_Electronic_Orders.Controllers
{
    public class Erp : MCEController
    {
        private readonly string _connectionString;
        private readonly ILogger<ItemsController> _logger;
        private readonly ModelContext _context;

        public Erp(IConfiguration configuration, ILogger<ItemsController> logger, ModelContext context)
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
            const int batchSize = 10_000;
            int totalCount = 0;
            var batch = new List<Dictionary<string, object?>>();

            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("Authorization", "Basic NzNlYjg1N2NiMDNkZjg4OmQ2NDE3MjY4NWNiNzMxNg==");

            try
            {
                using var connection = new OracleConnection(_connectionString);
                await connection.OpenAsync();

                using var command = connection.CreateCommand();
                command.CommandText = @"SELECT  
                                            pos.BRANCHNO AS market_id,
                                            'MCC001' AS nielsen_code,
                                            'مجمع اسواق السلام' AS market_description,
                                            TO_CHAR(pos.CREATED_DATE, 'yyyy-mm-dd HH24:MI:SS') AS date_timestamp,  
                                            'الاثنين' AS day,
                                            dtl.RECEIPTNO AS receipt_no, 
                                            pos.POSNO AS pos_no,
                                            dtl.ITEMNO AS item_code,
                                            dtl.BARCODE AS barcode,
                                            dtl.ITEMSHORTNAME AS item_description,
                                            dtl.ITEMPRICE AS sales_price,
                                            dtl.ITEMQTY AS quantity,
                                            ROUND(dtl.DISCOUNT / (dtl.TOTAL_PRICE * 100), 3) AS discount_percent,
                                            dtl.DISCOUNT AS discount_value,
                                            dtl.ITEMPRICE * dtl.ITEMQTY AS total_price,
                                            pos.TOTAL AS invoice_total,
                                            pos.TOTALQTY AS total_quantity,
                                            CASE
                                                WHEN pos.PAYVISATYPE LIKE '%VISA%' THEN 'VISA'
                                                ELSE 'CASH'
                                            END AS payment_method,
                                            '19-اغسطس -24' AS date_description,
                                            'InStore' AS billing_type
                                        FROM all_mce.TBL_IN_POSRECEIPT@warehouse pos
                                        INNER JOIN all_mce.TBL_IN_POSRECEIPTDTL@warehouse dtl
                                            ON pos.BRANCHNO = dtl.BRANCHNO
                                           AND pos.CURYEAR = dtl.CURYEAR
                                           AND pos.POSNO = dtl.POSNO
                                           AND pos.RECEIPTNO = dtl.RECEIPTNO
                                        WHERE pos.BRANCHNO = 140
                                          AND pos.CURYEAR = 2024";





                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    var row = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        row[reader.GetName(i).ToLower()] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                        batch.Add(row);
                        totalCount++;
                        Console.WriteLine($"✅ Sent batch of {batch.Count} rows. Total so far: {totalCount}");
                    }
                        
                    

                    if (batch.Count >= batchSize)
                    {
                        var body = SetContent(batch);
                        await SendBatchAsync("http://192.168.70.100/api/method/masar_mce_integration.api.pos_data_integration", body);

                        Console.WriteLine($"✅ Sent batch of {batch.Count} rows. Total so far: {totalCount}");
                        batch.Clear();
                    }
                }

                var content = SetContent("{}");
                await Task.Delay(60000);
                await SendBatchAsync("http://192.168.70.100/api/method/masar_mce_integration.api.pos_data_execution", content);

                // send remaining rows
                //if (batch.Count > 0)
                //{
                //    await SendBatchAsync(batch);
                //    Console.WriteLine($"✅ Sent final batch of {batch.Count} rows. Total sent: {totalCount}");
                //}
            }


            catch (Exception ex)
            {
                var x = totalCount++;
                Console.WriteLine($"❌ Error: {ex.Message}");
            }
        }

        private async Task SendBatchAsync(/*List<Dictionary<string, object>> batch,*/ string uri, StringContent content)
        {
            using var client = new HttpClient();

            //var json = JsonSerializer.Serialize(batch, new JsonSerializerOptions
            //{
            //    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            //    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            //});

            //var content = new StringContent(json, Encoding.UTF8, "application/json");
            //var content2 = new StringContent("{}", Encoding.UTF8, "application/json");

            var response = await client.PostAsync(uri, content);
            //var response2 = await client.PostAsync("http://192.168.70.100/api/method/masar_mce_integration.api.pos_data_execution", content2);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"❌ Failed batch: {response.StatusCode} - {error}");
            }
        }

        private StringContent SetContent(List<Dictionary<string, object>> batch)
        {
            //using var client = new HttpClient();

            var json = JsonSerializer.Serialize(batch, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

            //var content = new StringContent(json, Encoding.UTF8, "application/json");
            return new StringContent(json, Encoding.UTF8, "application/json");
        }

        private StringContent SetContent(string batch)
        {
            //using var client = new HttpClient();

            //var json = JsonSerializer.Serialize(batch, new JsonSerializerOptions
            //{
            //    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            //    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            //});

            //var content = new StringContent(json, Encoding.UTF8, "application/json");
            return new StringContent(batch, Encoding.UTF8, "application/json");
        }
    }
}
