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
    DateTime? startDate, DateTime? endDate, string agrmntNo)
        {
            if (string.IsNullOrEmpty(itemNo) && string.IsNullOrEmpty(agrmntNo))
            {
                TempData["ErrorMessage"] = "الرجاء إدخال رقم المادة أو رقم الاتفاقية";
                return View("Search");
            }

            List<MarketDataModel> data = new List<MarketDataModel>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            // إذا تم إدخال رقم الاتفاقية، نقوم بجلب أرقام المواد أولاً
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

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                string query = @"
SELECT 
    a.MARKET_ID, 
    a.MARKET_NAME,
    a.CURYEAR,  
    a.ITEMNO, 
    a.ITEMSHORTNAME,
    Sum(Decode(RECEIPTTYPE,1,ITEMQTY,0)) - Sum(Decode(RECEIPTTYPE,2,ITEMQTY,0)) As ITEMQTY, 
    a.ITEMPRICE, 
    a.TOTAL_PRICE, 
    a.DISCOUNT,
    a.CREATED_DATE
FROM 
    MARKETSDATA.ALL_MARKETS_POSDTL a
WHERE 
    1=1";

                List<OracleParameter> parameters = new List<OracleParameter>();

                // تعديل طريقة إضافة شرط المواد
                if (!string.IsNullOrEmpty(itemNo))
                {
                    var itemNumbers = itemNo.Split(',').Select(i => i.Trim()).ToList();
                    query += " AND a.ITEMNO IN (";
                    for (int i = 0; i < itemNumbers.Count; i++)
                    {
                        string paramName = $":item{i}";
                        query += (i == 0 ? "" : ",") + paramName;
                        parameters.Add(new OracleParameter(paramName, OracleDbType.Varchar2) { Value = itemNumbers[i] });
                    }
                    query += ")";
                }

                if (year.HasValue)
                {
                    query += " AND a.CURYEAR = :YEAR";
                    parameters.Add(new OracleParameter("YEAR", OracleDbType.Int32) { Value = year.Value });
                }

                if (selectedMarkets != null && selectedMarkets.Length > 0)
                {
                    query += " AND a.MARKET_ID IN (";
                    for (int i = 0; i < selectedMarkets.Length; i++)
                    {
                        string paramName = $":market{i}";
                        query += (i == 0 ? "" : ",") + paramName;
                        parameters.Add(new OracleParameter(paramName, OracleDbType.Varchar2) { Value = selectedMarkets[i] });
                    }
                    query += ")";
                }

                if (startDate.HasValue && endDate.HasValue)
                {
                    query += " AND TRUNC(a.CREATED_DATE) BETWEEN :START_DATE AND :END_DATE";
                    parameters.Add(new OracleParameter("START_DATE", OracleDbType.Date) { Value = startDate.Value });
                    parameters.Add(new OracleParameter("END_DATE", OracleDbType.Date) { Value = endDate.Value });
                }
                else if (startDate.HasValue)
                {
                    query += " AND TRUNC(a.CREATED_DATE) >= :START_DATE";
                    parameters.Add(new OracleParameter("START_DATE", OracleDbType.Date) { Value = startDate.Value });
                }
                else if (endDate.HasValue)
                {
                    query += " AND TRUNC(a.CREATED_DATE) <= :END_DATE";
                    parameters.Add(new OracleParameter("END_DATE", OracleDbType.Date) { Value = endDate.Value });
                }

                using (OracleCommand command = new OracleCommand(query, connection))
                {
                    command.BindByName = true;
                    command.Parameters.AddRange(parameters.ToArray());

                    try
                    {
                        connection.Open();
                        using (OracleDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var item = new MarketDataModel
                                {
                                    MARKET_ID = reader["MARKET_ID"]?.ToString(),
                                    MARKET_NAME = reader["MARKET_NAME"]?.ToString(),
                                    CURYEAR = reader["CURYEAR"] != DBNull.Value ? Convert.ToInt32(reader["CURYEAR"]) : 0,
                                    ITEMNO = reader["ITEMNO"]?.ToString(),
                                    ITEMSHORTNAME = reader["ITEMSHORTNAME"]?.ToString(),
                                    ITEMQTY = reader["ITEMQTY"] != DBNull.Value ? Convert.ToInt32(reader["ITEMQTY"]) : 0,
                                    ITEMPRICE = reader["ITEMPRICE"] != DBNull.Value ? Convert.ToDecimal(reader["ITEMPRICE"]) : 0,
                                    TOTAL_PRICE = reader["TOTAL_PRICE"] != DBNull.Value ? Convert.ToDecimal(reader["TOTAL_PRICE"]) : 0,
                                    DISCOUNT = reader["DISCOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["DISCOUNT"]) : 0,
                                    CREATED_DATE = reader["CREATED_DATE"] != DBNull.Value ? Convert.ToDateTime(reader["CREATED_DATE"]) : DateTime.MinValue
                                };
                                data.Add(item);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error executing query: {ex.Message}");
                        TempData["ErrorMessage"] = "حدث خطأ أثناء تنفيذ البحث";
                        return RedirectToAction("SEARCH");
                    }
                }
            }

            // تجميع البيانات حسب MARKET_ID, ITEMNO و ITEMPRICE
            var groupedData = data
                .GroupBy(x => new { x.MARKET_ID, x.ITEMNO, x.ITEMPRICE })
                .Select(g => new MarketDataModel
                {
                    MARKET_ID = g.Key.MARKET_ID,
                    MARKET_NAME = g.First().MARKET_NAME,
                    CURYEAR = g.First().CURYEAR,
                    ITEMNO = g.Key.ITEMNO,
                    ITEMSHORTNAME = g.First().ITEMSHORTNAME,
                    ITEMQTY = g.Sum(x => x.ITEMQTY),
                    ITEMPRICE = g.Key.ITEMPRICE,
                    TOTAL_PRICE = g.Sum(x => x.TOTAL_PRICE),
                    CREATED_DATE = g.First().CREATED_DATE
                }).ToList();

            // إضافة logging للتحقق من القيم

            SEARCH();
            return View(groupedData);
            
        }

        // إضافة نسخة GET للطريقة للتعامل مع التحميل الأولي للصفحة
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
