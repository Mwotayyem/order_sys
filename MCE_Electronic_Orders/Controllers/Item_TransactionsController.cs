using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.TeamFoundation.TestManagement.WebApi;
using DocumentFormat.OpenXml.Spreadsheet;
using System.Data;
using Oracle.ManagedDataAccess.Types;

namespace MCE_Electronic_Orders.Controllers
{
  
    public class Item_TransactionsController : Controller
    {

        private readonly ModelContext _context;
        private readonly IConfiguration _configuration;


        public Item_TransactionsController(ModelContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;

        }

        // GET: Item_Transactions

        public IActionResult Index(ItemsTotalTransaction TT)
        {
            var datenow = Convert.ToDateTime("12/04/2023");
            var STORE_CHECK_ITEMS = _context.StoreCheckItemsHds.Where(c => c.Enterdate >= datenow).Count();
            ViewData["STORE_CHECK_ITEMS"] = STORE_CHECK_ITEMS;

            var MARKET_BRANCH = _context.MarketBranchHds.Where(c => c.CreatedDate >= datenow).Count();
            ViewData["MARKET_BRANCH"] = MARKET_BRANCH;


            var ELECTRONIC_DESTRIBUTIONS = _context.ElDstpOrderHds.Where(c => c.DstpCreateDate >= datenow).Count();
            ViewData["ELECTRONIC_DESTRIBUTIONS"] = ELECTRONIC_DESTRIBUTIONS;

            var VOUCHERS = _context.OrdersVoucherMasters.Where(c => c.DateTrn >= datenow).Count();
            ViewData["VOUCHERS"] = VOUCHERS;

            return View("Index");
            //return View(Get_Master_Details_Companies(TT, TT.ItemNo));
        }


        public IActionResult Index2(string ItemNo)
        {

            return View("Index", Get_Master_Details_Companies(ItemNo));
        }



        public ItemsTotalTransaction Get_Master_Details_Companies(ItemsTotalTransaction TT, string ItemNo)
        {
            try
            {
                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.COST_PRICE }).Where(m => m.ItemCode == ItemNo).Max(d => d.AgrmntNo);
                var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode, o.COST_PRICE }).Where(m => m.ItemCode == ItemNo && m.AgrmntNo == _AggNo);

                List<ItemsTotalTransaction> query = (from d in _context.ItemsTotalTransactions
                                                     join h in _context.CommdivViews on d.ItemNo equals h.ItemCode
                                                     select d).ToList();



                //var query = (from d in _context.ItemsTotalTransactions
                //             join h in _context.CommdivViews on d.ItemNo equals h.ItemCode
                //             select new
                //             {
                //                 ItemNo = h.ItemCode,
                //                 ItmName = h.FullName,
                //                 OriginalQty = d.OriginalQty,
                //                 DamagedQty = d.DamagedQty,
                //                 NetQty = d.NetQty,
                //                 LimitQty = d.LimitQty
                //             }).ToList();


                if (ItemNo != null)
                {

                    var model = new ItemsTotalTransaction()
                    {
                        ItemsTotal_Collections = query.Where(o => o.ItemNo == ItemNo).ToList()
                    };
                    return model;
                    //return View(await _Item.SingleOrDefaultAsync());

                }
                else
                {
                    var model = new ItemsTotalTransaction()
                    {
                        ItemsTotal_Collections = query.Take(1)
                    };
                    return model;
                }

            }
            catch (Exception ex)
            {
                var model = new ItemsTotalTransaction()
                {
                    ItemsTotal_Collections = _context.ItemsTotalTransactions.ToList()
                };

                return model;

            }

        }


        [HttpPost]
        public JsonResult Get_Master_Details_Companies(string ItemNo)
        {
            try
            {

                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.COST_PRICE }).Where(m => m.ItemCode == ItemNo).Max(d => d.AgrmntNo);
                var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode, o.COST_PRICE }).Where(m => m.ItemCode == ItemNo && m.AgrmntNo == _AggNo);

                var query = (from d in _context.ItemsTotalTransactions
                             join h in _context.CommdivViews on d.ItemNo equals h.ItemCode
                             select new
                             {
                                 ItemNo = h.ItemCode,
                                 ItmName = h.FullName,
                                 OriginalQty = d.OriginalQty,
                                 DamagedQty = d.DamagedQty,
                                 NetQty = d.NetQty,
                                 LimitQty = d.LimitQty
                             }).Where(i => i.ItemNo == ItemNo).Distinct().ToList();


                if (query.Count() > 0)
                {
                    return new JsonResult(query.ToList());
                }
                else
                {
                    return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);


                }



                //if (ItemNo != null)
                //{
                //    var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.COST_PRICE }).Where(m => m.ItemCode.Contains(ItemNo)).Max(d => d.AgrmntNo);
                //    var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode, o.COST_PRICE }).Where(m => m.ItemCode == ItemNo && m.AgrmntNo == _AggNo);

                //    var model = new ItemsTotalTransaction()
                //    {
                //        ItemsTotal_Collections = _context.ItemsTotalTransactions.Where(o => o.ItemNo == ItemNo).ToList()
                //    };
                //    return model;
                //    //return View(await _Item.SingleOrDefaultAsync());

                //}
                //else
                //{
                //    var model = new ItemsTotalTransaction()
                //    {
                //        ItemsTotal_Collections = _context.ItemsTotalTransactions.ToList()
                //    };
                //    return model;
                //}

            }
            catch (Exception ex)
            {
                return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);
            }

        }

        // GET: Item_Transactions/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemsTotalTransaction = await _context.ItemsTotalTransactions
                .FirstOrDefaultAsync(m => m.ItemNo == id);
            if (itemsTotalTransaction == null)
            {
                return NotFound();
            }

            return View(itemsTotalTransaction);
        }

        // GET: Item_Transactions/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Item_Transactions/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ItemNo,OriginalQty,DamagedQty,NetQty,LimitQty")] ItemsTotalTransaction itemsTotalTransaction)
        {
            if (ModelState.IsValid)
            {
                _context.Add(itemsTotalTransaction);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(itemsTotalTransaction);
        }

        // GET: Item_Transactions/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemsTotalTransaction = await _context.ItemsTotalTransactions.FindAsync(id);
            if (itemsTotalTransaction == null)
            {
                return NotFound();
            }
            return View(itemsTotalTransaction);
        }

        // POST: Item_Transactions/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("ItemNo,OriginalQty,DamagedQty,NetQty,LimitQty")] ItemsTotalTransaction itemsTotalTransaction)
        {
            if (id != itemsTotalTransaction.ItemNo)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(itemsTotalTransaction);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ItemsTotalTransactionExists(itemsTotalTransaction.ItemNo))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(itemsTotalTransaction);
        }

        // GET: Item_Transactions/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemsTotalTransaction = await _context.ItemsTotalTransactions
                .FirstOrDefaultAsync(m => m.ItemNo == id);
            if (itemsTotalTransaction == null)
            {
                return NotFound();
            }

            return View(itemsTotalTransaction);
        }

        // POST: Item_Transactions/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var itemsTotalTransaction = await _context.ItemsTotalTransactions.FindAsync(id);
            _context.ItemsTotalTransactions.Remove(itemsTotalTransaction);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ItemsTotalTransactionExists(string id)
        {
            return _context.ItemsTotalTransactions.Any(e => e.ItemNo == id);
        }

        [HttpPost]
        public IActionResult SEARCH([FromForm] string[] selectedMarkets, string itemNo, int? year,
    DateTime? startDate, DateTime? endDate, string agrmntNo, int pageSize = 500, int pageNumber = 1)
        {
            if (string.IsNullOrEmpty(itemNo) && string.IsNullOrEmpty(agrmntNo))
            {
                TempData["ErrorMessage"] = "الرجاء إدخال رقم المادة أو رقم الاتفاقية";
                return View("Search");
            }

            List<MarketDataModel> data = new List<MarketDataModel>();
            int totalRecords = 0;
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            // معالجة رقم الاتفاقية للحصول على أرقام المواد
            if (!string.IsNullOrEmpty(agrmntNo))
            {
                var items = _context.CommdivViews
                    .Where(m => m.AgrmntNo == agrmntNo)
                    .Select(o => o.ItemCode)
                    .ToList();

                if (items.Any())
                {
                    itemNo = string.Join(",", items);
                }
                else
                {
                    TempData["ErrorMessage"] = "لم يتم العثور على مواد لهذه الاتفاقية";
                    return RedirectToAction("SEARCH");
                }
            }

            // تعيين التواريخ الافتراضية إذا لم يتم توفيرها
            startDate = startDate ?? DateTime.MinValue;
            endDate = endDate ?? DateTime.MaxValue;

            // تحويل مصفوفة الأسواق إلى سلسلة مفصولة بفواصل
            string marketsString = string.Join(",", selectedMarkets);

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                try
                {
                    connection.Open();

                    using (OracleCommand command = new OracleCommand())
                    {
                        command.Connection = connection;
                        command.CommandText = "BEGIN MARKETSDATA.GET_SALES_DATA_BATCH_PROC(:itemNo, :marketList, :startDate, :endDate, :pageSize, :pageNumber, :totalRecords, :result); END;";
                        command.CommandType = CommandType.Text;
                        command.BindByName = true;

                        // إضافة مدة انتظار أطول لتنفيذ الاستعلام
                        command.CommandTimeout = 180; // 3 دقائق

                        OracleParameter resultParam = new OracleParameter("result", OracleDbType.RefCursor);
                        resultParam.Direction = ParameterDirection.Output;
                        command.Parameters.Add(resultParam);

                        OracleParameter totalParam = new OracleParameter("totalRecords", OracleDbType.Int32);
                        totalParam.Direction = ParameterDirection.Output;
                        command.Parameters.Add(totalParam);

                        command.Parameters.Add(new OracleParameter("itemNo", OracleDbType.Varchar2) { Value = itemNo });
                        command.Parameters.Add(new OracleParameter("marketList", OracleDbType.Varchar2) { Value = marketsString });
                        command.Parameters.Add(new OracleParameter("startDate", OracleDbType.Date) { Value = startDate ?? DateTime.MinValue });
                        command.Parameters.Add(new OracleParameter("endDate", OracleDbType.Date) { Value = endDate ?? DateTime.MaxValue });
                        command.Parameters.Add(new OracleParameter("pageSize", OracleDbType.Int32) { Value = pageSize });
                        command.Parameters.Add(new OracleParameter("pageNumber", OracleDbType.Int32) { Value = pageNumber });

                        command.ExecuteNonQuery();

                        // الحصول على إجمالي عدد السجلات
                        totalRecords = Convert.ToInt32(totalParam.Value.ToString());

                        OracleDataReader reader = ((OracleRefCursor)resultParam.Value).GetDataReader();

                        while (reader.Read())
                        {
                            var marketData = new MarketDataModel
                            {
                                MARKET_ID = reader["MARKET_ID"]?.ToString(),
                                MARKET_NAME = reader["MARKET_NAME"]?.ToString(),
                                CURYEAR = reader["CURYEAR"] != DBNull.Value ? Convert.ToInt32(reader["CURYEAR"]) : 0,
                                ITEMNO = reader["ITEMNO"]?.ToString(),
                                ITEMSHORTNAME = reader["ITEMSHORTNAME"]?.ToString(),
                                SaleQt = reader["SaleQt"] != DBNull.Value ? Convert.ToDecimal(reader["SaleQt"]) : 0,
                                ReturnQt = reader["ReturnQt"] != DBNull.Value ? Convert.ToDecimal(reader["ReturnQt"]) : 0,
                                ITEMQTY = reader["ITEMQTY"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMQTY"]) : 0,
                                ITEMPRICE = reader["ITEMPRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMPRICE"]) : 0,
                                TOTAL_PRICE = reader["TOTAL_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["TOTAL_PRICE"]) : 0,
                                DISCOUNT = reader["DISCOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["DISCOUNT"]) : 0,
                                FINAL_DISCOUNT = reader["FINAL_DISCOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["FINAL_DISCOUNT"]) : 0
                            };
                            data.Add(marketData);
                        }
                        reader.Close();

                        // إعداد بيانات التصفيح لعرضها في الواجهة
                        ViewBag.TotalRecords = totalRecords;
                        ViewBag.PageSize = pageSize;
                        ViewBag.CurrentPage = pageNumber;
                        ViewBag.TotalPages = (int)Math.Ceiling((double)totalRecords / pageSize);

                        // حفظ معايير البحث للتنقل بين الصفحات
                        ViewBag.SelectedMarkets = selectedMarkets;
                        ViewBag.ItemNo = itemNo;
                        ViewBag.Year = year;
                        ViewBag.StartDate = startDate;
                        ViewBag.EndDate = endDate;
                        ViewBag.AgrmntNo = agrmntNo;
                    }
                }
                catch (Exception ex)
                {
                    // تسجيل معلومات الخطأ المفصلة
                    var detailedError = $"خطأ: {ex.Message}\n" +
                                        $"نوع الخطأ: {ex.GetType().Name}\n" +
                                        $"مكان الخطأ: {ex.StackTrace}";

                    if (ex is OracleException oracleEx)
                    {
                        detailedError += $"\nرقم خطأ أوراكل: {oracleEx.Number}\n" +
                                          $"مصدر الخطأ: {oracleEx.Source}\n" +
                                          $"خطأ قاعدة البيانات: {oracleEx.Message}";
                    }

                    if (ex.InnerException != null)
                    {
                        detailedError += $"\nخطأ داخلي: {ex.InnerException.Message}\n" +
                                          $"تفاصيل الخطأ الداخلي: {ex.InnerException.StackTrace}";
                    }

                    Console.WriteLine(detailedError);
                    TempData["ErrorMessage"] = detailedError;
                }
            }

            return View(data);
        }

        //        [HttpPost]
        //        public IActionResult SEARCH([FromForm] string[] selectedMarkets, string itemNo, int? year,
        //DateTime? startDate, DateTime? endDate, string agrmntNo)
        //        {
        //            if (string.IsNullOrEmpty(itemNo) && string.IsNullOrEmpty(agrmntNo))
        //            {
        //                TempData["ErrorMessage"] = "الرجاء إدخال رقم المادة أو رقم الاتفاقية";
        //                return View("Search");
        //            }

        //            List<MarketDataModel> data = new List<MarketDataModel>();
        //            string connectionString = _configuration.GetConnectionString("DefaultConnection");

        //            // معالجة رقم الاتفاقية للحصول على أرقام المواد
        //            if (!string.IsNullOrEmpty(agrmntNo))
        //            {
        //                var items = _context.CommdivViews
        //                    .Where(m => m.AgrmntNo == agrmntNo)
        //                    .Select(o => o.ItemCode)
        //                    .ToList();

        //                if (items.Any())
        //                {
        //                    itemNo = string.Join(",", items);
        //                }
        //                else
        //                {
        //                    TempData["ErrorMessage"] = "لم يتم العثور على مواد لهذه الاتفاقية";
        //                    return RedirectToAction("SEARCH");
        //                }
        //            }

        //            // تعيين التواريخ الافتراضية إذا لم يتم توفيرها
        //            startDate = startDate ?? DateTime.MinValue;
        //            endDate = endDate ?? DateTime.MaxValue;

        //            // تحويل مصفوفة الأسواق إلى سلسلة مفصولة بفواصل
        //            string marketsString = string.Join(",", selectedMarkets);

        //            using (OracleConnection connection = new OracleConnection(connectionString))
        //            {
        //                try
        //                {
        //                    connection.Open();

        //                    using (OracleCommand command = new OracleCommand())
        //                    {
        //                        command.Connection = connection;
        //                        // تغيير استدعاء الفنكشن إلى استدعاء البروسيجر
        //                        command.CommandText = "BEGIN MARKETSDATA.GET_SALES_DATA_BATCH_PROC(:itemNo, :marketList, :startDate, :endDate, :result); END;";
        //                        command.CommandType = CommandType.Text;
        //                        command.BindByName = true;

        //                        OracleParameter resultParam = new OracleParameter("result", OracleDbType.RefCursor);
        //                        resultParam.Direction = ParameterDirection.Output;
        //                        command.Parameters.Add(resultParam);

        //                        command.Parameters.Add(new OracleParameter("itemNo", OracleDbType.Varchar2) { Value = itemNo });
        //                        command.Parameters.Add(new OracleParameter("marketList", OracleDbType.Varchar2) { Value = marketsString });
        //                        command.Parameters.Add(new OracleParameter("startDate", OracleDbType.Date) { Value = startDate ?? DateTime.MinValue });
        //                        command.Parameters.Add(new OracleParameter("endDate", OracleDbType.Date) { Value = endDate ?? DateTime.MaxValue });

        //                        command.ExecuteNonQuery();

        //                        OracleDataReader reader = ((OracleRefCursor)resultParam.Value).GetDataReader();

        //                        while (reader.Read())
        //                        {
        //                            var marketData = new MarketDataModel
        //                            {
        //                                MARKET_ID = reader["MARKET_ID"]?.ToString(),
        //                                MARKET_NAME = reader["MARKET_NAME"]?.ToString(),
        //                                CURYEAR = reader["CURYEAR"] != DBNull.Value ? Convert.ToInt32(reader["CURYEAR"]) : 0,
        //                                ITEMNO = reader["ITEMNO"]?.ToString(),
        //                                ITEMSHORTNAME = reader["ITEMSHORTNAME"]?.ToString(),
        //                                SaleQt = reader["SaleQt"] != DBNull.Value ? Convert.ToDecimal(reader["SaleQt"]) : 0,
        //                                ReturnQt = reader["ReturnQt"] != DBNull.Value ? Convert.ToDecimal(reader["ReturnQt"]) : 0,
        //                                ITEMQTY = reader["ITEMQTY"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMQTY"]) : 0,
        //                                ITEMPRICE = reader["ITEMPRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMPRICE"]) : 0,
        //                                TOTAL_PRICE = reader["TOTAL_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["TOTAL_PRICE"]) : 0,
        //                                DISCOUNT = reader["DISCOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["DISCOUNT"]) : 0,
        //                                FINAL_DISCOUNT = reader["FINAL_DISCOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["FINAL_DISCOUNT"]) : 0
        //                            };
        //                            data.Add(marketData);
        //                        }
        //                        reader.Close();
        //                    }
        //                }
        //                catch (Exception ex)
        //                {
        //                    // تسجيل معلومات الخطأ المفصلة
        //                    var detailedError = $"خطأ: {ex.Message}\n" +
        //                                        $"نوع الخطأ: {ex.GetType().Name}\n" +
        //                                        $"مكان الخطأ: {ex.StackTrace}";

        //                    if (ex is OracleException oracleEx)
        //                    {
        //                        detailedError += $"\nرقم خطأ أوراكل: {oracleEx.Number}\n" +
        //                                          $"مصدر الخطأ: {oracleEx.Source}\n" +
        //                                          $"خطأ قاعدة البيانات: {oracleEx.Message}";
        //                    }

        //                    if (ex.InnerException != null)
        //                    {
        //                        detailedError += $"\nخطأ داخلي: {ex.InnerException.Message}\n" +
        //                                          $"تفاصيل الخطأ الداخلي: {ex.InnerException.StackTrace}";
        //                    }

        //                    Console.WriteLine(detailedError);
        //                    TempData["ErrorMessage"] = detailedError;
        //                }
        //            }

        //            return View(data);
        //        }
        //    [HttpPost]
        //    public IActionResult SEARCH([FromForm] string[] selectedMarkets, string itemNo, int? year,
        //DateTime? startDate, DateTime? endDate, string agrmntNo)
        //    {
        //        if (string.IsNullOrEmpty(itemNo) && string.IsNullOrEmpty(agrmntNo))
        //        {
        //            TempData["ErrorMessage"] = "الرجاء إدخال رقم المادة أو رقم الاتفاقية";
        //            return View("Search");
        //        }

        //        List<MarketDataModel> data = new List<MarketDataModel>();
        //        string connectionString = _configuration.GetConnectionString("DefaultConnection");

        //        // معالجة رقم الاتفاقية للحصول على أرقام المواد
        //        if (!string.IsNullOrEmpty(agrmntNo))
        //        {
        //            var items = _context.CommdivViews
        //                .Where(m => m.AgrmntNo == agrmntNo)
        //                .Select(o => o.ItemCode)
        //                .ToList();

        //            if (items.Any())
        //            {
        //                itemNo = string.Join(",", items);
        //            }
        //            else
        //            {
        //                TempData["ErrorMessage"] = "لم يتم العثور على مواد لهذه الاتفاقية";
        //                return RedirectToAction("SEARCH");
        //            }
        //        }

        //        // تعيين التواريخ الافتراضية إذا لم يتم توفيرها
        //        startDate = startDate ?? DateTime.MinValue;
        //        endDate = endDate ?? DateTime.MaxValue;

        //        // تحويل مصفوفة الأسواق إلى سلسلة مفصولة بفواصل
        //        string marketsString = string.Join(",", selectedMarkets);

        //        using (OracleConnection connection = new OracleConnection(connectionString))
        //        {
        //            try
        //            {
        //                connection.Open();

        //                using (OracleCommand command = new OracleCommand())
        //                {
        //                    command.Connection = connection;
        //                    command.CommandText = "BEGIN :result := MARKETSDATA.GET_SALES_DATA_BATCH(:itemNo, :marketList, :startDate, :endDate); END;";
        //                    command.CommandType = CommandType.Text;
        //                    command.BindByName = true;

        //                    OracleParameter resultParam = new OracleParameter("result", OracleDbType.RefCursor);
        //                    resultParam.Direction = ParameterDirection.Output;
        //                    command.Parameters.Add(resultParam);

        //                    command.Parameters.Add(new OracleParameter("itemNo", OracleDbType.Varchar2) { Value = itemNo });
        //                    command.Parameters.Add(new OracleParameter("marketList", OracleDbType.Varchar2) { Value = marketsString });
        //                    command.Parameters.Add(new OracleParameter("startDate", OracleDbType.Date) { Value = startDate ?? DateTime.MinValue });
        //                    command.Parameters.Add(new OracleParameter("endDate", OracleDbType.Date) { Value = endDate ?? DateTime.MaxValue });

        //                    command.ExecuteNonQuery();

        //                    OracleDataReader reader = ((OracleRefCursor)resultParam.Value).GetDataReader();

        //                    while (reader.Read())
        //                    {
        //                        var marketData = new MarketDataModel
        //                        {
        //                            MARKET_ID = reader["MARKET_ID"]?.ToString(),
        //                            MARKET_NAME = reader["MARKET_NAME"]?.ToString(),
        //                            CURYEAR = reader["CURYEAR"] != DBNull.Value ? Convert.ToInt32(reader["CURYEAR"]) : 0,
        //                            ITEMNO = reader["ITEMNO"]?.ToString(),
        //                            ITEMSHORTNAME = reader["ITEMSHORTNAME"]?.ToString(),
        //                            SaleQt = reader["SaleQt"] != DBNull.Value ? Convert.ToDecimal(reader["SaleQt"]) : 0,
        //                            ReturnQt = reader["ReturnQt"] != DBNull.Value ? Convert.ToDecimal(reader["ReturnQt"]) : 0,
        //                            ITEMQTY = reader["ITEMQTY"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMQTY"]) : 0,
        //                            ITEMPRICE = reader["ITEMPRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMPRICE"]) : 0,
        //                            TOTAL_PRICE = reader["TOTAL_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["TOTAL_PRICE"]) : 0,
        //                            DISCOUNT = reader["DISCOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["DISCOUNT"]) : 0,
        //                            FINAL_DISCOUNT = reader["FINAL_DISCOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["FINAL_DISCOUNT"]) : 0
        //                        };
        //                        data.Add(marketData);
        //                    }
        //                    reader.Close();
        //                } 
        //            }
        //            catch (Exception ex)
        //            {
        //                // تسجيل معلومات الخطأ المفصلة
        //                var detailedError = $"خطأ: {ex.Message}\n" +
        //                                    $"نوع الخطأ: {ex.GetType().Name}\n" +
        //                                    $"مكان الخطأ: {ex.StackTrace}";

        //                if (ex is OracleException oracleEx)
        //                {
        //                    detailedError += $"\nرقم خطأ أوراكل: {oracleEx.Number}\n" +
        //                                      $"مصدر الخطأ: {oracleEx.Source}\n" +
        //                                      $"خطأ قاعدة البيانات: {oracleEx.Message}";
        //                }

        //                if (ex.InnerException != null)
        //                {
        //                    detailedError += $"\nخطأ داخلي: {ex.InnerException.Message}\n" +
        //                                      $"تفاصيل الخطأ الداخلي: {ex.InnerException.StackTrace}";
        //                }

        //                Console.WriteLine(detailedError);
        //                TempData["ErrorMessage"] = detailedError;
        //            }
        //        }

        //        return View(data);
        //    }
        //[HttpPost]
        //public IActionResult SEARCH([FromForm] string[] selectedMarkets, string itemNo, int? year,
        //    DateTime? startDate, DateTime? endDate, string agrmntNo)
        //{
        //    if (string.IsNullOrEmpty(itemNo) && string.IsNullOrEmpty(agrmntNo))
        //    {
        //        TempData["ErrorMessage"] = "الرجاء إدخال رقم المادة أو رقم الاتفاقية";
        //        return View("Search");
        //    }

        //    List<MarketDataModel> data = new List<MarketDataModel>();
        //    string connectionString = _configuration.GetConnectionString("DefaultConnection");

        //    if (!string.IsNullOrEmpty(agrmntNo))
        //    {
        //        var items = _context.CommdivViews
        //            .Where(m => m.AgrmntNo == agrmntNo)
        //            .Select(o => o.ItemCode)
        //            .ToList();

        //        if (items.Any())
        //        {
        //            itemNo = string.Join(",", items);
        //        }
        //        else
        //        {
        //            TempData["ErrorMessage"] = "لم يتم العثور على مواد لهذه الاتفاقية";
        //            return RedirectToAction("SEARCH");
        //        }
        //    }

        //    using (OracleConnection connection = new OracleConnection(connectionString))
        //    {
        //        try
        //        {
        //            connection.Open();

        //            foreach (var marketId in selectedMarkets)
        //            {
        //                foreach (var item in itemNo.Split(','))
        //                {
        //                    using (OracleCommand command = new OracleCommand())
        //                    {
        //                        command.Connection = connection;
        //                        command.CommandText = "BEGIN :result := MARKETSDATA.GET_SALES_DATA(:itemNo, :marketId, :startDate, :endDate); END;";
        //                        command.CommandType = CommandType.Text;
        //                        command.BindByName = true;

        //                        OracleParameter resultParam = new OracleParameter("result", OracleDbType.RefCursor);
        //                        resultParam.Direction = ParameterDirection.Output;
        //                        command.Parameters.Add(resultParam);

        //                        command.Parameters.Add(new OracleParameter("itemNo", OracleDbType.Varchar2) { Value = item });
        //                        command.Parameters.Add(new OracleParameter("marketId", OracleDbType.Varchar2) { Value = marketId });
        //                        command.Parameters.Add(new OracleParameter("startDate", OracleDbType.Date)
        //                        { Value = startDate ?? DateTime.MinValue });
        //                        command.Parameters.Add(new OracleParameter("endDate", OracleDbType.Date)
        //                        { Value = endDate ?? DateTime.MaxValue });

        //                        command.ExecuteNonQuery();

        //                        OracleDataReader reader = ((OracleRefCursor)resultParam.Value).GetDataReader();

        //                        while (reader.Read())
        //                        {
        //                            var marketData = new MarketDataModel
        //                            {
        //                                MARKET_ID = reader["MARKET_ID"]?.ToString(),
        //                                MARKET_NAME = reader["MARKET_NAME"]?.ToString(),
        //                                CURYEAR = reader["CURYEAR"] != DBNull.Value ? Convert.ToInt32(reader["CURYEAR"]) : 0,
        //                                ITEMNO = reader["ITEMNO"]?.ToString(),
        //                                ITEMSHORTNAME = reader["ITEMSHORTNAME"]?.ToString(),
        //                                SaleQt = reader["SaleQt"] != DBNull.Value ? Convert.ToDecimal(reader["SaleQt"]) : 0,
        //                                ReturnQt = reader["ReturnQt"] != DBNull.Value ? Convert.ToDecimal(reader["ReturnQt"]) : 0,
        //                                ITEMQTY = reader["ITEMQTY"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMQTY"]) : 0,
        //                                ITEMPRICE = reader["ITEMPRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMPRICE"]) : 0,
        //                                TOTAL_PRICE = reader["TOTAL_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["TOTAL_PRICE"]) : 0,
        //                                DISCOUNT = reader["DISCOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["DISCOUNT"]) : 0,
        //                                FINAL_DISCOUNT = reader["FINAL_DISCOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["FINAL_DISCOUNT"]) : 0
        //                            };
        //                            data.Add(marketData);
        //                        }
        //                        reader.Close();
        //                    }
        //                }
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            // تسجيل معلومات الخطأ المفصلة
        //            var detailedError = $"خطأ: {ex.Message}\n" +
        //                                $"نوع الخطأ: {ex.GetType().Name}\n" +
        //                                $"مكان الخطأ: {ex.StackTrace}";

        //            // يمكن إضافة معلومات أكثر تفصيلاً للأخطاء المتعلقة بأوراكل
        //            if (ex is OracleException oracleEx)
        //            {
        //                detailedError += $"\nرقم خطأ أوراكل: {oracleEx.Number}\n" +
        //                                  $"مصدر الخطأ: {oracleEx.Source}\n" +
        //                                  $"خطأ قاعدة البيانات: {oracleEx.Message}";
        //            }

        //            // إذا كان هناك استثناء داخلي
        //            if (ex.InnerException != null)
        //            {
        //                detailedError += $"\nخطأ داخلي: {ex.InnerException.Message}\n" +
        //                                  $"تفاصيل الخطأ الداخلي: {ex.InnerException.StackTrace}";
        //            }

        //            // تسجيل الخطأ في وحدة التحكم
        //            Console.WriteLine(detailedError);

        //            // عرض الخطأ المفصل للمستخدم (في بيئة التطوير) أو تخزينه في ملف سجل
        //            TempData["ErrorMessage"] = detailedError;

        //            // يمكنك أيضًا إضافة تسجيل للخطأ في ملف خاص أو نظام تسجيل
        //            // Logger.LogError(detailedError);
        //        }
        //    }
        //    SEARCH();
        //    return View(data);

        //}
        // إضافة نسخة GET للطريقة للتعامل مع التحميل الأولي للصفحة6565

        [HttpGet]
        public IActionResult GetDateLimits()
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            DateTime? minDate = null;
            DateTime? maxDate = null;

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                try
                {
                    connection.Open();

                    // استدعاء البروسيجر للحصول على الحد الأدنى للتاريخ (أقدم تاريخ)
                    using (OracleCommand command = new OracleCommand())
                    {
                        command.Connection = connection;
                        command.CommandText = "BEGIN :result := GET_MAX_OF_MIN_DATE(); END;";
                        command.CommandType = CommandType.Text;
                        command.BindByName = true;

                        OracleParameter resultParam = new OracleParameter("result", OracleDbType.Date);
                        resultParam.Direction = ParameterDirection.Output;
                        command.Parameters.Add(resultParam);

                        command.ExecuteNonQuery();

                        if (resultParam.Value != DBNull.Value)
                        {
                            minDate = Convert.ToDateTime(resultParam.Value);
                        }
                    }

                    // استدعاء البروسيجر للحصول على الحد الأقصى للتاريخ (أحدث تاريخ)
                    using (OracleCommand command = new OracleCommand())
                    {
                        command.Connection = connection;
                        command.CommandText = "BEGIN :result := GET_MIN_OF_MAX_DATE(); END;";
                        command.CommandType = CommandType.Text;
                        command.BindByName = true;

                        OracleParameter resultParam = new OracleParameter("result", OracleDbType.Date);
                        resultParam.Direction = ParameterDirection.Output;
                        command.Parameters.Add(resultParam);

                        command.ExecuteNonQuery();

                        if (resultParam.Value != DBNull.Value)
                        {
                            maxDate = Convert.ToDateTime(resultParam.Value);
                        }
                    }
                }
                catch (Exception ex)
                {
                    // تسجيل الخطأ
                    Console.WriteLine(ex.Message);
                }
            }

            return Json(new { minDate = minDate?.ToString("yyyy-MM-dd"), maxDate = maxDate?.ToString("yyyy-MM-dd") });
        }

        [HttpGet]
            public IActionResult SEARCH()
            {
                var _market1 = (from OrdersMarkets in _context.OrdersMarkets
                                select new SelectListItem
                                {
                                    Text = OrdersMarkets.MarketName,
                                    Value = OrdersMarkets.StoreCode.ToString()
                                }).ToList();
                _market1 = _market1.OrderBy(v => v.Text).Distinct().ToList();
                ViewBag.CompName = new MultiSelectList(_market1, "Value", "Text");
                return View();
            }

    }
}
