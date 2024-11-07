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

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]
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

        public IActionResult SEARCH(string itemNo, string marketId, int? year, DateTime? startDate, DateTime? endDate)
        {
            if (string.IsNullOrEmpty(itemNo) && string.IsNullOrEmpty(marketId) && !year.HasValue && !startDate.HasValue && !endDate.HasValue)
            {
                TempData["ErrorMessage"] = "يرجى إدخال واحد على الأقل من الحقول للبحث";
                return View();
            }

            List<MarketDataModel> data = new List<MarketDataModel>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                string query = @"
    SELECT 
        a.MARKET_ID, 
        a.MARKET_NAME,
        a.CURYEAR,  
        a.ITEMNO, 
        a.ITEMSHORTNAME,
        a.ITEMQTY, 
        a.ITEMPRICE, 
        a.TOTAL_PRICE, 
        a.DISCOUNT,
        a.CREATED_DATE
    FROM 
        COMMDIV.ALL_MARKETS_POSDTL a
    WHERE 
        1=1
        AND (:YEAR IS NULL OR a.CURYEAR = TO_NUMBER(:YEAR))
        AND (:ITM_NO IS NULL OR a.ITEMNO = :ITM_NO)
        AND (:MARKETID IS NULL OR a.MARKET_ID IN 
            (SELECT REGEXP_SUBSTR(:MARKETID, '[^,]+', 1, LEVEL) 
             FROM DUAL 
             CONNECT BY REGEXP_SUBSTR(:MARKETID, '[^,]+', 1, LEVEL) IS NOT NULL))
        AND ((:START_DATE IS NULL AND :END_DATE IS NULL) OR 
            TRUNC(a.CREATED_DATE) BETWEEN 
                NVL(TRUNC(:START_DATE), TRUNC(a.CREATED_DATE)) 
                AND NVL(TRUNC(:END_DATE), TRUNC(a.CREATED_DATE))
        )";

                using (OracleCommand command = new OracleCommand(query, connection))
                {
                    command.BindByName = true;

                    // تحسين إضافة البارامترات مع التحقق من القيم
                    if (year.HasValue)
                    {
                        command.Parameters.Add(new OracleParameter("YEAR", OracleDbType.Varchar2) { Value = year.ToString() });
                    }
                    else
                    {
                        command.Parameters.Add(new OracleParameter("YEAR", OracleDbType.Varchar2) { Value = DBNull.Value });
                    }

                    command.Parameters.Add(new OracleParameter("ITM_NO", OracleDbType.Varchar2)
                    {
                        Value = !string.IsNullOrEmpty(itemNo) ? itemNo : (object)DBNull.Value
                    });

                    command.Parameters.Add(new OracleParameter("MARKETID", OracleDbType.Varchar2)
                    {
                        Value = !string.IsNullOrEmpty(marketId) ? marketId : (object)DBNull.Value
                    });

                    command.Parameters.Add(new OracleParameter("START_DATE", OracleDbType.Date)
                    {
                        Value = startDate.HasValue ? startDate.Value : (object)DBNull.Value
                    });

                    command.Parameters.Add(new OracleParameter("END_DATE", OracleDbType.Date)
                    {
                        Value = endDate.HasValue ? endDate.Value : (object)DBNull.Value
                    });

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
                        // تحسين تسجيل الأخطاء
                        Console.WriteLine($"Error executing query: {ex.Message}");
                        Console.WriteLine($"Parameters: Year={year}, ItemNo={itemNo}, MarketId={marketId}, StartDate={startDate}, EndDate={endDate}");
                        throw;
                    }
                }
            }

            return View(data);
        }
        [HttpGet]
      
        public IActionResult GetMarkets()
        {
            List<MarketDataModel> markets = new List<MarketDataModel>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (OracleConnection connection = new OracleConnection(connectionString))
                {
                    string query = @"
                    SELECT DISTINCT MARKET_ID, MARKET_NAME 
                    FROM COMMDIV.ALL_MARKETS_POSDTL 
                    ORDER BY MARKET_NAME";

                    using (OracleCommand command = new OracleCommand(query, connection))
                    {
                        connection.Open();
                        using (OracleDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                markets.Add(new MarketDataModel
                                {
                                    MARKET_ID = reader["MARKET_ID"].ToString(),
                                    MARKET_NAME = reader["MARKET_NAME"].ToString()
                                });
                            }
                        }
                    }
                }
                return Json(markets);
            }
            catch (Exception ex)
            {
                // إضافة تسجيل الأخطاء
                Console.WriteLine($"Error in GetMarkets: {ex.Message}");
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
