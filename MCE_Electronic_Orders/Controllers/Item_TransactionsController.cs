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
using System.Globalization;
using Microsoft.TeamFoundation.Common;
using Microsoft.Extensions.Logging;

namespace MCE_Electronic_Orders.Controllers
{

    public class Item_TransactionsController : Controller
    {
        private readonly ILoggerFactory _loggerFactory;

        private readonly ModelContext _context;
        private readonly IConfiguration _configuration;
        private readonly string _connectionString; // إضافة حقل connection string

        public Item_TransactionsController(ModelContext context, IConfiguration configuration, ILoggerFactory loggerFactory)
        {
            _context = context;
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
            _loggerFactory = loggerFactory;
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

        private async Task<DateTime?> GetLastDataUpdateAsync(int marketId)
        {
            try
            {
                using var con = new OracleConnection(_connectionString);
                using var cmd = new OracleCommand("COMMDIV.GET_LAST_DATA_UPDATE", con);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value = marketId;
                cmd.Parameters.Add("p_date", OracleDbType.Date).Direction = ParameterDirection.Output;

                await con.OpenAsync();
                await cmd.ExecuteNonQueryAsync();

                var result = cmd.Parameters["p_date"].Value;
                return result == DBNull.Value ? null : (DateTime?)((Oracle.ManagedDataAccess.Types.OracleDate)result).Value;

            }
            catch (Exception ex)
            {
                // تسجيل الخطأ
                return null;
            }
        }

        public async Task<IActionResult> Search(SearchViewModel model)
        {
            try
            {
                // تحميل قائمة الأسواق أولاً
                var logger = _loggerFactory.CreateLogger<MarketHelper>();
                var helper = new MarketHelper(_connectionString, logger);
                model.Markets = await helper.GetMarketsAsync();

                // التحقق من صحة البيانات
                if (string.IsNullOrEmpty(model.ItemNumber) && string.IsNullOrEmpty(model.AgreementNumber))
                {
                    ModelState.AddModelError("", "يرجى إدخال رقم مادة أو رقم اتفاقية");
                    return View(model);
                }

                // التحقق من اختيار الأسواق
                if (model.SelectedMarketId == null || !model.SelectedMarketId.Any())
                {
                    ModelState.AddModelError("SelectedMarketId", "يرجى اختيار سوق واحد على الأقل");
                    return View(model);
                }

                // التحقق من صحة التواريخ
                DateTime fromDate, toDate;
                if (!string.IsNullOrEmpty(model.FromDate) && !DateTime.TryParseExact(model.FromDate, "dd/MM/yyyy", null, DateTimeStyles.None, out fromDate))
                {
                    ModelState.AddModelError("FromDate", "تاريخ البداية غير صحيح. يرجى استخدام التنسيق dd/MM/yyyy");
                    return View(model);
                }

                if (!string.IsNullOrEmpty(model.ToDate) && !DateTime.TryParseExact(model.ToDate, "dd/MM/yyyy", null, DateTimeStyles.None, out toDate))
                {
                    ModelState.AddModelError("ToDate", "تاريخ النهاية غير صحيح. يرجى استخدام التنسيق dd/MM/yyyy");
                    return View(model);
                }

                // التحقق من أن تاريخ البداية أقل من تاريخ النهاية
                if (!string.IsNullOrEmpty(model.FromDate) && !string.IsNullOrEmpty(model.ToDate))
                {
                    if (DateTime.TryParseExact(model.FromDate, "dd/MM/yyyy", null, DateTimeStyles.None, out fromDate) &&
                        DateTime.TryParseExact(model.ToDate, "dd/MM/yyyy", null, DateTimeStyles.None, out toDate))
                    {
                        if (fromDate > toDate)
                        {
                            ModelState.AddModelError("ToDate", "تاريخ النهاية يجب أن يكون أكبر من تاريخ البداية");
                            return View(model);
                        }
                    }
                }

                // التحقق من آخر تاريخ محدث

                if (!string.IsNullOrEmpty(model.ToDate) && model.SelectedMarketId != null)
                {
                    if (DateTime.TryParseExact(model.ToDate, "dd/MM/yyyy", null, DateTimeStyles.None, out toDate))
                    {
                        // التحقق لكل سوق محدد
                        foreach (var marketId in model.SelectedMarketId)
                        {
                            var lastUpdateDate = await GetLastDataUpdateAsync(Convert.ToInt32(marketId));

                            if (lastUpdateDate.HasValue && toDate > lastUpdateDate.Value)
                            {
                                var marketName = model.Markets?.FirstOrDefault(m => m.Value == marketId)?.Text ?? "السوق المحدد";

                                // إرجاع رسالة كـ JSON للتعامل معها في JavaScript
                                var errorMessage = $"التاريخ المحدد ({model.ToDate}) أكبر من آخر تاريخ محدث للبيانات في {marketName} ({lastUpdateDate.Value:dd/MM/yyyy}). يرجى اختيار تاريخ أقل أو مساوي لآخر تحديث.";

                                return Json(new
                                {
                                    success = false,
                                    error = errorMessage,
                                    type = "dateValidation"
                                });
                            }
                        }
                    }
                }

                // للبحث بالاتفاقية، يجب أن يكون هناك تاريخ بداية ونهاية
                if (!string.IsNullOrEmpty(model.AgreementNumber))
                {
                    if (string.IsNullOrEmpty(model.FromDate) || string.IsNullOrEmpty(model.ToDate))
                    {
                        ModelState.AddModelError("", "البحث برقم الاتفاقية يتطلب تحديد تاريخ البداية والنهاية");
                        return View(model);
                    }
                }

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                using var con = new OracleConnection(_connectionString);
                using var cmd = new OracleCommand();
                cmd.Connection = con;
                cmd.CommandType = CommandType.StoredProcedure;
                OracleDataAdapter da = new OracleDataAdapter(cmd);
                DataTable dt = new DataTable();

                con.Open();

                // متغير لتتبع ما إذا تم العثور على بيانات
                bool hasResults = false;

                // البحث بناءً على رقم المادة
                if (!string.IsNullOrEmpty(model.ItemNumber))
                {
                    // إذا كان هناك عدة أسواق محددة، قم بتنفيذ الاستعلام لكل سوق
                    foreach (var marketId in model.SelectedMarketId)
                    {
                        cmd.Parameters.Clear();
                        cmd.CommandText = "COMMDIV.SP_SALES_REPORT";

                        // تغيير نوع المعاملات من Varchar2 إلى Date
                        cmd.Parameters.Add("p_from_date", OracleDbType.Date).Value =
                            !string.IsNullOrEmpty(model.FromDate) ?
                            DateTime.ParseExact(model.FromDate, "dd/MM/yyyy", null) :
                            (object)DBNull.Value;

                        cmd.Parameters.Add("p_to_date", OracleDbType.Date).Value =
                            !string.IsNullOrEmpty(model.ToDate) ?
                            DateTime.ParseExact(model.ToDate, "dd/MM/yyyy", null) :
                            (object)DBNull.Value;

                        cmd.Parameters.Add("p_branch_no", OracleDbType.Int32).Value = Convert.ToInt32(marketId);
                        cmd.Parameters.Add("p_item_no", OracleDbType.Varchar2).Value = model.ItemNumber;
                        cmd.Parameters.Add("p_agr", OracleDbType.Varchar2).Value = DBNull.Value;
                        cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                        DataTable tempDt = new DataTable();
                        da.Fill(tempDt);

                        if (tempDt.Rows.Count > 0)
                        {
                            if (!hasResults)
                            {
                                dt = tempDt.Copy();
                                hasResults = true;
                            }
                            else
                            {
                                // دمج النتائج
                                foreach (DataRow row in tempDt.Rows)
                                {
                                    dt.ImportRow(row);
                                }
                            }
                        }
                    }
                }


                // البحث بناءً على رقم الاتفاقية - تم التعديل هنا
                else if (!string.IsNullOrEmpty(model.AgreementNumber))
                {
                    foreach (var marketId in model.SelectedMarketId)
                    {
                        cmd.Parameters.Clear();
                        cmd.CommandText = "COMMDIV.GET_AGREEMENT_SALES ";
                        cmd.Parameters.Add("p_branch_no", OracleDbType.Int32).Value = Convert.ToInt32(marketId);
                        cmd.Parameters.Add("p_from_date", OracleDbType.Date).Value = DateTime.ParseExact(model.FromDate, "dd/MM/yyyy", null);
                        cmd.Parameters.Add("p_to_date", OracleDbType.Date).Value = DateTime.ParseExact(model.ToDate, "dd/MM/yyyy", null);
                        cmd.Parameters.Add("p_agr", OracleDbType.Varchar2).Value = model.AgreementNumber;
                        cmd.Parameters.Add("p_result", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                        DataTable tempDt = new DataTable();
                        da.Fill(tempDt);

                        if (tempDt.Rows.Count > 0)
                        {
                            if (!hasResults)
                            {
                                dt = tempDt.Copy();
                                hasResults = true;
                            }
                            else
                            {
                                // دمج النتائج
                                foreach (DataRow row in tempDt.Rows)
                                {
                                    dt.ImportRow(row);
                                }
                            }
                        }
                    }
                }

                model.Results = dt;
                ViewBag.SearchPerformed = true;

                return View(model);
            }
            catch (Exception ex)
            {
                // تسجيل الخطأ
                var logger = _loggerFactory.CreateLogger<MarketHelper>();
                var helper = new MarketHelper(_connectionString, logger);
                model.Markets = await helper.GetMarketsAsync();

                ModelState.AddModelError("", "حدث خطأ أثناء البحث. يرجى المحاولة مرة أخرى.");
                return View(model);
            }
        }
        [HttpGet]
        public async Task<IActionResult> Search()
        {
            try
            {
                var logger = _loggerFactory.CreateLogger<MarketHelper>();
                var helper = new MarketHelper(_connectionString, logger);
                var markets = await helper.GetMarketsAsync();

                var model = new SearchViewModel
                {
                    Markets = markets
                };

                ViewBag.SearchPerformed = false;
                return View(model);
            }
            catch (Exception ex)
            {
                // ممكن تضيف لوقر هنا لو حبيت
                var model = new SearchViewModel
                {
                    Markets = new List<SelectListItem>()
                };
                ModelState.AddModelError("", "حدث خطأ أثناء تحميل الصفحة. يرجى المحاولة مرة أخرى.");
                return View(model);
            }
        }


        //private void LoadMarketsList()
        //{
        //    try
        //    {
        //        var market1 = (from OrdersMarkets in _context.OrdersMarkets
        //                       select new SelectListItem
        //                       {
        //                           Text = OrdersMarkets.MarketName,
        //                           Value = OrdersMarkets.StoreCode.ToString()
        //                       }).ToList();

        //        market1 = market1.OrderBy(v => v.Text).Distinct().ToList();
        //        ViewBag.Markets = market1;
        //    }
        //    catch (Exception ex)
        //    {
        //        // تسجيل الخطأ
        //        // _logger.LogError(ex, "خطأ في تحميل قائمة الأسواق");

        //        ViewBag.Markets = new List<SelectListItem>();
        //    }
        //}
    }
}
