using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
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
        public async Task<IActionResult> Index()
        {
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            bool canExplore = currentUser != null && (currentUser.USERTYPE == 3 || currentUser.BRANCHID == "990");
            
            if (canExplore)
            {
                ViewBag.Markets = await GetMarketsList();
                ViewBag.CanExploreAllMarkets = true;
            }
            return View(new List<ReceiptReportViewModel>());
        }

        private async Task<List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>> GetMarketsList()
        {
            var logger = HttpContext.RequestServices.GetService(typeof(ILogger<MarketHelper>)) as ILogger<MarketHelper>;
            var helper = new MarketHelper(GetConnectionString(), logger);
            return await helper.GetMarketsAsync();
        }
        //ش
        [HttpPost]
        public async Task<IActionResult> SearchReceipt(string receiptNo, DateTime? fromDate, DateTime? toDate, string marketCode)
        {
            List<ReceiptReportViewModel> results = new List<ReceiptReportViewModel>();
            
            // ✅ الحصول على بيانات المستخدم الحالي
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            bool canExplore = currentUser != null && (currentUser.USERTYPE == 3 || currentUser.BRANCHID == "990");

            if (canExplore)
            {
                ViewBag.Markets = await GetMarketsList();
                ViewBag.CanExploreAllMarkets = true;
            }

            try
            {
                string branchId = currentUser.BRANCHID;

                // إذا كان أدمن أو مستودع، يمكنه البحث بسوق آخر
                if (!string.IsNullOrEmpty(marketCode) && canExplore)
                {
                    branchId = marketCode;
                }

                using (var conn = new OracleConnection(GetConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand("COMMDIV.SP_SEARCH_RECEIPTS", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("p_receiptNo", OracleDbType.Varchar2).Value = (object)receiptNo ?? DBNull.Value;
                        cmd.Parameters.Add("p_fromDate", OracleDbType.Date).Value = (object)fromDate ?? DBNull.Value;
                        cmd.Parameters.Add("p_toDate", OracleDbType.Date).Value = (object)toDate ?? DBNull.Value;
                        cmd.Parameters.Add("p_branchId", OracleDbType.Varchar2).Value = (object)branchId ?? DBNull.Value;
                        cmd.Parameters.Add("p_result", OracleDbType.RefCursor, ParameterDirection.Output);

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
                                    CompanyName = reader["COMP_NAME"]?.ToString()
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

                    using (var cmd = new OracleCommand("commdiv.SP_GET_RECEIPT_ITEMS", conn))
                    {
                        cmd.CommandType = System.Data.CommandType.StoredProcedure;

                        // Input parameter
                        cmd.Parameters.Add("p_receiptNo", OracleDbType.Varchar2).Value = receiptNo;

                        // Output REF CURSOR
                        cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = System.Data.ParameterDirection.Output;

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
                                    ItemTotal = reader["ITEM_TOTAL"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["ITEM_TOTAL"])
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