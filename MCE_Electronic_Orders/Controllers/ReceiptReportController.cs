using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;

namespace MCE_Electronic_Orders.Controllers
{
    public class ReceiptReportController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly UserManager<AppUser> _userManager;

        public ReceiptReportController(IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _configuration = configuration;
            _userManager = userManager;
        }

        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection");
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SearchReceipt(string receiptNo, DateTime? fromDate, DateTime? toDate)
        {
            List<ReceiptReportViewModel> results = new List<ReceiptReportViewModel>();

            try
            {
                AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
                string branchId = currentUser.BRANCHID;

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    // بيانات الوصل
                    string queryMaster = @"
SELECT RECIPT_NO, ENT_DATE, RECIPT_FLAG, NUM_OF_PRINT, PRINT_DATE, VOUCHER_DATE, NOTES, STORE
FROM BRANCHES.RECIPTS_MASTER
WHERE 1=1";

                    if (!string.IsNullOrEmpty(receiptNo))
                    {
                        queryMaster += " AND RECIPT_NO = :p_receiptNo";
                    }
                    else if (fromDate.HasValue && toDate.HasValue)
                    {
                        queryMaster += " AND TRUNC(ENT_DATE) BETWEEN :d1 AND :d2";
                    }

                    using (var cmd = new OracleCommand(queryMaster, conn))
                    {
                        if (!string.IsNullOrEmpty(receiptNo)) cmd.Parameters.Add("p_receiptNo", receiptNo);
                        else if (fromDate.HasValue && toDate.HasValue)
                        {
                            cmd.Parameters.Add("d1", fromDate.Value);
                            cmd.Parameters.Add("d2", toDate.Value);
                        }

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                results.Add(new ReceiptReportViewModel
                                {
                                    ReceiptNo = reader["RECIPT_NO"]?.ToString(),
                                    EnterDate = reader["ENT_DATE"] == DBNull.Value ? null : Convert.ToDateTime(reader["ENT_DATE"]),
                                    ReceiptStatus = reader["RECIPT_FLAG"] == DBNull.Value ? "-" :
                                                    reader["RECIPT_FLAG"].ToString() == "1" ? "مطبوع" :
                                                    reader["RECIPT_FLAG"].ToString() == "2" ? "محول إلى فاتورة" :
                                                    reader["RECIPT_FLAG"].ToString() == "3" ? "ملغي" : "-",
                                    NumOfPrint = reader["NUM_OF_PRINT"] == DBNull.Value ? null : Convert.ToInt32(reader["NUM_OF_PRINT"]),
                                    PrintDate = reader["PRINT_DATE"] == DBNull.Value ? null : Convert.ToDateTime(reader["PRINT_DATE"]),
                                    VoucherDate = reader["VOUCHER_DATE"] == DBNull.Value ? null : Convert.ToDateTime(reader["VOUCHER_DATE"]),
                                    Notes = reader["NOTES"]?.ToString(),
                                    Store = reader["STORE"]?.ToString()
                                });
                            }
                        }
                    }

                    // جلب مواد الوصل لكل وصل موجود
                    foreach (var receipt in results)
                    {
                        string queryItems = @"
SELECT ITEM_CODE, ITEM_QTY, ITEM_SALE_PRICE, ITEM_AQABA_PRICE
FROM BRANCHES.RECIPTS_DTL
WHERE RECIPT_NO = :p_receiptNo";

                        using (var cmdItems = new OracleCommand(queryItems, conn))
                        {
                            cmdItems.Parameters.Add("p_receiptNo", receipt.ReceiptNo);

                            using (var reader = await cmdItems.ExecuteReaderAsync())
                            {
                                List<ReceiptItemViewModel> items = new List<ReceiptItemViewModel>();
                                while (await reader.ReadAsync())
                                {
                                    items.Add(new ReceiptItemViewModel
                                    {
                                        ItemCode = reader["ITEM_CODE"]?.ToString(),
                                        ItemQty = reader["ITEM_QTY"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["ITEM_QTY"]),
                                        ItemSalePrice = reader["ITEM_SALE_PRICE"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["ITEM_SALE_PRICE"]),
                                        ItemAqabaPrice = reader["ITEM_AQABA_PRICE"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["ITEM_AQABA_PRICE"])
                                    });
                                }
                                receipt.Items = items;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
            }

            return View("Index", results);
        }
    }
}
