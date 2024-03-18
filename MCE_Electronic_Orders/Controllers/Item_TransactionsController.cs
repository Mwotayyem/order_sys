using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]
    public class Item_TransactionsController : Controller
    {
        private readonly ModelContext _context;

        public Item_TransactionsController(ModelContext context)
        {
            _context = context;
        }

        // GET: Item_Transactions

        public IActionResult Index(ItemsTotalTransaction TT)
        {
            var datenow = Convert.ToDateTime("12/04/2023");
            var STORE_CHECK_ITEMS = _context.StoreCheckItemsHds.Where(c=>c.Enterdate>= datenow).Count();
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




    }
}
