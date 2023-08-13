using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Http;

namespace MCE_Electronic_Orders.Controllers
{
    public class MarketBranchHdsController : Controller
    {
        private readonly ModelContext _context;

        public MarketBranchHdsController(ModelContext context)
        {
            _context = context;
        }

        // GET: MarketBranchHds
        public async Task<IActionResult> Index()
        {
            return View(await _context.MarketBranchHds.ToListAsync());
        }

        // GET: MarketBranchHds/Details/5
        public async Task<IActionResult> Details(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var marketBranchHd = await _context.MarketBranchHds
                .FirstOrDefaultAsync(m => m.OrderNo == id);
            if (marketBranchHd == null)
            {
                return NotFound();
            }

            return View(marketBranchHd);
        }

        // GET: MarketBranchHds/Create
        public IActionResult Create()
        {

            var _Companies2 = _context.CommdivViews.Select(o => new { o.CompName, o.AgrmntCompCode }).OrderBy(v => v.CompName).Distinct();

            ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");
            //listi<string> mixed = (from H in _context.MarketBranchHds
            //                      join D in _context.MarketBranchDtls
            //                      on H.OrderNo equals D.OrderNo
            //                      select H.ToString()).ToList();
            var model = new Mixed_Header_Details()
            {
                Header_Collection = _context.MarketBranchHds.ToList(),
                Details_Collection = _context.MarketBranchDtls.ToList()
                //Mixed_Header_Collection = (IEnumerable<Mixed_Header_Details>)mixed.ToList()
            };

            return View(model);
        }

        // POST: MarketBranchHds/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create2([Bind("OrderNo,CompNo,CompName,AggNo,RequsetDate,ReceiptSer,Status,CreatedUser,CreatedDate,ModifiedDate,ModifiedUser")] MarketBranchHd marketBranchHd)
        {
            if (ModelState.IsValid)
            {
                //var Header = new Mixed_Header_Details();
                //Header.MarketBranchDtls.Add(new Mixed_Header_Details.MarketBranchDtl());
                _context.Add(marketBranchHd);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(marketBranchHd);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MarketBranchHd marketBranchHd, Mixed_Header_Details MHD)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    marketBranchHd.CreatedDate = DateTime.Now;
                    marketBranchHd.RequsetDate = DateTime.Now;
                    marketBranchHd.CreatedUser = HttpContext.User.Identity.Name;
                    MHD.CreatedUser2 = HttpContext.User.Identity.Name;
                    MHD.CreatedDate2 = DateTime.Now;


                    MHD.CreatedDate2 = DateTime.Now;

                    // إضافة بيانات إلى الجدول MarketBranchHd
                    _context.MarketBranchHds.Add(marketBranchHd);

                    // إضافة بيانات إلى الجدول MarketBranchDtl
                    var marketBranchDtl = new MarketBranchDtl
                    {
                        OrderNo = marketBranchHd.OrderNo,
                        ItemNo = MHD.ItemNo,
                        ItemName = MHD.ItemName,
                        ItemQty = MHD.ItemQty,
                        ItemStatus = MHD.ItemStatus,
                        CreatedDate = MHD.CreatedDate2,
                        CreatedUser = MHD.CreatedUser2,
                        ModifiedUser = MHD.ModifiedUser2,
                        ModifiedDate = MHD.ModifiedDate2,
                        ItemPrice = MHD.ItemPrice,
                        ItemTotalPrice = MHD.ItemTotalPrice,
                        BranchIdNo = MHD.BranchIdNo
                    };
                    _context.MarketBranchDtls.Add(marketBranchDtl);

                    await _context.SaveChangesAsync();






                    var _Companies2 = _context.CommdivViews.Select(o => new { o.CompName, o.AgrmntCompCode }).OrderBy(v => v.CompName).Distinct();

                    ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");

                    var model = new Mixed_Header_Details()
                    {
                        Header_Collection = _context.MarketBranchHds.ToList(),
                        Details_Collection = _context.MarketBranchDtls.ToList()
                    };

                    return View(model);
                    //return Ok("Inserted successfully!");
                }
                else
                {
                    return BadRequest("Failed to insert!");
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex);
            }
        }




        // GET: MarketBranchHds/Edit/5
        public async Task<IActionResult> Edit(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var marketBranchHd = await _context.MarketBranchHds.FindAsync(id);
            if (marketBranchHd == null)
            {
                return NotFound();
            }
            return View(marketBranchHd);
        }

        // POST: MarketBranchHds/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(decimal id, [Bind("OrderNo,CompNo,CompName,AggNo,RequsetDate,ReceiptSer,Status,CreatedUser,CreatedDate,ModifiedDate,ModifiedUser")] MarketBranchHd marketBranchHd)
        {
            if (id != marketBranchHd.OrderNo)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(marketBranchHd);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MarketBranchHdExists(marketBranchHd.OrderNo))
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
            return View(marketBranchHd);
        }

        // GET: MarketBranchHds/Delete/5
        public async Task<IActionResult> Delete(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var marketBranchHd = await _context.MarketBranchHds
                .FirstOrDefaultAsync(m => m.OrderNo == id);
            if (marketBranchHd == null)
            {
                return NotFound();
            }

            return View(marketBranchHd);
        }

        // POST: MarketBranchHds/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(decimal id)
        {
            var marketBranchHd = await _context.MarketBranchHds.FindAsync(id);
            _context.MarketBranchHds.Remove(marketBranchHd);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MarketBranchHdExists(decimal id)
        {
            return _context.MarketBranchHds.Any(e => e.OrderNo == id);
        }



        //private void AddProducts(double salePrice, int taxValue)
        //{
        //    using (_context)
        //    {

        //        Product prodObject = new Product
        //        {
        //            PId = //NEW ID,
        //            SalePrice = salePrice
        //        };

        //        Product_tax pTax = new Product_tax
        //        {
        //            pid = prodObject.PId,
        //            taxid = taxValue
        //        };

        //        ctx.product.AddObject(prodObject);
        //        ctx.Product_tax.AddObject(pTax);

        //        ctx.SaveChanges();
        //    }
        //}

        [HttpPost]
        public JsonResult GetMaxOrder()
        {
            try
            {

                long Max = long.Parse(_context.MarketBranchHds.Max(o => o.OrderNo).ToString());
                if (Max.ToString().Length > 0)
                {
                    return new JsonResult(Max + 1);
                }
                else
                {
                    return Json(1);
                    //return Json(1, System.Web.Mvc.JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {

                return Json(1);
            }

        }

        [HttpPost]
        public JsonResult ReceiptSer()
        {
            try
            {

                long receipt_ser = long.Parse(_context.StoreViews.Max(o => o.MssStno).ToString());
                if (receipt_ser.ToString().Length > 0)
                {
                    return new JsonResult(receipt_ser);
                }
                else
                {
                    return Json(1);
                }
            }
            catch (Exception ex)
            {

                return Json(1);
            }

        }



        [HttpPost]
        public JsonResult GetData(string Barcode)
        {
            if (Barcode != null && Barcode.Length >= 12)
            {
                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode.Contains(Barcode)).Max(d => d.AgrmntNo);
                var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode.Contains(Barcode) && m.AgrmntNo == _AggNo);

                if (_Item.Count() > 0)
                {
                    return new JsonResult(_Item.ToList());
                }
                else
                {
                    return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);


                }
            }
            else
            {
                return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);

            }

        }

    }
}
