using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Linq;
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
            return View(new List<ReceiptReportViewModel>());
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

                    // ✅ الاستعلام مع اسم الشركة
                    string queryMaster = @"
SELECT 
    RM.RECIPT_NO, 
    RM.ENT_DATE, 
    RM.RECIPT_FLAG, 
    RM.NUM_OF_PRINT, 
    RM.PRINT_DATE, 
    RM.VOUCHER_DATE, 
    RM.NOTES, 
    RM.STORE,
    RM.SUPPLIER_NO,
    C.COMP_NAME
FROM BRANCHES.RECIPTS_MASTER RM
LEFT JOIN COMMDIV.COMPANIES C ON RM.SUPPLIER_NO = C.COMP_CODE
WHERE 1=1";

                    if (!string.IsNullOrEmpty(receiptNo))
                    {
                        queryMaster += " AND RM.RECIPT_NO = :p_receiptNo";
                    }
                    else if (fromDate.HasValue && toDate.HasValue)
                    {
                        queryMaster += " AND TRUNC(RM.ENT_DATE) BETWEEN :d1 AND :d2";
                    }

                    using (var cmd = new OracleCommand(queryMaster, conn))
                    {
                        if (!string.IsNullOrEmpty(receiptNo))
                        {
                            cmd.Parameters.Add("p_receiptNo", receiptNo);
                        }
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
                                    Store = reader["STORE"]?.ToString(),
                                    SupplierNo = reader["SUPPLIER_NO"]?.ToString(),
                                    CompanyName = reader["COMP_NAME"]?.ToString(),
                                    Items = new List<ReceiptItemViewModel>()
                                });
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


        // ✅ دالة جديدة لجلب المواد عبر AJAX
        [HttpGet]
        public async Task<IActionResult> GetReceiptItems(string receiptNo)
        {
            List<ReceiptItemViewModel> items = new List<ReceiptItemViewModel>();
            decimal totalAmount = 0;

            try
            {
                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();

                    string queryItems = @"
SELECT ITEM_CODE, ITEM_QTY, ITEM_SALE_PRICE, ITEM_AQABA_PRICE
FROM BRANCHES.RECIPTS_DTL
WHERE RECIPT_NO = :p_receiptNo";

                    using (var cmd = new OracleCommand(queryItems, conn))
                    {
                        cmd.Parameters.Add("p_receiptNo", receiptNo);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var itemQty = reader["ITEM_QTY"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["ITEM_QTY"]);
                                var itemPrice = reader["ITEM_SALE_PRICE"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["ITEM_SALE_PRICE"]);

                                var item = new ReceiptItemViewModel
                                {
                                    ItemCode = reader["ITEM_CODE"]?.ToString(),
                                    ItemQty = itemQty,
                                    ItemSalePrice = itemPrice,
                                    ItemAqabaPrice = reader["ITEM_AQABA_PRICE"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["ITEM_AQABA_PRICE"]),
                                    ItemTotal = itemQty * itemPrice
                                };

                                items.Add(item);
                                totalAmount += item.ItemTotal;
                            }
                        }
                    }
                }

                return Json(new { success = true, items = items, totalAmount = totalAmount });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}